using Google.Apis.Auth.OAuth2;
using Google.Apis.Drive.v3;
using Google.Apis.Services;

namespace PosStockApi.Services;

public interface IGoogleDriveService
{
    Task<string> DownloadToTempAsync(string fileId);
}

public class GoogleDriveService : IGoogleDriveService
{
    private readonly IConfiguration _config;
    private readonly ILogger<GoogleDriveService> _logger;

    public GoogleDriveService(IConfiguration config, ILogger<GoogleDriveService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task<string> DownloadToTempAsync(string fileId)
    {
        var credential = await GetCredentialAsync();

        var service = new DriveService(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName = "PosStockReport",
        });

        // Get file metadata first (to get the file name)
        var fileRequest = service.Files.Get(fileId);
        fileRequest.Fields = "id, name, size";
        var fileMeta = await fileRequest.ExecuteAsync();
        _logger.LogInformation("Downloading from Google Drive: {Name} ({Size} bytes)", fileMeta.Name, fileMeta.Size);

        // Download the file content
        var tempDir = _config["TempFiles:Path"] ?? "temp";
        Directory.CreateDirectory(tempDir);
        var tempPath = Path.Combine(tempDir, $"gdrive_{fileId}_{DateTime.UtcNow.Ticks}.db");

        var downloadRequest = service.Files.Get(fileId);
        using var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write);
        await downloadRequest.DownloadAsync(stream);

        _logger.LogInformation("Downloaded to temp: {Path}", tempPath);
        return tempPath;
    }

    private async Task<GoogleCredential> GetCredentialAsync()
    {
        // Option 1: Service account JSON file path from config
        var keyPath = _config["GoogleDrive:ServiceAccountKeyPath"];
        if (!string.IsNullOrEmpty(keyPath) && File.Exists(keyPath))
        {
            using var stream = File.OpenRead(keyPath);
            return GoogleCredential.FromStream(stream)
                .CreateScoped("https://www.googleapis.com/auth/drive.readonly");
        }

        // Option 2: Base64 encoded JSON from environment variable
        var base64Json = Environment.GetEnvironmentVariable("GOOGLE_SERVICE_ACCOUNT_JSON");
        if (!string.IsNullOrEmpty(base64Json))
        {
            var json = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(base64Json));
            using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(json));
            return GoogleCredential.FromStream(stream)
                .CreateScoped("https://www.googleapis.com/auth/drive.readonly");
        }

        // Option 3: Application Default Credentials (works on GCP, local gcloud auth)
        return await GoogleCredential.GetApplicationDefaultAsync();
    }
}