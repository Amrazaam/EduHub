using EduHub.Data;
using EduHub.Services;
using EduHub.Web;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args.Where(a => a != "--write-sql").ToArray());
Directory.CreateDirectory(Path.Combine(builder.Environment.ContentRootPath, "App_Data"));
Directory.CreateDirectory(Path.Combine(builder.Environment.ContentRootPath, "wwwroot"));

// Data layer and identity.
var connection = builder.Configuration.GetConnectionString("SqlServer")
    ?? throw new InvalidOperationException("Configure ConnectionStrings:SqlServer.");
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlServer(connection));
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(o =>
{
    o.User.RequireUniqueEmail = true;
    o.Password.RequiredLength = 8;
    o.Lockout.MaxFailedAccessAttempts = 5;
}).AddEntityFrameworkStores<AppDbContext>().AddDefaultTokenProviders();
builder.Services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromMinutes(30));
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(1));
builder.Services.ConfigureApplicationCookie(o =>
{
    o.Cookie.Name = "EduHub.Auth";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    o.Events.OnRedirectToLogin = c => { c.Response.StatusCode = 401; return Task.CompletedTask; };
    o.Events.OnRedirectToAccessDenied = c => { c.Response.StatusCode = 403; return Task.CompletedTask; };
});

// CSRF protection and rate limiting for password-related actions.
builder.Services.AddAntiforgery(o =>
{
    o.HeaderName = "X-CSRF-TOKEN";
    o.Cookie.Name = "EduHub.Csrf";
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
});
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.AddPolicy("password-recovery", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10, Window = TimeSpan.FromMinutes(5), QueueLimit = 0, AutoReplenishment = true
        }));
});
builder.Services.AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

// Dependency injection: controllers receive services, services receive repositories.
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<LearningService>();
builder.Services.AddScoped<IPricingStrategy, StandardPricing>();
builder.Services.AddScoped<CheckoutService>();
builder.Services.AddScoped<StudyService>();
builder.Services.AddScoped<IProgressObserver, ProgressNotificationObserver>();
builder.Services.AddScoped<MediaStorage>();
builder.Services.AddScoped<BackblazeStorage>();
builder.Services.AddScoped<VideoProcessing>();
builder.Services.AddHttpClient();

var app = builder.Build();
app.Use(async (ctx, next) =>
{
    try { await next(); }
    catch (AppError e)
    {
        if (ctx.Response.HasStarted) throw;
        ctx.Response.Clear(); ctx.Response.StatusCode = e.Status;
        await ctx.Response.WriteAsJsonAsync(new { message = e.Message });
    }
    catch (DbUpdateException e)
    {
        app.Logger.LogWarning(e, "Database constraint error");
        if (ctx.Response.HasStarted) throw;
        ctx.Response.Clear(); ctx.Response.StatusCode = 409;
        await ctx.Response.WriteAsJsonAsync(new { message = "Database conflict. Refresh and try again." });
    }
});
app.Use(async (ctx, next) =>
{
    if (ctx.Request.Path.StartsWithSegments("/api")) ctx.Response.OnStarting(() =>
    {
        ctx.Response.Headers["Cache-Control"] = "no-store, private";
        ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
        return Task.CompletedTask;
    });
    await next();
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));
app.MapFallback(async ctx =>
{
    if (ctx.Request.Path.StartsWithSegments("/api"))
    {
        ctx.Response.StatusCode = 404;
        await ctx.Response.WriteAsJsonAsync(new { message = "Endpoint not found." });
        return;
    }
    var index = Path.Combine(app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot"), "index.html");
    if (File.Exists(index)) { ctx.Response.ContentType = "text/html"; await ctx.Response.SendFileAsync(index); }
    else { ctx.Response.ContentType = "text/plain"; await ctx.Response.WriteAsync("EduHub API is running. Start the React frontend at http://localhost:5173."); }
});

// Export the exact EF schema without connecting to a database.
if (args.Contains("--write-sql"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var path = Path.GetFullPath("EduHub.EF.sql");
    await File.WriteAllTextAsync(path, db.Database.GenerateCreateScript());
    Console.WriteLine($"Schema exported: {path}");
    return;
}
await Seed.Initialize(app.Services, app.Configuration);
app.Run();
