using EduHub.Data;
using EduHub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace EduHub.Web.Controllers;

public record CouponInput([Required, RegularExpression("[A-Za-z0-9_-]{2,40}")] string Code, [Range(1,90)] int Percent, bool Active);
public record AccountInput([Required] string Role, bool Disabled, [Required] string CurrentPassword);

[ApiController, Authorize(Roles = "Admin"), Route("api/manage")]
public class AdminManagementController(UserManager<ApplicationUser> users, IUnitOfWork unit, AppDbContext db) : ControllerBase
{
    [HttpGet("analytics")]
    public async Task<IActionResult> Analytics()
    {
        var paid = await unit.Repo<Payment>().Query().Where(x => x.Status == "Paid")
            .Select(x => new { x.CourseId, title=x.Course.Title, x.AmountCents, x.CreatedAt }).ToListAsync();
        var popular = await unit.Repo<Enrollment>().Query().GroupBy(x => new { x.CourseId, x.Course.Title })
            .Select(g => new { title=g.Key.Title, enrollments=g.Count() }).OrderByDescending(x => x.enrollments).Take(5).ToListAsync();
        return Ok(new { totalCents=paid.Sum(x=>x.AmountCents), popular, monthly=paid.GroupBy(x=>x.CreatedAt.ToString("yyyy-MM")).OrderBy(g=>g.Key).Select(g=>new { month=g.Key, cents=g.Sum(x=>x.AmountCents) }) });
    }
    [HttpGet("coupons")]
    public async Task<IActionResult> Coupons() => Ok(await unit.Repo<Coupon>().Query().OrderBy(x => x.Code).ToListAsync());
    [HttpPost("coupons")]
    public async Task<IActionResult> SaveCoupon(CouponInput input)
    {
        var code = input.Code.ToUpperInvariant();
        var coupon = await unit.Repo<Coupon>().Query().SingleOrDefaultAsync(x => x.Code == code);
        if (coupon == null) { coupon = new Coupon { Code = code }; unit.Repo<Coupon>().Add(coupon); }
        coupon.Percent = input.Percent; coupon.Active = input.Active;
        await unit.SaveAsync();
        return Ok();
    }
    [HttpGet("accounts")]
    public async Task<IActionResult> Accounts()
    {
        var list = new List<object>();
        foreach (var user in await users.Users.OrderBy(x => x.FullName).ToListAsync())
            list.Add(new { user.Id, user.FullName, user.Email, roles = await users.GetRolesAsync(user), disabled = user.LockoutEnd > DateTimeOffset.UtcNow.AddYears(1) });
        return Ok(list);
    }
    [HttpPut("accounts/{id}"), EnableRateLimiting("password-recovery")]
    public async Task<IActionResult> Account(string id, AccountInput input)
    {
        var admin = await users.GetUserAsync(User);
        if (admin == null || !await users.CheckPasswordAsync(admin, input.CurrentPassword)) return BadRequest(new { message = "كلمة مرور المدير غير صحيحة." });
        var user = await users.FindByIdAsync(id);
        if (user == null) return NotFound();
        if (user.Id == admin.Id || await users.IsInRoleAsync(user, "Admin") || input.Role is not ("Student" or "Instructor")) return Forbid();
        // Keep existing course/enrollment ownership consistent; refuse unsafe role changes.
        var roles = await users.GetRolesAsync(user);
        if (!roles.Contains(input.Role) && (await unit.Repo<Course>().Query().AnyAsync(x => x.InstructorId == id) || await unit.Repo<Enrollment>().Query().AnyAsync(x => x.StudentId == id)))
            throw new AppError("Account already owns courses or enrollments; role cannot be changed.");
        await using var tx = await db.Database.BeginTransactionAsync();
        if (!roles.Contains(input.Role))
        {
            Ensure(await users.RemoveFromRolesAsync(user, roles));
            Ensure(await users.AddToRoleAsync(user, input.Role));
        }
        user.LockoutEnabled = true;
        user.LockoutEnd = input.Disabled ? DateTimeOffset.UtcNow.AddYears(50) : null;
        user.AccessFailedCount = 0;
        Ensure(await users.UpdateAsync(user));
        Ensure(await users.UpdateSecurityStampAsync(user));
        await tx.CommitAsync();
        return Ok();
    }
    private static void Ensure(IdentityResult result)
    {
        if (!result.Succeeded) throw new AppError(string.Join(" ", result.Errors.Select(x => x.Description)));
    }
}
