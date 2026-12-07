// Handle HTTP requests for passwords.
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
// Define the forgot input request model.
public record ForgotInput(
[Required, EmailAddress, StringLength(256)] string Email);
// Define the reset input request model.
public record ResetInput(
[Required, EmailAddress, StringLength(256)] string Email,
[Required, StringLength(4096)] string Token,
[Required, StringLength(100, MinimumLength = 8)] string NewPassword);
// Define the change input request model.
public record ChangeInput(
[Required, StringLength(100)] string CurrentPassword,
[Required, StringLength(100, MinimumLength = 8)] string NewPassword);
// Define the admin reset input request model.
public record AdminResetInput(
[Required, StringLength(100)] string CurrentPassword);
[ApiController]
[Route("api")]
// Define the passwords controller type.
public class PasswordsController(
UserManager<ApplicationUser> users,
SignInManager<ApplicationUser> signIn,
IConfiguration config,
IWebHostEnvironment env,
ILogger<PasswordsController> logger) : ControllerBase
{
    // Handle errors.
    private IActionResult Errors(IdentityResult result)
    {
        // Return the result to the caller.
        return BadRequest(new
        {
            message = string.Join(" ",
            result.Errors.Select(e => e.Description))
        });
    }
    // Handle accepted recovery.
    private IActionResult AcceptedRecovery()
    {
        // Return the result to the caller.
        return Ok(new
        {
            message = "إذا كان البريد مسجلاً، سيصلك رابط إعادة تعيين كلمة المرور."
        });
    }
    // Forgot Password
    [AllowAnonymous]
    [EnableRateLimiting("password-recovery")]
    [HttpPost("auth/forgot-password")]
    // Handle forgot.
    public async Task<IActionResult> Forgot(ForgotInput input)
    {
        // Prepare the url value.
        var url = config["Recovery:FrontendUrl"]
        ?? "http://localhost:5173";
        // Check this condition before running the next operation.
        if (!Uri.TryCreate(url, UriKind.Absolute, out var frontend)
        || (!env.IsDevelopment() && frontend.Scheme != "https")
        || (frontend.Scheme != "https" && frontend.Scheme != "http")
        || !string.IsNullOrEmpty(frontend.Query)
        || !string.IsNullOrEmpty(frontend.Fragment))
        {
            // Return the result to the caller.
            return StatusCode(503, new
            {
                message = "خدمة استعادة كلمة المرور غير مهيأة."
            });
        }
        // Prepare the pickup value.
        var pickup = env.IsDevelopment()
        && config.GetValue<bool>("Recovery:DevelopmentPickup");
        // Prepare the host value.
        var host = config["Recovery:SmtpHost"];
        // Prepare the from value.
        var from = config["Recovery:From"];
        // Check this condition before running the next operation.
        if (!pickup &&
        (string.IsNullOrWhiteSpace(host)
        || string.IsNullOrWhiteSpace(from)))
        {
            // Return the result to the caller.
            return StatusCode(503, new
            {
                message = "خدمة إرسال البريد غير مهيأة بعد."
            });
        }
        // Load user from the asynchronous operation.
        var user = await users.FindByEmailAsync(input.Email.Trim());
        // Check this condition before running the next operation.
        if (user == null || string.IsNullOrWhiteSpace(user.Email))
        // Return the result to the caller.
        return AcceptedRecovery();
        // Prepare the raw token value.
        var rawToken =
        // Wait for this operation to complete.
        await users.GeneratePasswordResetTokenAsync(user);
        // Prepare the token value.
        var token = WebEncoders.Base64UrlEncode(
        Encoding.UTF8.GetBytes(rawToken));
        // Prepare the link value.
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
            // Check this condition before running the next operation.
            if (pickup)
            {
                // Prepare the path value.
                var path = Path.Combine(
                Path.GetTempPath(), "EduHub", "recovery-mail");
                Directory.CreateDirectory(path);
                // Set delivery method.
                smtp.DeliveryMethod =
                SmtpDeliveryMethod.SpecifiedPickupDirectory;
                // Set pickup directory location.
                smtp.PickupDirectoryLocation = path;
            }
            else
            {
                // Set host.
                smtp.Host = host!;
                // Set port.
                smtp.Port =
                config.GetValue<int?>("Recovery:SmtpPort") ?? 587;
                // Set enable ssl.
                smtp.EnableSsl = true;
                // Prepare the username value.
                var username = config["Recovery:SmtpUsername"];
                // Check this condition before running the next operation.
                if (!string.IsNullOrWhiteSpace(username))
                {
                    // Set credentials.
                    smtp.Credentials = new NetworkCredential(
                    username,
                    config["Recovery:SmtpPassword"]);
                }
            }
            // Wait for this operation to complete.
            await smtp.SendMailAsync(message);
        }
        catch (Exception ex)
        {
            logger.LogWarning(
            "Recovery delivery failed ({ErrorType}).",
            ex.GetType().Name);
        }
        // Return the result to the caller.
        return AcceptedRecovery();
    }
    // Reset Password using recovery token
    [AllowAnonymous]
    [EnableRateLimiting("password-recovery")]
    [HttpPost("auth/reset-password")]
    // Handle reset.
    public async Task<IActionResult> Reset(ResetInput input)
    {
        // Load user from the asynchronous operation.
        var user = await users.FindByEmailAsync(input.Email.Trim());
        // Check this condition before running the next operation.
        if (user == null)
        // Return the result to the caller.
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
            // Return the result to the caller.
            return BadRequest(new
            {
                message = "رابط غير صالح أو انتهت صلاحيته."
            });
        }
        // Load result from the asynchronous operation.
        var result = await users.ResetPasswordAsync(
        user, token, input.NewPassword);
        // Check this condition before running the next operation.
        if (!result.Succeeded)
        {
            // Check this condition before running the next operation.
            if (result.Errors.Any(e => e.Code == "InvalidToken"))
            // Return the result to the caller.
            return BadRequest(new
            {
                message = "رابط غير صالح أو انتهت صلاحيته."
            });
            // Return the result to the caller.
            return Errors(result);
        }
        // Wait for this operation to complete.
        await signIn.SignOutAsync();
        // Return the result to the caller.
        return Ok(new
        {
            message = "تم تحديث كلمة المرور."
        });
    }
    // Change Password from user profile
    [Authorize]
    [EnableRateLimiting("password-recovery")]
    [HttpPost("auth/change-password")]
    // Handle change.
    public async Task<IActionResult> Change(ChangeInput input)
    {
        // Load user from the asynchronous operation.
        var user = await users.GetUserAsync(User);
        // Check this condition before running the next operation.
        if (user == null)
        // Return the result to the caller.
        return Unauthorized();
        // Load result from the asynchronous operation.
        var result = await users.ChangePasswordAsync(
        user,
        input.CurrentPassword,
        input.NewPassword);
        // Check this condition before running the next operation.
        if (!result.Succeeded)
        // Return the result to the caller.
        return Errors(result);
        // Wait for this operation to complete.
        await signIn.RefreshSignInAsync(user);
        // Return the result to the caller.
        return Ok(new
        {
            message = "تم تحديث كلمة المرور."
        });
    }
    // Admin Reset Password
    [Authorize(Roles = "Admin")]
    [EnableRateLimiting("password-recovery")]
    [HttpPost("admin/users/{id}/reset-password")]
    // Handle admin reset.
    public async Task<IActionResult> AdminReset(
    string id, AdminResetInput input)
    {
        // Load admin from the asynchronous operation.
        var admin = await users.GetUserAsync(User);
        // Check this condition before running the next operation.
        if (admin == null)
        // Return the result to the caller.
        return Unauthorized();
        // Check the database or service result before continuing.
        if (!await users.CheckPasswordAsync(
        admin, input.CurrentPassword))
        {
            // Return the result to the caller.
            return BadRequest(new
            {
                message = "كلمة مرور المدير غير صحيحة."
            });
        }
        // Load user from the asynchronous operation.
        var user = await users.FindByIdAsync(id);
        // Check this condition before running the next operation.
        if (user == null)
        // Return the result to the caller.
        return NotFound();
        // Check this condition before running the next operation.
        if (user.Id == admin.Id ||
        // Wait for this operation to complete.
        await users.IsInRoleAsync(user, "Admin"))
        {
            // Return the result to the caller.
            return BadRequest(new
            {
                message = "يتم تغيير كلمة مرور المدير من ملفه الشخصي أو رابط الاستعادة."
            });
        }
        // Prepare the password value.
        var password = "Aa1!" +
        Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        // Prepare the token value.
        var token =
        // Wait for this operation to complete.
        await users.GeneratePasswordResetTokenAsync(user);
        // Load result from the asynchronous operation.
        var result = await users.ResetPasswordAsync(
        user, token, password);
        // Check this condition before running the next operation.
        if (!result.Succeeded)
        // Return the result to the caller.
        return Errors(result);
        logger.LogInformation(
        "Admin {AdminId} reset credentials for user {UserId}.",
        admin.Id, user.Id);
        // Return the result to the caller.
        return Ok(new
        {
            password
        });
    }
}
