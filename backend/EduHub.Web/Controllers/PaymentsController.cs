// Handle HTTP requests for payments.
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
// Define the payments controller type.
public class PaymentsController(IConfiguration config, IHttpClientFactory clients,
    IUnitOfWork unit, AppDbContext db, CheckoutService checkout) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool Enabled => config["Stripe:SecretKey"]?.StartsWith("sk_test_") == true
        && !string.IsNullOrWhiteSpace(config["Stripe:WebhookSecret"]);

    [AllowAnonymous, HttpGet("status")]
    // Handle status.
    public IActionResult Status() => Ok(new { enabled = Enabled, mode = "test" });

    [Authorize(Roles = "Student"), HttpPost("quote")]
    // Handle quote.
    public async Task<IActionResult> Quote(CheckoutInput input) => Ok(await checkout.Quote(UserId, input));

    [Authorize(Roles = "Student"), HttpPost("checkout/{id:int}")]
    // Handle single.
    public Task<IActionResult> Single(int id) => Start(new CheckoutInput([id], null));

    [Authorize(Roles = "Student"), HttpPost("checkout")]
    // Handle start.
    public async Task<IActionResult> Start(CheckoutInput input)
    {
        // Wait for this operation to complete.
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        // Load lines from the asynchronous operation.
        var lines = await checkout.Quote(UserId, input);
        // Prepare the ids value.
        var ids = lines.Select(x => x.CourseId).ToArray();
        // Check the database or service result before continuing.
        if (await unit.Repo<Payment>().Query().AnyAsync(p => p.StudentId == UserId && ids.Contains(p.CourseId) && p.Status == "Pending"))
            // Report the error to the caller.
            throw new AppError("A checkout is pending. Cancel it from purchase history or wait for expiration.");
        // Prepare the total value.
        var total = lines.Sum(x => x.AmountCents);
        // Check this condition before running the next operation.
        if (total == 0)
        {
            // Free courses do not require a card or a Stripe account.
            if (lines.Any(x => x.OriginalCents > 0))
                throw new AppError("Paid courses cannot be free after rounding.");
            // Process each item in the collection.
            foreach (var line in lines)
                unit.Repo<Enrollment>().Add(new Enrollment { StudentId = UserId, CourseId = line.CourseId });
            // Persist the pending database changes.
            await unit.SaveAsync();
            // Wait for this operation to complete.
            await tx.CommitAsync();
            // Return the result to the caller.
            return Ok(new { free = true });
        }
        // Reject the request when this validation fails.
        if (!Enabled)
            throw new AppError("Stripe test checkout is not configured.", 503);
        // Reject the request when this validation fails.
        if (lines.Any(x => x.OriginalCents > 0 && x.AmountCents <= 0))
            throw new AppError("Discounted price is too small.");
        // Prepare the root value.
        var root = (config["Stripe:FrontendUrl"] ?? "http://localhost:5173").TrimEnd('/');
        // Create form for this operation.
        var form = new Dictionary<string, string>
        {
            ["mode"] = "payment", ["payment_method_types[0]"] = "card",
            ["expires_at"] = DateTimeOffset.UtcNow.AddMinutes(35).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture),
            ["success_url"] = root + "/#/payments?payment=success",
            ["cancel_url"] = root + "/#/cart?payment=cancel"
        };
        // Only paid items go to Stripe; free items in the same cart are granted on fulfillment.
        int i = 0;
        // Process each item in the collection.
        foreach (var line in lines.Where(x => x.AmountCents > 0))
        {
            // Prepare the prefix value.
            var prefix = $"line_items[{i++}]";
            form[$"{prefix}[price_data][currency]"] = "egp";
            form[$"{prefix}[price_data][product_data][name]"] = line.Title;
            form[$"{prefix}[price_data][unit_amount]"] = line.AmountCents.ToString(CultureInfo.InvariantCulture);
            form[$"{prefix}[quantity]"] = "1";
        }
        using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.stripe.com/v1/checkout/sessions") { Content = new FormUrlEncodedContent(form) };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", config["Stripe:SecretKey"]);
        using var response = await clients.CreateClient().SendAsync(req);
        // Reject the request when this validation fails.
        if (!response.IsSuccessStatusCode)
            throw new AppError("Stripe checkout could not be created.", 502);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        // Prepare the session value.
        var session = json.RootElement.GetProperty("id").GetString()!;
        // Prepare the url value.
        var url = json.RootElement.GetProperty("url").GetString()!;
        // Process each item in the collection.
        foreach (var line in lines)
            unit.Repo<Payment>().Add(new Payment { StudentId = UserId, CourseId = line.CourseId, StripeSessionId = session, AmountCents = line.AmountCents });
        // Persist the pending database changes.
        await unit.SaveAsync(); // Persist expected amounts before redirecting the browser.
        // Wait for this operation to complete.
        await tx.CommitAsync();
        // Return the result to the caller.
        return Ok(new { url });
    }

    [Authorize(Roles = "Student"), HttpGet("history")]
    // Handle history.
    public async Task<IActionResult> History() => Ok(await unit.Repo<Payment>().Query()
        .Where(x => x.StudentId == UserId).OrderByDescending(x => x.Id)
        .Select(x => new { x.Id, x.CourseId, title = x.Course.Title, x.AmountCents, x.Currency, x.Status, x.CreatedAt }).ToListAsync());

    [Authorize(Roles = "Student"), HttpPost("history/{id:int}/cancel")]
    // Handle cancel.
    public async Task<IActionResult> Cancel(int id)
    {
        // Reject the request when this validation fails.
        if (!Enabled)
            throw new AppError("Stripe is not configured.", 503);
        // Load row from the asynchronous operation.
        var row = await unit.Repo<Payment>().Query().SingleOrDefaultAsync(x => x.Id == id && x.StudentId == UserId);
        // Stop here if this condition is met.
        if (row == null || row.Status != "Pending")
            return NotFound();
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.stripe.com/v1/checkout/sessions/" + Uri.EscapeDataString(row.StripeSessionId) + "/expire") { Content = new FormUrlEncodedContent(new Dictionary<string,string>()) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", config["Stripe:SecretKey"]);
        using var response = await clients.CreateClient().SendAsync(request);
        // Reject the request when this validation fails.
        if (!response.IsSuccessStatusCode)
            throw new AppError("Stripe could not cancel this session. It may already be paid or expired; wait for the webhook.", 409);
        // Process each item in the collection.
        foreach (var payment in await unit.Repo<Payment>().Query().Where(x => x.StripeSessionId == row.StripeSessionId && x.Status == "Pending").ToListAsync())
            payment.Status = "Expired";
        // Persist the pending database changes.
        await unit.SaveAsync();
        // Return the result to the caller.
        return Ok();
    }

    // A receipt is based on the stored, confirmed transaction and is private to its buyer.
    [Authorize(Roles = "Student"), HttpGet("history/{id:int}/receipt")]
    // Handle receipt.
    public async Task<IActionResult> Receipt(int id)
    {
        // Load row from the asynchronous operation.
        var row = await unit.Repo<Payment>().Query().SingleOrDefaultAsync(x => x.Id == id && x.StudentId == UserId && x.Status == "Paid");
        // Stop here if this condition is met.
        if (row == null)
            return NotFound();
        // Load rows from the asynchronous operation.
        var rows = await unit.Repo<Payment>().Query().Where(x => x.StripeSessionId == row.StripeSessionId && x.StudentId == UserId && x.Status == "Paid").Select(x => new { x.Id, title = x.Course.Title, x.AmountCents, x.Currency, x.CreatedAt }).ToListAsync();
        // Return the result to the caller.
        return Ok(new { reference = rows.Min(x=>x.Id), total = rows.Sum(x=>x.AmountCents), items=rows });
    }

    [AllowAnonymous, IgnoreAntiforgeryToken, HttpPost("webhook"), RequestSizeLimit(1_000_000)]
    // Handle signed Stripe payment event notifications.
    public async Task<IActionResult> Webhook()
    {
        // Prepare the secret value.
        var secret = config["Stripe:WebhookSecret"];
        // Stop here if this condition is met.
        if (!Enabled || string.IsNullOrEmpty(secret))
            return StatusCode(503);
        using var reader = new StreamReader(Request.Body, Encoding.UTF8);
        // Load raw from the asynchronous operation.
        var raw = await reader.ReadToEndAsync();
        // Stop here if this condition is met.
        if (!VerifySignature(raw, Request.Headers["Stripe-Signature"].ToString(), secret))
            return BadRequest();
        using var json = JsonDocument.Parse(raw);
        // Prepare the evt value.
        var evt = json.RootElement;
        // Stop here if this condition is met.
        if (evt.GetProperty("livemode").GetBoolean())
            return BadRequest();
        // Prepare the type value.
        var type = evt.GetProperty("type").GetString();
        // Stop here if this condition is met.
        if (type is not ("checkout.session.completed" or "checkout.session.expired"))
            return Ok();
        // Prepare the obj value.
        var obj = evt.GetProperty("data").GetProperty("object");
        // Prepare the session value.
        var session = obj.GetProperty("id").GetString();
        // One transaction makes repeated webhook delivery safe; a deadlock can be retried by Stripe.
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        // Load payments from the asynchronous operation.
        var payments = await unit.Repo<Payment>().Query().Where(x => x.StripeSessionId == session).ToListAsync();
        // Stop here if this condition is met.
        if (payments.Count == 0)
            return BadRequest();
        // Check this condition before running the next operation.
        if (type == "checkout.session.expired")
        {
            // Process each item in the collection.
            foreach (var p in payments.Where(x => x.Status == "Pending"))
                p.Status = "Expired";
        }
        else
        {
            // Stop here if this condition is met.
            if (obj.GetProperty("payment_status").GetString() != "paid")
                return Ok();
            // Stop here if this condition is met.
            if (payments.Sum(x => x.AmountCents) != obj.GetProperty("amount_total").GetInt64() || obj.GetProperty("currency").GetString() != "egp")
                return BadRequest();
            // Process each item in the collection.
            foreach (var p in payments.Where(x => x.Status != "Paid"))
            {
                // Check the database or service result before continuing.
                if (!await unit.Repo<Enrollment>().Query().AnyAsync(e => e.CourseId == p.CourseId && e.StudentId == p.StudentId))
                    unit.Repo<Enrollment>().Add(new Enrollment { CourseId = p.CourseId, StudentId = p.StudentId });
                // Set status.
                p.Status = "Paid";
            }
        }
        // Persist the pending database changes.
        await unit.SaveAsync();
        // Wait for this operation to complete.
        await tx.CommitAsync();
        // Return the result to the caller.
        return Ok();
    }

    // Handle verify signature.
    private static bool VerifySignature(string raw, string header, string secret)
    {
        // Prepare the parts value.
        var parts = header.Split(',');
        // Prepare the ts value.
        var ts = parts.FirstOrDefault(x => x.StartsWith("t="))?[2..];
        // Stop here if this condition is met.
        if (!long.TryParse(ts, out var unix) || unix < DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 300 || unix > DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 300)
            return false;
        // Prepare the expected value.
        var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{ts}.{raw}"));
        // Process each item in the collection.
        foreach (var part in parts.Where(x => x.StartsWith("v1=")))
        {
            try { if (CryptographicOperations.FixedTimeEquals(expected, Convert.FromHexString(part[3..]))) return true; }
            catch (FormatException) { }
        }
        // Return the result to the caller.
        return false;
    }
}
