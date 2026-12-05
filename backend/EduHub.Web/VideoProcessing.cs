using System.Diagnostics;
using EduHub.Services;

namespace EduHub.Web;

// External encoder, isolated from request and database logic.
public sealed class VideoProcessing(IConfiguration config, MediaStorage storage)
{
    public bool Enabled => !string.IsNullOrWhiteSpace(config["Media:FfmpegPath"]);
    private static readonly SemaphoreSlim EncoderSlots = new(1);

    public async Task<(string Key, string? Cover)> Store(IFormFile file, string extension, bool createCover, CancellationToken ct)
    {
        if (!Enabled)
            return (await storage.Upload(file, extension, extension == ".mp4" ? "video/mp4" : "video/webm"), null);
        await EncoderSlots.WaitAsync(ct);
        var temp = Path.Combine(Path.GetTempPath(), "eduhub-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(temp);
            var input = Path.Combine(temp, "input" + extension);
            var video = Path.Combine(temp, "video.mp4");
            var cover = Path.Combine(temp, "cover.jpg");
            await using (var stream = File.Create(input)) await file.CopyToAsync(stream, ct);
            // Re-encode to widely supported H.264/AAC and limit the output resolution.
            await Run(["-i", input, "-map", "0:v:0", "-map", "0:a:0?", "-vf", "scale='min(1280,iw)':'min(720,ih)':force_original_aspect_ratio=decrease:force_divisible_by=2", "-c:v", "libx264", "-preset", "fast", "-crf", "24", "-threads", "2", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "96k", "-movflags", "+faststart", video], ct);
            string? coverKey = null;
            if (createCover)
            {
                await Run(["-i", video, "-frames:v", "1", "-vf", "scale=640:-2", cover], ct);
                coverKey = await StoreFile(cover, ".jpg", "image/jpeg");
            }
            return (await StoreFile(video, ".mp4", "video/mp4"), coverKey);
        }
        finally
        {
            try { if (Directory.Exists(temp)) Directory.Delete(temp, true); }
            finally { EncoderSlots.Release(); }
        }
    }

    private async Task<string> StoreFile(string path, string ext, string mime)
    {
        await using var stream = File.OpenRead(path);
        return await storage.Upload(new FormFile(stream, 0, stream.Length, "file", Path.GetFileName(path)), ext, mime);
    }

    private async Task Run(string[] args, CancellationToken ct)
    {
        var start = new ProcessStartInfo(config["Media:FfmpegPath"]!)
        { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true };
        foreach (var a in new[] { "-hide_banner", "-loglevel", "error", "-nostdin", "-y", "-protocol_whitelist", "file,pipe" }.Concat(args))
            start.ArgumentList.Add(a);
        using var process = new Process { StartInfo = start };
        try { process.Start(); }
        catch (System.ComponentModel.Win32Exception) { throw new AppError("FFmpeg is not installed or its path is incorrect.", 503); }
        var errors = process.StandardError.ReadToEndAsync();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromMinutes(5));
        try { await process.WaitForExitAsync(timeout.Token); }
        catch (OperationCanceledException)
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync();
            throw new AppError("Video processing timed out or was cancelled.", 408);
        }
        await errors;
        if (process.ExitCode != 0) throw new AppError("The video could not be processed. Choose a valid MP4 or WebM.");
    }
}
