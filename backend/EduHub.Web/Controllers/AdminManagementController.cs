// Handle HTTP requests for admin management.
using EduHub.Data;
using EduHub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
namespace EduHub.Web.Controllers;
// Define the coupon input request model.
public record CouponInput([Required, RegularExpression("[A-Za-z0-9_-]{2,40}")] string Code, [Range(1, 90)] int Percent, bool Active);
// Define the account input request model.
public record AccountInput([Required] string Role, bool Disabled, [Required] string CurrentPassword);
[ApiController, Authorize(Roles = "Admin"), Route("api/manage")]
// Define the admin management controller type.
public class AdminManagementController(UserManager<ApplicationUser> users, IUnitOfWork unit, AppDbContext db) : ControllerBase
{
    [HttpGet("analytics")]
    // Handle analytics.
    public async Task<IActionResult> Analytics()
    {
        // Load paid from the asynchronous operation.
        var paid = await unit.Repo<Payment>().Query().Where(x => x.Status == "Paid")
        .Select(x => new
        {
            x.CourseId,
            title = x.Course.Title,
            x.AmountCents,
            x.CreatedAt
        }).ToListAsync();
        // Load popular from the asynchronous operation.
        var popular = await unit.Repo<Enrollment>().Query().GroupBy(x => new
        {
            x.CourseId,
            x.Course.Title
        })
        .Select(g => new
        {
            title = g.Key.Title,
            enrollments = g.Count()
        }).OrderByDescending(x => x.enrollments).Take(5).ToListAsync();
        // Return the result to the caller.
        return Ok(new
        {
            totalCents = paid.Sum(x => x.AmountCents),
            popular,
            monthly = paid.GroupBy(x => x.CreatedAt.ToString("yyyy-MM")).OrderBy(g => g.Key).Select(g => new
            {
                month = g.Key,
                cents = g.Sum(x => x.AmountCents)
            })
        });
    }
    [HttpGet("coupons")]
    // Handle coupons.
    public async Task<IActionResult> Coupons() => Ok(await unit.Repo<Coupon>().Query().OrderBy(x => x.Code).ToListAsync());
    [HttpPost("coupons")]
    // Handle save coupon.
    public async Task<IActionResult> SaveCoupon(CouponInput input)
    {
        // Prepare the code value.
        var code = input.Code.ToUpperInvariant();
        // Load coupon from the asynchronous operation.
        var coupon = await unit.Repo<Coupon>().Query().SingleOrDefaultAsync(x => x.Code == code);
        // Check this condition before running the next operation.
        if (coupon == null)
        {
            coupon = new Coupon
            {
                Code = code
            };
            unit.Repo<Coupon>().Add(coupon);
        }
        // Set percent.
        coupon.Percent = input.Percent;
        // Set active.
        coupon.Active = input.Active;
        // Persist the pending database changes.
        await unit.SaveAsync();
        // Return the result to the caller.
        return Ok();
    }
    [HttpGet("accounts")]
    // Handle accounts.
    public async Task<IActionResult> Accounts()
    {
        // Create list for this operation.
        var list = new List<object>();
        // Process each item in the collection.
        foreach (var user in await users.Users.OrderBy(x => x.FullName).ToListAsync())
        list.Add(new
        {
            user.Id,
            user.FullName,
            user.Email,
            roles = await users.GetRolesAsync(user),
            disabled = user.LockoutEnd > DateTimeOffset.UtcNow.AddYears(1)
        });
        // Return the result to the caller.
        return Ok(list);
    }
    [HttpPut("accounts/{id}"), EnableRateLimiting("password-recovery")]
    // Handle account.
    public async Task<IActionResult> Account(string id, AccountInput input)
    {
        // Load admin from the asynchronous operation.
        var admin = await users.GetUserAsync(User);
        // Check the database or service result before continuing.
        if (admin == null || !await users.CheckPasswordAsync(admin, input.CurrentPassword)) return BadRequest(new
        {
            message = "كلمة مرور المدير غير صحيحة."
        });
        // Load user from the asynchronous operation.
        var user = await users.FindByIdAsync(id);
        // Stop here if this condition is met.
        if (user == null) return NotFound();
        // Check the database or service result before continuing.
        if (user.Id == admin.Id || await users.IsInRoleAsync(user, "Admin") || input.Role is not ("Student" or "Instructor")) return Forbid();
        // Keep existing course/enrollment ownership consistent; refuse unsafe role changes.
        var roles = await users.GetRolesAsync(user);
        // Check the database or service result before continuing.
        if (!roles.Contains(input.Role) && (await unit.Repo<Course>().Query().AnyAsync(x => x.InstructorId == id) || await unit.Repo<Enrollment>().Query().AnyAsync(x => x.StudentId == id)))
        // Report the error to the caller.
        throw new AppError("Account already owns courses or enrollments; role cannot be changed.");
        // Wait for this operation to complete.
        await using var tx = await db.Database.BeginTransactionAsync();
        // Check this condition before running the next operation.
        if (!roles.Contains(input.Role))
        {
            Ensure(await users.RemoveFromRolesAsync(user, roles));
            Ensure(await users.AddToRoleAsync(user, input.Role));
        }
        // Set lockout enabled.
        user.LockoutEnabled = true;
        // Set lockout end.
        user.LockoutEnd = input.Disabled ? DateTimeOffset.UtcNow.AddYears(50) : null;
        // Set access failed count.
        user.AccessFailedCount = 0;
        Ensure(await users.UpdateAsync(user));
        Ensure(await users.UpdateSecurityStampAsync(user));
        // Wait for this operation to complete.
        await tx.CommitAsync();
        // Return the result to the caller.
        return Ok();
    }
    // Handle ensure.
    private static void Ensure(IdentityResult result)
    {
        // Reject the request when this validation fails.
        if (!result.Succeeded) throw new AppError(string.Join(" ", result.Errors.Select(x => x.Description)));
    }
}
