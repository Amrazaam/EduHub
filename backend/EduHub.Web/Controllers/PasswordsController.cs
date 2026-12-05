
using EduHub.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;

namespace EduHub.Web.Controllers;

public record ForgotInput(
    [Required, EmailAddress, StringLength(256)] string Email);

public record ResetInput(
    [Required, EmailAddress, StringLength(256)] string Email,
    [Required, StringLength(4096)] string Token,
    [Required, StringLength(100, MinimumLength = 8)] string NewPassword);

public record ChangeInput(
    [Required, StringLength(100)] string CurrentPassword,
    [Required, StringLength(100, MinimumLength = 8)] string NewPassword);

public record AdminResetInput(
    [Required, StringLength(100)] string CurrentPassword);

[ApiController]
[Route("api")]
public class PasswordsController(
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn,
    IConfiguration config,
    IWebHostEnvironment env,
    ILogger<PasswordsController> logger) : ControllerBase
{
    private IActionResult Errors(IdentityResult result)
    {
        return BadRequest(new
        {
            message = string.Join(" ",
                result.Errors.Select(e => e.Description))
        });
    }

    private IActionResult AcceptedRecovery()
    {
        return Ok(new
        {
            message = "إذا كان البريد مسجلاً، سيصلك رابط إعادة تعيين كلمة المرور."
        });
    }

    // Forgot Password
    [AllowAnonymous]
    [EnableRateLimiting("password-recovery")]
    [HttpPost("auth/forgot-password")]
    public async Task<IActionResult> Forgot(ForgotInput input)
    {
        var url = config["Recovery:FrontendUrl"]
            ?? "http://localhost:5173";

        if (!Uri.TryCreate(url, UriKind.Absolute, out var frontend)
            || (!env.IsDevelopment() && frontend.Scheme != "https")
            || (frontend.Scheme != "https" && frontend.Scheme != "http")
            || !string.IsNullOrEmpty(frontend.Query)
            || !string.IsNullOrEmpty(frontend.Fragment))
        {
            return StatusCode(503, new
            {
                message = "خدمة استعادة كلمة المرور غير مهيأة."
            });
        }

        var pickup = env.IsDevelopment()
            && config.GetValue<bool>("Recovery:DevelopmentPickup");

        var host = config["Recovery:SmtpHost"];
        var from = config["Recovery:From"];

        if (!pickup &&
            (string.IsNullOrWhiteSpace(host)
            || string.IsNullOrWhiteSpace(from)))
        {
            return StatusCode(503, new
            {
                message = "خدمة إرسال البريد غير مهيأة بعد."
            });
        }

        var user = await users.FindByEmailAsync(input.Email.Trim());

        if (user == null || string.IsNullOrWhiteSpace(user.Email))
            return AcceptedRecovery();

        var rawToken =
            await users.GeneratePasswordResetTokenAsync(user);

        var token = WebEncoders.Base64UrlEncode(
            Encoding.UTF8.GetBytes(rawToken));

        var link = $"{url.TrimEnd('/')}/#/reset-password" +
            $"?email={Uri.EscapeDataString(user.Email)}" +
            $"&token={Uri.EscapeDataString(token)}";

        try
        {
            using var message = new MailMessage(
                pickup ? "recovery@eduhub.demo" : from!,
                user.Email,
                "EduHub | Password reset",
                $"Reset your password within 30 minutes:\n{link}\n" +
                "If you did not request this, ignore this message."
            );

            using var smtp = new SmtpClient();

            if (pickup)
            {
                var path = Path.Combine(
                    Path.GetTempPath(), "EduHub", "recovery-mail");

                Directory.CreateDirectory(path);

                smtp.DeliveryMethod =
                    SmtpDeliveryMethod.SpecifiedPickupDirectory;

                smtp.PickupDirectoryLocation = path;
            }
            else
            {
                smtp.Host = host!;
                smtp.Port =
                    config.GetValue<int?>("Recovery:SmtpPort") ?? 587;

                smtp.EnableSsl = true;

                var username = config["Recovery:SmtpUsername"];

                if (!string.IsNullOrWhiteSpace(username))
                {
                    smtp.Credentials = new NetworkCredential(
                        username,
                        config["Recovery:SmtpPassword"]);
                }
            }

            await smtp.SendMailAsync(message);
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                "Recovery delivery failed ({ErrorType}).",
                ex.GetType().Name);
        }

        return AcceptedRecovery();
    }

    // Reset Password using recovery token
    [AllowAnonymous]
    [EnableRateLimiting("password-recovery")]
    [HttpPost("auth/reset-password")]
    public async Task<IActionResult> Reset(ResetInput input)
    {
        var user = await users.FindByEmailAsync(input.Email.Trim());

        if (user == null)
            return BadRequest(new
            {
                message = "رابط غير صالح أو انتهت صلاحيته."
            });

        string token;

        try
        {
            token = Encoding.UTF8.GetString(
                WebEncoders.Base64UrlDecode(input.Token));
        }
        catch (FormatException)
        {
            return BadRequest(new
            {
                message = "رابط غير صالح أو انتهت صلاحيته."
            });
        }

        var result = await users.ResetPasswordAsync(
            user, token, input.NewPassword);

        if (!result.Succeeded)
        {
            if (result.Errors.Any(e => e.Code == "InvalidToken"))
                return BadRequest(new
                {
                    message = "رابط غير صالح أو انتهت صلاحيته."
                });

            return Errors(result);
        }

        await signIn.SignOutAsync();

        return Ok(new
        {
            message = "تم تحديث كلمة المرور."
        });
    }

    // Change Password from user profile
    [Authorize]
    [EnableRateLimiting("password-recovery")]
    [HttpPost("auth/change-password")]
    public async Task<IActionResult> Change(ChangeInput input)
    {
        var user = await users.GetUserAsync(User);

        if (user == null)
            return Unauthorized();

        var result = await users.ChangePasswordAsync(
            user,
            input.CurrentPassword,
            input.NewPassword);

        if (!result.Succeeded)
            return Errors(result);

        await signIn.RefreshSignInAsync(user);

        return Ok(new
        {
            message = "تم تحديث كلمة المرور."
        });
    }

    // Admin Reset Password
    [Authorize(Roles = "Admin")]
    [EnableRateLimiting("password-recovery")]
    [HttpPost("admin/users/{id}/reset-password")]
    public async Task<IActionResult> AdminReset(
        string id, AdminResetInput input)
    {
        var admin = await users.GetUserAsync(User);

        if (admin == null)
            return Unauthorized();

        if (!await users.CheckPasswordAsync(
            admin, input.CurrentPassword))
        {
            return BadRequest(new
            {
                message = "كلمة مرور المدير غير صحيحة."
            });
        }

        var user = await users.FindByIdAsync(id);

        if (user == null)
            return NotFound();

        if (user.Id == admin.Id ||
            await users.IsInRoleAsync(user, "Admin"))
        {
            return BadRequest(new
            {
                message = "يتم تغيير كلمة مرور المدير من ملفه الشخصي أو رابط الاستعادة."
            });
        }

        var password = "Aa1!" +
            Convert.ToHexString(RandomNumberGenerator.GetBytes(16));

        var token =
            await users.GeneratePasswordResetTokenAsync(user);

        var result = await users.ResetPasswordAsync(
            user, token, password);

        if (!result.Succeeded)
            return Errors(result);

        logger.LogInformation(
            "Admin {AdminId} reset credentials for user {UserId}.",
            admin.Id, user.Id);

        return Ok(new { password });
    }
}
