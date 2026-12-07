// Handle HTTP requests for auth.
using EduHub.Data;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
namespace EduHub.Web.Controllers;
// Define the register input request model.
public record RegisterInput([Required, StringLength(100)]string FullName, [Required, EmailAddress]string Email, [Required, StringLength(100, MinimumLength = 8)]string Password);
// Define the profile input request model.
public record ProfileInput([Required, StringLength(100)]string FullName, [StringLength(40)]string? PhoneNumber);
// Define the login input request model.
public record LoginInput([Required, EmailAddress]string Email, [Required]string Password);
[ApiController,Route("api/auth")]
// Define the auth controller type.
public class AuthController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, IAntiforgery antiforgery):ControllerBase
{
    [HttpGet("csrf")]public IActionResult Csrf() => Ok(new
    {
        token = antiforgery.GetAndStoreTokens(HttpContext).RequestToken
    });
    [HttpGet("me")]public async Task<IActionResult> Me()
    {
        // Load u from the asynchronous operation.
        var u = await users.GetUserAsync(User);
        // Return the result to the caller.
        return u == null?Ok(new
        {
            authenticated = false
        }):Ok(new
        {
            authenticated = true,
            u.Id,
            u.FullName,
            u.Email,
            u.PhoneNumber,
            roles = await users.GetRolesAsync(u)
        });
    }
    [HttpPost("register")]public async Task<IActionResult> Register(RegisterInput x)
    {
        // Create u for this operation.
        var u = new ApplicationUser
        {
            FullName = x.FullName.Trim(),
            Email = x.Email,
            UserName = x.Email
        };
        // Load result from the asynchronous operation.
        var result = await users.CreateAsync(u, x.Password);
        // Stop here if this condition is met.
        if (!result.Succeeded)return BadRequest(new
        {
            message = string.Join(" ", result.Errors.Select(e => e.Description))
        });
        // Load role from the asynchronous operation.
        var role = await users.AddToRoleAsync(u, "Student");
        // Check this condition before running the next operation.
        if (!role.Succeeded)
        {
            // Wait for this operation to complete.
            await users.DeleteAsync(u);
            // Return the result to the caller.
            return BadRequest(new
            {
                message = "Cannot create student account."
            });
        }
        // Wait for this operation to complete.
        await signIn.SignInAsync(u, false);
        // Return the result to the caller.
        return Ok(new
        {
            message = "Registered"
        });
    }
    [HttpPost("login")]public async Task<IActionResult> Login(LoginInput x)
    {
        // Load u from the asynchronous operation.
        var u = await users.FindByEmailAsync(x.Email);
        // Stop here if this condition is met.
        if (u == null)return Unauthorized(new
        {
            message = "Invalid email or password."
        });
        // Load r from the asynchronous operation.
        var r = await signIn.PasswordSignInAsync(u, x.Password, false, true);
        // Return the result to the caller.
        return r.Succeeded?Ok(new
        {
            message = "Signed in"
        }):Unauthorized(new
        {
            message = "Invalid credentials or temporarily locked."
        });
    }
    [Authorize,HttpPut("profile")]public async Task<IActionResult> Profile(ProfileInput x)
    {
        // Load u from the asynchronous operation.
        var u = await users.GetUserAsync(User);
        // Stop here if this condition is met.
        if (u == null)return Unauthorized();
        // Set full name.
        u.FullName = x.FullName.Trim();
        // Set phone number.
        u.PhoneNumber = x.PhoneNumber;
        // Load result from the asynchronous operation.
        var result = await users.UpdateAsync(u);
        // Stop here if this condition is met.
        if (!result.Succeeded)return BadRequest(new
        {
            message = string.Join(" ", result.Errors.Select(e => e.Description))
        });
        // Return the result to the caller.
        return Ok();
    }
    [Authorize,HttpPost("logout")]public async Task<IActionResult> Logout()
    {
        // Wait for this operation to complete.
        await signIn.SignOutAsync();
        // Return the result to the caller.
        return Ok();
    }
}
