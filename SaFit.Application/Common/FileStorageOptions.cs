namespace SaFit.Application.Common;

// Секция "FileStorage" в appsettings.json.
public class FileStorageOptions
{
    public const string SectionName = "FileStorage";

    public string RootPath { get; set; } = "storage";          // корень хранилища на диске (относительно рабочей папки API)
    public int MaxFileSizeMb { get; set; } = 50;
    public int MaxFilesPerBatch { get; set; } = 10;
    public int MaxBatchSizeMb { get; set; } = 100;
    public string PublicBaseUrl { get; set; } = "/api/files";  // префикс для Url в DTO

    public string[] AllowedExtensions { get; set; } =
    {
        ".jpg", ".jpeg", ".png", ".gif", ".webp",
        ".pdf", ".doc", ".docx", ".xls", ".xlsx"
    };

    public long MaxFileSizeBytes => MaxFileSizeMb * 1024L * 1024L;
    public long MaxBatchSizeBytes => MaxBatchSizeMb * 1024L * 1024L;
}

// Файл, пришедший на загрузку, без привязки к ASP.NET (IFormFile остаётся в контроллере).
public record FileUploadRequest(Stream Content, string FileName, string ContentType, long Length);
