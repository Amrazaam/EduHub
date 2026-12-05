using EduHub.Data;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
namespace EduHub.Web.Controllers;
public record RegisterInput([Required,StringLength(100)]string FullName,[Required,EmailAddress]string Email,[Required,StringLength(100,MinimumLength=8)]string Password);
public record ProfileInput([Required,StringLength(100)]string FullName,[StringLength(40)]string? PhoneNumber);
public record LoginInput([Required,EmailAddress]string Email,[Required]string Password);
[ApiController,Route("api/auth")]
public class AuthController(UserManager<ApplicationUser> users,SignInManager<ApplicationUser> signIn,IAntiforgery antiforgery):ControllerBase {
 [HttpGet("csrf")]public IActionResult Csrf()=>Ok(new{token=antiforgery.GetAndStoreTokens(HttpContext).RequestToken});
 [HttpGet("me")]public async Task<IActionResult> Me(){var u=await users.GetUserAsync(User);return u==null?Ok(new{authenticated=false}):Ok(new{authenticated=true,u.Id,u.FullName,u.Email,u.PhoneNumber,roles=await users.GetRolesAsync(u)});}
 [HttpPost("register")]public async Task<IActionResult> Register(RegisterInput x){var u=new ApplicationUser{FullName=x.FullName.Trim(),Email=x.Email,UserName=x.Email};var result=await users.CreateAsync(u,x.Password);if(!result.Succeeded)return BadRequest(new{message=string.Join(" ",result.Errors.Select(e=>e.Description))});var role=await users.AddToRoleAsync(u,"Student");if(!role.Succeeded){await users.DeleteAsync(u);return BadRequest(new{message="Cannot create student account."});}await signIn.SignInAsync(u,false);return Ok(new{message="Registered"});}
 [HttpPost("login")]public async Task<IActionResult> Login(LoginInput x){var u=await users.FindByEmailAsync(x.Email);if(u==null)return Unauthorized(new{message="Invalid email or password."});var r=await signIn.PasswordSignInAsync(u,x.Password,false,true);return r.Succeeded?Ok(new{message="Signed in"}):Unauthorized(new{message="Invalid credentials or temporarily locked."});}
 [Authorize,HttpPut("profile")]public async Task<IActionResult> Profile(ProfileInput x){var u=await users.GetUserAsync(User);if(u==null)return Unauthorized();u.FullName=x.FullName.Trim();u.PhoneNumber=x.PhoneNumber;var result=await users.UpdateAsync(u);if(!result.Succeeded)return BadRequest(new{message=string.Join(" ",result.Errors.Select(e=>e.Description))});return Ok();}
 [Authorize,HttpPost("logout")]public async Task<IActionResult> Logout(){await signIn.SignOutAsync();return Ok();}
}
