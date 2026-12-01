namespace SaFit.Application.DTOs;

public class FileMetadataDto
{
    public Guid Id { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long Size { get; set; }
    public bool IsPublic { get; set; }
    public DateTime UploadedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public int DownloadCount { get; set; }
    public int? Width { get; set; }
    public int? Height { get; set; }
    public string Url { get; set; } = string.Empty;           // /api/files/{id}
    public string? ThumbnailUrl { get; set; }                 // /api/files/{id}/thumbnail?size=small — только для изображений
    public string FileType => ContentType.StartsWith("image/") ? "image" : "document";
}

public class FileQueryParameters
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Kind { get; set; }       // "image" | "document"
    public string? Search { get; set; }     // по OriginalFileName
    public string? SortOrder { get; set; } = "desc";   // по дате загрузки
}

public class ChunkUploadResultDto
{
    public string UploadId { get; set; } = string.Empty;
    public int ReceivedChunks { get; set; }
    public int TotalChunks { get; set; }
    public bool Completed { get; set; }
    public double Progress => TotalChunks == 0 ? 0 : Math.Round(100.0 * ReceivedChunks / TotalChunks, 1);
    public FileMetadataDto? File { get; set; }
}

public class OutfitImageDto
{
    public Guid FileId { get; set; }
    public int Order { get; set; }
    public string Url { get; set; } = string.Empty;
    public string? ThumbnailUrl { get; set; }
    public int? Width { get; set; }
    public int? Height { get; set; }
    public long FileSize { get; set; }                        // для показа размера на фронте
    public string FileType { get; set; } = string.Empty;      // "image" | "document" — для иконки
}

public class SetPhotoDto
{
    public Guid? FileId { get; set; }
}

public class AttachImageDto
{
    public Guid FileId { get; set; }
    public int Order { get; set; }
}
