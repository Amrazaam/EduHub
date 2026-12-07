// Access the private Backblaze B2 bucket through the S3 API.
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using EduHub.Services;
namespace EduHub.Web;
// Private object storage using the Backblaze S3-compatible endpoint.
public sealed class BackblazeStorage(IConfiguration config, ILogger<BackblazeStorage> logger)
{
    // Handle required.
    private string Required(string name) =>
    config["Media:B2:" + name] is
    {
    }
    value && !string.IsNullOrWhiteSpace(value)
    ? value : throw new AppError("Backblaze storage is not configured.", 503);
    // Handle create client.
    private AmazonS3Client CreateClient()
    {
        // Prepare the endpoint value.
        var endpoint = Required("Endpoint");
        // Check this condition before running the next operation.
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) ||
        uri.Scheme != Uri.UriSchemeHttps ||
        !uri.Host.EndsWith(".backblazeb2.com", StringComparison.OrdinalIgnoreCase))
        // Report the error to the caller.
        throw new AppError("Invalid Backblaze endpoint.", 503);
        // Use explicit credentials; never fall back to the machine's AWS profile.
        return new AmazonS3Client(Required("KeyId"), Required("ApplicationKey"), new AmazonS3Config
        {
            ServiceURL = endpoint,
            AuthenticationRegion = Required("Region"),
            ForcePathStyle = true,
            // Avoid optional AWS-specific checksum trailers on S3-compatible storage.
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED
        });
    }
    // Handle upload.
    public async Task Upload(string key, Stream stream, string contentType)
    {
        using var client = CreateClient();
        try
        {
            // The bucket already exists and stays private; no public ACL is requested.
            await client.PutObjectAsync(new PutObjectRequest
            {
                BucketName = Required("Bucket"),
                Key = key,
                InputStream = stream,
                ContentType = contentType,
                AutoCloseStream = false,
                UseChunkEncoding = false
            });
        }
        catch (AmazonServiceException ex)
        {
            logger.LogWarning("Backblaze upload failed: {Code}, HTTP {Status}", ex.ErrorCode, (int)ex.StatusCode);
            // Report the error to the caller.
            throw new AppError("Cloud media upload failed.", 503);
        }
    }
    // Called only after the controller has checked access to the course or lesson.
    public async Task<Uri> SignedUrl(string key)
    {
        // Check this condition before running the next operation.
        if (string.IsNullOrWhiteSpace(key) || Path.GetFileName(key) != key)
        // Report the error to the caller.
        throw new AppError("Invalid media key.", 404);
        using var client = CreateClient();
        // Load url from the asynchronous operation.
        var url = await client.GetPreSignedURLAsync(new GetPreSignedUrlRequest
        {
            BucketName = Required("Bucket"),
            Key = key,
            Verb = HttpVerb.GET,
            Expires = DateTime.UtcNow.AddMinutes(20),
            Protocol = Protocol.HTTPS
        });
        // Return the result to the caller.
        return new Uri(url);
    }
}
