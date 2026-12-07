// Manage the available media storage providers.
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using EduHub.Services;
namespace EduHub.Web;
// Define the media storage type.
public sealed class MediaStorage(IConfiguration config, IWebHostEnvironment env, BackblazeStorage b2)
{
    public string Root => config["Media:StoragePath"] ?? Path.Combine(env.ContentRootPath, "App_Data", "media");
    private BlobContainerClient Container => new(config["Media:AzureConnectionString"]!, config["Media:AzureContainer"] ?? "eduhub-videos");
    public bool Cloud => !string.IsNullOrWhiteSpace(config["Media:AzureConnectionString"]);
    // Existing media keys retain their original provider; this setting selects new uploads.
    private string Provider => (config["Media:Provider"] ?? (Cloud ? "Azure" : "Local")).Trim().ToLowerInvariant();
    // Handle upload.
    public async Task<string> Upload(IFormFile file, string ext, string contentType)
    {
        // Prepare the name value.
        var name = Guid.NewGuid().ToString("N") + ext;
        // Wait for this operation to complete.
        await using var stream = file.OpenReadStream();
        // Check this condition before running the next operation.
        if (Provider == "b2")
        {
            // Wait for this operation to complete.
            await b2.Upload(name, stream, contentType);
            // Return the result to the caller.
            return "b2:" + name;
        }
        // Check this condition before running the next operation.
        if (Provider is not ("azure" or "local"))
        // Report the error to the caller.
        throw new AppError("Invalid media storage provider.", 503);
        // Check this condition before running the next operation.
        if (Provider == "azure" && !Cloud)
        // Report the error to the caller.
        throw new AppError("Azure storage is not configured.", 503);
        // Check this condition before running the next operation.
        if (Provider == "azure")
        {
            // Prepare the container value.
            var container = Container;
            // Wait for this operation to complete.
            await container.CreateIfNotExistsAsync(PublicAccessType.None);
            // Wait for this operation to complete.
            await container.GetBlobClient(name).UploadAsync(stream, new BlobUploadOptions
            {
                HttpHeaders = new BlobHttpHeaders
                {
                    ContentType = contentType
                }
            });
            // Return the result to the caller.
            return "azure:" + name;
        }
        Directory.CreateDirectory(Root);
        // Wait for this operation to complete.
        await using var target = File.Create(Path.Combine(Root, name));
        // Wait for this operation to complete.
        await stream.CopyToAsync(target);
        // Return the result to the caller.
        return name;
    }
    // A private blob is only exposed through a short-lived read-only SAS after authorization.
    public Uri SignedUrl(string key)
    {
        // Reject the request when this validation fails.
        if (!Cloud)
            throw new AppError("Cloud media is not configured.", 503);
        // Prepare the blob value.
        var blob = Container.GetBlobClient(key);
        // Reject the request when this validation fails.
        if (!blob.CanGenerateSasUri)
            throw new AppError("Cloud signing is not configured.", 503);
        // Return the result to the caller.
        return blob.GenerateSasUri(BlobSasPermissions.Read, DateTimeOffset.UtcNow.AddMinutes(20));
    }
}
