// Configure and start the ASP.NET Core application.
using EduHub.Data;
using EduHub.Services;
using EduHub.Web;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
// Create the application builder and load its configuration.
var builder = WebApplication.CreateBuilder(args.Where(a => a != "--write-sql").ToArray());
Directory.CreateDirectory(Path.Combine(builder.Environment.ContentRootPath, "App_Data"));
Directory.CreateDirectory(Path.Combine(builder.Environment.ContentRootPath, "wwwroot"));
// Data layer and identity.
var connection = builder.Configuration.GetConnectionString("SqlServer")
?? throw new InvalidOperationException("Configure ConnectionStrings:SqlServer.");
// Register the EF Core context with the SQL Server connection.
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlServer(connection));
// Configure user identity, roles and account security rules.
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
    o.Events.OnRedirectToLogin = c =>
    {
        c.Response.StatusCode = 401;
        // Return the result to the caller.
        return Task.CompletedTask;
    };
    o.Events.OnRedirectToAccessDenied = c =>
    {
        c.Response.StatusCode = 403;
        // Return the result to the caller.
        return Task.CompletedTask;
    };
});
// CSRF protection and rate limiting for password-related actions.
builder.Services.AddAntiforgery(o =>
{
    // Use this header to receive the CSRF token from React.
    o.HeaderName = "X-CSRF-TOKEN";
    o.Cookie.Name = "EduHub.Csrf";
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
});
// Register this dependency or framework service.
builder.Services.AddRateLimiter(o =>
{
    // Set rejection status code.
    o.RejectionStatusCode = 429;
    o.AddPolicy("password-recovery", ctx => RateLimitPartition.GetFixedWindowLimiter(
    ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions
    {
        PermitLimit = 10,
        Window = TimeSpan.FromMinutes(5),
        QueueLimit = 0,
        AutoReplenishment = true
    }));
});
// Register this dependency or framework service.
builder.Services.AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
// Dependency injection: controllers receive services, services receive repositories.
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
// Register this dependency or framework service.
builder.Services.AddScoped<LearningService>();
// Register this dependency or framework service.
builder.Services.AddScoped<IPricingStrategy, StandardPricing>();
// Register this dependency or framework service.
builder.Services.AddScoped<CheckoutService>();
// Register this dependency or framework service.
builder.Services.AddScoped<StudyService>();
// Register this dependency or framework service.
builder.Services.AddScoped<IProgressObserver, ProgressNotificationObserver>();
// Register this dependency or framework service.
builder.Services.AddScoped<MediaStorage>();
// Register this dependency or framework service.
builder.Services.AddScoped<BackblazeStorage>();
// Register this dependency or framework service.
builder.Services.AddScoped<VideoProcessing>();
// Register this dependency or framework service.
builder.Services.AddHttpClient();
// Prepare the app value.
var app = builder.Build();
// Add this step to the HTTP request pipeline.
app.Use(async (ctx, next) =>
{
    try
    {
        // Wait for this operation to complete.
        await next();
    }
    catch (AppError e)
    {
        // Check this condition before running the next operation.
        if (ctx.Response.HasStarted)
            throw;
        ctx.Response.Clear();
        ctx.Response.StatusCode = e.Status;
        // Wait for this operation to complete.
        await ctx.Response.WriteAsJsonAsync(new
        {
            message = e.Message
        });
    }
    catch (DbUpdateException e)
    {
        app.Logger.LogWarning(e, "Database constraint error");
        // Check this condition before running the next operation.
        if (ctx.Response.HasStarted)
            throw;
        ctx.Response.Clear();
        ctx.Response.StatusCode = 409;
        // Wait for this operation to complete.
        await ctx.Response.WriteAsJsonAsync(new
        {
            message = "Database conflict. Refresh and try again."
        });
    }
});
// Add this step to the HTTP request pipeline.
app.Use(async (ctx, next) =>
{
    // Check this condition before running the next operation.
    if (ctx.Request.Path.StartsWithSegments("/api"))
        ctx.Response.OnStarting(() =>
    {
        ctx.Response.Headers["Cache-Control"] = "no-store, private";
        ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
        // Return the result to the caller.
        return Task.CompletedTask;
    });
    // Wait for this operation to complete.
    await next();
});
// Add this step to the HTTP request pipeline.
app.UseDefaultFiles();
// Add this step to the HTTP request pipeline.
app.UseStaticFiles();
// Add this step to the HTTP request pipeline.
app.UseRouting();
// Add this step to the HTTP request pipeline.
app.UseAuthentication();
// Add this step to the HTTP request pipeline.
app.UseRateLimiter();
// Add this step to the HTTP request pipeline.
app.UseAuthorization();
// Register this application endpoint or route.
app.MapControllers();
// Register this application endpoint or route.
app.MapGet("/api/health", () => Results.Ok(new
{
    status = "ok"
}));
// Register this application endpoint or route.
app.MapFallback(async ctx =>
{
    // Check this condition before running the next operation.
    if (ctx.Request.Path.StartsWithSegments("/api"))
    {
        ctx.Response.StatusCode = 404;
        // Wait for this operation to complete.
        await ctx.Response.WriteAsJsonAsync(new
        {
            message = "Endpoint not found."
        });
        return;
    }
    // Prepare the index value.
    var index = Path.Combine(app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot"), "index.html");
    // Check this condition before running the next operation.
    if (File.Exists(index))
    {
        ctx.Response.ContentType = "text/html";
        // Wait for this operation to complete.
        await ctx.Response.SendFileAsync(index);
    }
    else
    {
        ctx.Response.ContentType = "text/plain";
        // Wait for this operation to complete.
        await ctx.Response.WriteAsync("EduHub API is running. Start the React frontend at http://localhost:5173.");
    }
});
// Export the exact EF schema without connecting to a database.
if (args.Contains("--write-sql"))
{
    using var scope = app.Services.CreateScope();
    // Prepare the db value.
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    // Prepare the path value.
    var path = Path.GetFullPath("EduHub.EF.sql");
    // Wait for this operation to complete.
    await File.WriteAllTextAsync(path, db.Database.GenerateCreateScript());
    Console.WriteLine($"Schema exported: {path}");
    return;
}
// Wait for this operation to complete.
await Seed.Initialize(app.Services, app.Configuration);
app.Run();
