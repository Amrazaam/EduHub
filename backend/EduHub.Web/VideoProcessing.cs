// Process uploaded video files when FFmpeg is available.
using System.Diagnostics;
using EduHub.Services;
namespace EduHub.Web;
// External encoder, isolated from request and database logic.
public sealed class VideoProcessing(IConfiguration config, MediaStorage storage)
{
    public bool Enabled => !string.IsNullOrWhiteSpace(config["Media:FfmpegPath"]);
    private static readonly SemaphoreSlim EncoderSlots = new(1);
    // Handle store.
    public async Task<(string Key, string? Cover)> Store(IFormFile file, string extension, bool createCover, CancellationToken ct)
    {
        // Check this condition before running the next operation.
        if (!Enabled)
        // Return the result to the caller.
        return (await storage.Upload(file, extension, extension == ".mp4" ? "video/mp4" : "video/webm"), null);
        // Wait for this operation to complete.
        await EncoderSlots.WaitAsync(ct);
        // Prepare the temp value.
        var temp = Path.Combine(Path.GetTempPath(), "eduhub-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(temp);
            // Prepare the input value.
            var input = Path.Combine(temp, "input" + extension);
            // Prepare the video value.
            var video = Path.Combine(temp, "video.mp4");
            // Prepare the cover value.
            var cover = Path.Combine(temp, "cover.jpg");
            // Wait for this operation to complete.
            await using (var stream = File.Create(input)) await file.CopyToAsync(stream, ct);
            // Re-encode to widely supported H.264/AAC and limit the output resolution.
            await Run(["-i", input, "-map", "0:v:0", "-map", "0:a:0?", "-vf", "scale='min(1280,iw)':'min(720,ih)':force_original_aspect_ratio=decrease:force_divisible_by=2", "-c:v", "libx264", "-preset", "fast", "-crf", "24", "-threads", "2", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "96k", "-movflags", "+faststart", video], ct);
            string? coverKey = null;
            // Check this condition before running the next operation.
            if (createCover)
            {
                // Wait for this operation to complete.
                await Run(["-i", video, "-frames:v", "1", "-vf", "scale=640:-2", cover], ct);
                coverKey = await StoreFile(cover, ".jpg", "image/jpeg");
            }
            // Return the result to the caller.
            return (await StoreFile(video, ".mp4", "video/mp4"), coverKey);
        }
        finally
        {
            try
            {
                // Check this condition before running the next operation.
                if (Directory.Exists(temp))
                    Directory.Delete(temp, true);
            }
            finally
            {
                EncoderSlots.Release();
            }
        }
    }
    // Handle store file.
    private async Task<string> StoreFile(string path, string ext, string mime)
    {
        // Wait for this operation to complete.
        await using var stream = File.OpenRead(path);
        // Return the result to the caller.
        return await storage.Upload(new FormFile(stream, 0, stream.Length, "file", Path.GetFileName(path)), ext, mime);
    }
    // Handle run.
    private async Task Run(string[] args, CancellationToken ct)
    {
        // Create start for this operation.
        var start = new ProcessStartInfo(config["Media:FfmpegPath"]!)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true
        };
        // Process each item in the collection.
        foreach (var a in new[]
        {
            "-hide_banner",
            "-loglevel",
            "error",
            "-nostdin",
            "-y",
            "-protocol_whitelist",
            "file,pipe"
        }.Concat(args))
        start.ArgumentList.Add(a);
        using var process = new Process
        {
            StartInfo = start
        };
        try
        {
            process.Start();
        }
        catch (System.ComponentModel.Win32Exception)
        {
            // Report the error to the caller.
            throw new AppError("FFmpeg is not installed or its path is incorrect.", 503);
        }
        // Prepare the errors value.
        var errors = process.StandardError.ReadToEndAsync();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromMinutes(5));
        try
        {
            // Wait for this operation to complete.
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            // Check this condition before running the next operation.
            if (!process.HasExited)
                process.Kill(entireProcessTree: true);
            // Wait for this operation to complete.
            await process.WaitForExitAsync();
            // Report the error to the caller.
            throw new AppError("Video processing timed out or was cancelled.", 408);
        }
        // Wait for this operation to complete.
        await errors;
        // Reject the request when this validation fails.
        if (process.ExitCode != 0)
            throw new AppError("The video could not be processed. Choose a valid MP4 or WebM.");
    }
}
