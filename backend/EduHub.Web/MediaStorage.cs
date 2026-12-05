using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using EduHub.Services;

namespace EduHub.Web;

public sealed class MediaStorage(IConfiguration config, IWebHostEnvironment env, BackblazeStorage b2)
{
    public string Root => config["Media:StoragePath"] ?? Path.Combine(env.ContentRootPath, "App_Data", "media");
    private BlobContainerClient Container => new(config["Media:AzureConnectionString"]!, config["Media:AzureContainer"] ?? "eduhub-videos");
    public bool Cloud => !string.IsNullOrWhiteSpace(config["Media:AzureConnectionString"]);

    // Existing media keys retain their original provider; this setting selects new uploads.
    private string Provider => (config["Media:Provider"] ?? (Cloud ? "Azure" : "Local")).Trim().ToLowerInvariant();

    public async Task<string> Upload(IFormFile file, string ext, string contentType)
    {
        var name = Guid.NewGuid().ToString("N") + ext;
        await using var stream = file.OpenReadStream();
        if (Provider == "b2")
        {
            await b2.Upload(name, stream, contentType);
            return "b2:" + name;
        }
        if (Provider is not ("azure" or "local"))
            throw new AppError("Invalid media storage provider.", 503);
        if (Provider == "azure" && !Cloud)
            throw new AppError("Azure storage is not configured.", 503);
        if (Provider == "azure")
        {
            var container = Container;
            await container.CreateIfNotExistsAsync(PublicAccessType.None);
            await container.GetBlobClient(name).UploadAsync(stream, new BlobUploadOptions { HttpHeaders = new BlobHttpHeaders { ContentType = contentType } });
            return "azure:" + name;
        }
        Directory.CreateDirectory(Root);
        await using var target = File.Create(Path.Combine(Root, name));
        await stream.CopyToAsync(target);
        return name;
    }

    // A private blob is only exposed through a short-lived read-only SAS after authorization.
    public Uri SignedUrl(string key)
    {
        if (!Cloud) throw new AppError("Cloud media is not configured.", 503);
        var blob = Container.GetBlobClient(key);
        if (!blob.CanGenerateSasUri) throw new AppError("Cloud signing is not configured.", 503);
        return blob.GenerateSasUri(BlobSasPermissions.Read, DateTimeOffset.UtcNow.AddMinutes(20));
    }
}
