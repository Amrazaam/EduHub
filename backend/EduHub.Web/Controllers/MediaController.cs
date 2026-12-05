using EduHub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace EduHub.Web.Controllers;

[ApiController, Route("api/media")]
public class MediaController(LearningService svc, IWebHostEnvironment env, MediaStorage storage, VideoProcessing processor, BackblazeStorage b2) : ControllerBase
{
    private string U => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    [Authorize(Roles = "Instructor"), HttpPost("{id:int}"), RequestSizeLimit(110_000_000), RequestFormLimits(MultipartBodyLengthLimit = 110_000_000)]
    public async Task<IActionResult> Upload(int id, [FromForm] IFormFile file)
    {
        var lesson = await svc.OwnLesson(id, U);
        if (file.Length is <= 0 or > 100_000_000) throw new AppError("Upload an MP4 or WebM up to 100 MB.");
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext is not (".mp4" or ".webm")) throw new AppError("Only MP4 and WebM supported.");
        await using (var input = file.OpenReadStream())
        {
            var head = new byte[12];
            var n = await input.ReadAtLeastAsync(head, 12, false);
            var mp4 = n >= 8 && head.AsSpan(4,4).SequenceEqual("ftyp"u8);
            var webm = n >= 4 && head.AsSpan(0,4).SequenceEqual(new byte[] {0x1a,0x45,0xdf,0xa3});
            if (!(ext == ".mp4" && mp4) && !(ext == ".webm" && webm)) throw new AppError("Invalid video file.");
        }
        var result = await processor.Store(file, ext, string.IsNullOrWhiteSpace(lesson.Section.Course.ThumbnailUrl), HttpContext.RequestAborted);
        await svc.SetStorage(id, U, result.Key);
        if (result.Cover != null && string.IsNullOrWhiteSpace(lesson.Section.Course.ThumbnailUrl))
            await svc.SetThumbnail(lesson.Section.CourseId, U, result.Cover);
        return Ok(new { message = "Uploaded" });
    }
    [Authorize, HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var lesson = await svc.GetLesson(id);
        if (!await svc.MediaAccess(lesson, U, User.IsInRole("Admin"))) return Forbid();
        var key = lesson.StorageKey;
        if (string.IsNullOrWhiteSpace(key)) return NotFound();
        if (key.StartsWith("b2:", StringComparison.Ordinal))
            return Redirect((await b2.SignedUrl(key[3..])).ToString());
        if (key.StartsWith("azure:")) return Redirect(storage.SignedUrl(key[6..]).ToString());
        if (Path.GetFileName(key) != key) return NotFound();
        var path = Path.Combine(storage.Root, key);
        if (key == "demo.mp4" && !System.IO.File.Exists(path)) path = Path.Combine(env.ContentRootPath, "App_Data", "media", key);
        if (!System.IO.File.Exists(path)) return NotFound();
        return PhysicalFile(path, path.EndsWith(".webm") ? "video/webm" : "video/mp4", enableRangeProcessing: true);
    }

    [Authorize(Roles = "Instructor"), HttpPost("thumbnail/{id:int}"), RequestSizeLimit(6_000_000)]
    public async Task<IActionResult> Thumbnail(int id, [FromForm] IFormFile file)
    {
        var course = await svc.Own(id, U);
        if (course.Status != "Draft" || file.Length is <= 0 or > 5_000_000) throw new AppError("Draft courses only; images up to 5 MB.");
        // Accept raster images only and check file signatures; SVG/HTML uploads are not permitted.
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        await using var stream = file.OpenReadStream();
        var header = new byte[12];
        var count = await stream.ReadAtLeastAsync(header, 12, false);
        var jpeg = count >= 3 && header[0] == 255 && header[1] == 216 && header[2] == 255;
        var png = count >= 8 && header.AsSpan(0, 8).SequenceEqual(new byte[] {137,80,78,71,13,10,26,10});
        if (!(jpeg && ext is (".jpg" or ".jpeg")) && !(png && ext == ".png")) throw new AppError("Choose a JPEG or PNG image.");
        var key = await storage.Upload(file, ext, jpeg ? "image/jpeg" : "image/png");
        await svc.SetThumbnail(id, U, key);
        return Ok();
    }
    [AllowAnonymous, HttpGet("thumbnail/{id:int}")]
    public async Task<IActionResult> ThumbnailImage(int id)
    {
        var course = await svc.GetCourse(id);
        if (course.Status != "Published" && course.InstructorId != U && !User.IsInRole("Admin")) return NotFound();
        var prefix = "/api/media/thumbnail/" + id + "?key=";
        if (!course.ThumbnailUrl.StartsWith(prefix)) return NotFound();
        var key = course.ThumbnailUrl[prefix.Length..];
        if (key.StartsWith("b2:", StringComparison.Ordinal))
            return Redirect((await b2.SignedUrl(key[3..])).ToString());
        if (key.StartsWith("azure:")) return Redirect(storage.SignedUrl(key[6..]).ToString());
        if (Path.GetFileName(key) != key) return NotFound();
        var path = Path.Combine(storage.Root, key);
        if (!System.IO.File.Exists(path)) return NotFound();
        return PhysicalFile(path, path.EndsWith(".png") ? "image/png" : "image/jpeg");
    }
}
