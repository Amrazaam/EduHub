// Handle HTTP requests for media.
using EduHub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
namespace EduHub.Web.Controllers;
[ApiController, Route("api/media")]
// Define the media controller type.
public class MediaController(LearningService svc, IWebHostEnvironment env, MediaStorage storage, VideoProcessing processor, BackblazeStorage b2) : ControllerBase
{
    private string U => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    [Authorize(Roles = "Instructor"), HttpPost("{id:int}"), RequestSizeLimit(110_000_000), RequestFormLimits(MultipartBodyLengthLimit = 110_000_000)]
    // Handle upload.
    public async Task<IActionResult> Upload(int id, [FromForm] IFormFile file)
    {
        // Load lesson from the asynchronous operation.
        var lesson = await svc.OwnLesson(id, U);
        // Reject the request when this validation fails.
        if (file.Length is <= 0 or > 100_000_000)
            throw new AppError("Upload an MP4 or WebM up to 100 MB.");
        // Prepare the ext value.
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        // Reject the request when this validation fails.
        if (ext is not (".mp4" or ".webm"))
            throw new AppError("Only MP4 and WebM supported.");
        // Wait for this operation to complete.
        await using (var input = file.OpenReadStream())
        {
            // Create head for this operation.
            var head = new byte[12];
            // Load n from the asynchronous operation.
            var n = await input.ReadAtLeastAsync(head, 12, false);
            // Prepare the mp4 value.
            var mp4 = n >= 8 && head.AsSpan(4, 4).SequenceEqual("ftyp"u8);
            // Create webm for this operation.
            var webm = n >= 4 && head.AsSpan(0, 4).SequenceEqual(new byte[]
            {
                0x1a,
                0x45,
                0xdf,
                0xa3
            });
            // Reject the request when this validation fails.
            if (!(ext == ".mp4" && mp4) && !(ext == ".webm" && webm))
                throw new AppError("Invalid video file.");
        }
        // Load result from the asynchronous operation.
        var result = await processor.Store(file, ext, string.IsNullOrWhiteSpace(lesson.Section.Course.ThumbnailUrl), HttpContext.RequestAborted);
        // Wait for this operation to complete.
        await svc.SetStorage(id, U, result.Key);
        // Check this condition before running the next operation.
        if (result.Cover != null && string.IsNullOrWhiteSpace(lesson.Section.Course.ThumbnailUrl))
        // Wait for this operation to complete.
        await svc.SetThumbnail(lesson.Section.CourseId, U, result.Cover);
        // Return the result to the caller.
        return Ok(new
        {
            message = "Uploaded"
        });
    }
    [Authorize, HttpGet("{id:int}")]
    // Handle get.
    public async Task<IActionResult> Get(int id)
    {
        // Load lesson from the asynchronous operation.
        var lesson = await svc.GetLesson(id);
        // Check the database or service result before continuing.
        if (!await svc.MediaAccess(lesson, U, User.IsInRole("Admin")))
            return Forbid();
        // Prepare the key value.
        var key = lesson.StorageKey;
        // Stop here if this condition is met.
        if (string.IsNullOrWhiteSpace(key))
            return NotFound();
        // Check this condition before running the next operation.
        if (key.StartsWith("b2:", StringComparison.Ordinal))
        // Return the result to the caller.
        return Redirect((await b2.SignedUrl(key[3..])).ToString());
        // Stop here if this condition is met.
        if (key.StartsWith("azure:"))
            return Redirect(storage.SignedUrl(key[6..]).ToString());
        // Stop here if this condition is met.
        if (Path.GetFileName(key) != key)
            return NotFound();
        // Prepare the path value.
        var path = Path.Combine(storage.Root, key);
        // Check this condition before running the next operation.
        if (key == "demo.mp4" && !System.IO.File.Exists(path))
            path = Path.Combine(env.ContentRootPath, "App_Data", "media", key);
        // Stop here if this condition is met.
        if (!System.IO.File.Exists(path))
            return NotFound();
        // Return the result to the caller.
        return PhysicalFile(path, path.EndsWith(".webm") ? "video/webm" : "video/mp4", enableRangeProcessing: true);
    }
    [Authorize(Roles = "Instructor"), HttpPost("thumbnail/{id:int}"), RequestSizeLimit(6_000_000)]
    // Handle thumbnail.
    public async Task<IActionResult> Thumbnail(int id, [FromForm] IFormFile file)
    {
        // Load course from the asynchronous operation.
        var course = await svc.Own(id, U);
        // Reject the request when this validation fails.
        if (course.Status != "Draft" || file.Length is <= 0 or > 5_000_000)
            throw new AppError("Draft courses only; images up to 5 MB.");
        // Accept raster images only and check file signatures; SVG/HTML uploads are not permitted.
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        // Wait for this operation to complete.
        await using var stream = file.OpenReadStream();
        // Create header for this operation.
        var header = new byte[12];
        // Load count from the asynchronous operation.
        var count = await stream.ReadAtLeastAsync(header, 12, false);
        // Prepare the jpeg value.
        var jpeg = count >= 3 && header[0] == 255 && header[1] == 216 && header[2] == 255;
        // Create png for this operation.
        var png = count >= 8 && header.AsSpan(0, 8).SequenceEqual(new byte[]
        {
            137,
            80,
            78,
            71,
            13,
            10,
            26,
            10
        });
        // Reject the request when this validation fails.
        if (!(jpeg && ext is (".jpg" or ".jpeg")) && !(png && ext == ".png"))
            throw new AppError("Choose a JPEG or PNG image.");
        // Load key from the asynchronous operation.
        var key = await storage.Upload(file, ext, jpeg ? "image/jpeg" : "image/png");
        // Wait for this operation to complete.
        await svc.SetThumbnail(id, U, key);
        // Return the result to the caller.
        return Ok();
    }
    [AllowAnonymous, HttpGet("thumbnail/{id:int}")]
    // Handle thumbnail image.
    public async Task<IActionResult> ThumbnailImage(int id)
    {
        // Load course from the asynchronous operation.
        var course = await svc.GetCourse(id);
        // Stop here if this condition is met.
        if (course.Status != "Published" && course.InstructorId != U && !User.IsInRole("Admin"))
            return NotFound();
        // Prepare the prefix value.
        var prefix = "/api/media/thumbnail/" + id + "?key=";
        // Stop here if this condition is met.
        if (!course.ThumbnailUrl.StartsWith(prefix))
            return NotFound();
        // Prepare the key value.
        var key = course.ThumbnailUrl[prefix.Length..];
        // Check this condition before running the next operation.
        if (key.StartsWith("b2:", StringComparison.Ordinal))
        // Return the result to the caller.
        return Redirect((await b2.SignedUrl(key[3..])).ToString());
        // Stop here if this condition is met.
        if (key.StartsWith("azure:"))
            return Redirect(storage.SignedUrl(key[6..]).ToString());
        // Stop here if this condition is met.
        if (Path.GetFileName(key) != key)
            return NotFound();
        // Prepare the path value.
        var path = Path.Combine(storage.Root, key);
        // Stop here if this condition is met.
        if (!System.IO.File.Exists(path))
            return NotFound();
        // Return the result to the caller.
        return PhysicalFile(path, path.EndsWith(".png") ? "image/png" : "image/jpeg");
    }
}
