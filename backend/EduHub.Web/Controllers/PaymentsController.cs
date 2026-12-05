using EduHub.Data;
using EduHub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Globalization;

namespace EduHub.Web.Controllers;

[ApiController, Route("api/payments")]
public class PaymentsController(IConfiguration config, IHttpClientFactory clients,
    IUnitOfWork unit, AppDbContext db, CheckoutService checkout) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool Enabled => config["Stripe:SecretKey"]?.StartsWith("sk_test_") == true
        && !string.IsNullOrWhiteSpace(config["Stripe:WebhookSecret"]);

    [AllowAnonymous, HttpGet("status")]
    public IActionResult Status() => Ok(new { enabled = Enabled, mode = "test" });

    [Authorize(Roles = "Student"), HttpPost("quote")]
    public async Task<IActionResult> Quote(CheckoutInput input) => Ok(await checkout.Quote(UserId, input));

    [Authorize(Roles = "Student"), HttpPost("checkout/{id:int}")]
    public Task<IActionResult> Single(int id) => Start(new CheckoutInput([id], null));

    [Authorize(Roles = "Student"), HttpPost("checkout")]
    public async Task<IActionResult> Start(CheckoutInput input)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var lines = await checkout.Quote(UserId, input);
        var ids = lines.Select(x => x.CourseId).ToArray();
        if (await unit.Repo<Payment>().Query().AnyAsync(p => p.StudentId == UserId && ids.Contains(p.CourseId) && p.Status == "Pending"))
            throw new AppError("A checkout is pending. Cancel it from purchase history or wait for expiration.");
        var total = lines.Sum(x => x.AmountCents);
        if (total == 0)
        {
            // Free courses do not require a card or a Stripe account.
            if (lines.Any(x => x.OriginalCents > 0)) throw new AppError("Paid courses cannot be free after rounding.");
            foreach (var line in lines) unit.Repo<Enrollment>().Add(new Enrollment { StudentId = UserId, CourseId = line.CourseId });
            await unit.SaveAsync();
            await tx.CommitAsync();
            return Ok(new { free = true });
        }
        if (!Enabled) throw new AppError("Stripe test checkout is not configured.", 503);
        if (lines.Any(x => x.OriginalCents > 0 && x.AmountCents <= 0)) throw new AppError("Discounted price is too small.");
        var root = (config["Stripe:FrontendUrl"] ?? "http://localhost:5173").TrimEnd('/');
        var form = new Dictionary<string, string>
        {
            ["mode"] = "payment", ["payment_method_types[0]"] = "card",
            ["expires_at"] = DateTimeOffset.UtcNow.AddMinutes(35).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture),
            ["success_url"] = root + "/#/payments?payment=success",
            ["cancel_url"] = root + "/#/cart?payment=cancel"
        };
        // Only paid items go to Stripe; free items in the same cart are granted on fulfillment.
        int i = 0;
        foreach (var line in lines.Where(x => x.AmountCents > 0))
        {
            var prefix = $"line_items[{i++}]";
            form[$"{prefix}[price_data][currency]"] = "egp";
            form[$"{prefix}[price_data][product_data][name]"] = line.Title;
            form[$"{prefix}[price_data][unit_amount]"] = line.AmountCents.ToString(CultureInfo.InvariantCulture);
            form[$"{prefix}[quantity]"] = "1";
        }
        using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.stripe.com/v1/checkout/sessions") { Content = new FormUrlEncodedContent(form) };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", config["Stripe:SecretKey"]);
        using var response = await clients.CreateClient().SendAsync(req);
        if (!response.IsSuccessStatusCode) throw new AppError("Stripe checkout could not be created.", 502);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var session = json.RootElement.GetProperty("id").GetString()!;
        var url = json.RootElement.GetProperty("url").GetString()!;
        foreach (var line in lines)
            unit.Repo<Payment>().Add(new Payment { StudentId = UserId, CourseId = line.CourseId, StripeSessionId = session, AmountCents = line.AmountCents });
        await unit.SaveAsync(); // Persist expected amounts before redirecting the browser.
        await tx.CommitAsync();
        return Ok(new { url });
    }

    [Authorize(Roles = "Student"), HttpGet("history")]
    public async Task<IActionResult> History() => Ok(await unit.Repo<Payment>().Query()
        .Where(x => x.StudentId == UserId).OrderByDescending(x => x.Id)
        .Select(x => new { x.Id, x.CourseId, title = x.Course.Title, x.AmountCents, x.Currency, x.Status, x.CreatedAt }).ToListAsync());

    [Authorize(Roles = "Student"), HttpPost("history/{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id)
    {
        if (!Enabled) throw new AppError("Stripe is not configured.", 503);
        var row = await unit.Repo<Payment>().Query().SingleOrDefaultAsync(x => x.Id == id && x.StudentId == UserId);
        if (row == null || row.Status != "Pending") return NotFound();
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.stripe.com/v1/checkout/sessions/" + Uri.EscapeDataString(row.StripeSessionId) + "/expire") { Content = new FormUrlEncodedContent(new Dictionary<string,string>()) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", config["Stripe:SecretKey"]);
        using var response = await clients.CreateClient().SendAsync(request);
        if (!response.IsSuccessStatusCode) throw new AppError("Stripe could not cancel this session. It may already be paid or expired; wait for the webhook.", 409);
        foreach (var payment in await unit.Repo<Payment>().Query().Where(x => x.StripeSessionId == row.StripeSessionId && x.Status == "Pending").ToListAsync()) payment.Status = "Expired";
        await unit.SaveAsync();
        return Ok();
    }

    // A receipt is based on the stored, confirmed transaction and is private to its buyer.
    [Authorize(Roles = "Student"), HttpGet("history/{id:int}/receipt")]
    public async Task<IActionResult> Receipt(int id)
    {
        var row = await unit.Repo<Payment>().Query().SingleOrDefaultAsync(x => x.Id == id && x.StudentId == UserId && x.Status == "Paid");
        if (row == null) return NotFound();
        var rows = await unit.Repo<Payment>().Query().Where(x => x.StripeSessionId == row.StripeSessionId && x.StudentId == UserId && x.Status == "Paid").Select(x => new { x.Id, title = x.Course.Title, x.AmountCents, x.Currency, x.CreatedAt }).ToListAsync();
        return Ok(new { reference = rows.Min(x=>x.Id), total = rows.Sum(x=>x.AmountCents), items=rows });
    }

    [AllowAnonymous, IgnoreAntiforgeryToken, HttpPost("webhook"), RequestSizeLimit(1_000_000)]
    public async Task<IActionResult> Webhook()
    {
        var secret = config["Stripe:WebhookSecret"];
        if (!Enabled || string.IsNullOrEmpty(secret)) return StatusCode(503);
        using var reader = new StreamReader(Request.Body, Encoding.UTF8);
        var raw = await reader.ReadToEndAsync();
        if (!VerifySignature(raw, Request.Headers["Stripe-Signature"].ToString(), secret)) return BadRequest();
        using var json = JsonDocument.Parse(raw);
        var evt = json.RootElement;
        if (evt.GetProperty("livemode").GetBoolean()) return BadRequest();
        var type = evt.GetProperty("type").GetString();
        if (type is not ("checkout.session.completed" or "checkout.session.expired")) return Ok();
        var obj = evt.GetProperty("data").GetProperty("object");
        var session = obj.GetProperty("id").GetString();
        // One transaction makes repeated webhook delivery safe; a deadlock can be retried by Stripe.
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var payments = await unit.Repo<Payment>().Query().Where(x => x.StripeSessionId == session).ToListAsync();
        if (payments.Count == 0) return BadRequest();
        if (type == "checkout.session.expired")
        {
            foreach (var p in payments.Where(x => x.Status == "Pending")) p.Status = "Expired";
        }
        else
        {
            if (obj.GetProperty("payment_status").GetString() != "paid") return Ok();
            if (payments.Sum(x => x.AmountCents) != obj.GetProperty("amount_total").GetInt64() || obj.GetProperty("currency").GetString() != "egp") return BadRequest();
            foreach (var p in payments.Where(x => x.Status != "Paid"))
            {
                if (!await unit.Repo<Enrollment>().Query().AnyAsync(e => e.CourseId == p.CourseId && e.StudentId == p.StudentId))
                    unit.Repo<Enrollment>().Add(new Enrollment { CourseId = p.CourseId, StudentId = p.StudentId });
                p.Status = "Paid";
            }
        }
        await unit.SaveAsync();
        await tx.CommitAsync();
        return Ok();
    }

    private static bool VerifySignature(string raw, string header, string secret)
    {
        var parts = header.Split(',');
        var ts = parts.FirstOrDefault(x => x.StartsWith("t="))?[2..];
        if (!long.TryParse(ts, out var unix) || unix < DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 300 || unix > DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 300) return false;
        var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{ts}.{raw}"));
        foreach (var part in parts.Where(x => x.StartsWith("v1=")))
        {
            try { if (CryptographicOperations.FixedTimeEquals(expected, Convert.FromHexString(part[3..]))) return true; }
            catch (FormatException) { }
        }
        return false;
    }
}
