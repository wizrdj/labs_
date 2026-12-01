namespace SaFit.Domain;

// Метаданные загруженного файла. Сам файл лежит в хранилище (диск за IFileStorage) по Path,
// в базе — только описание. Hash — SHA256 содержимого, для дедупликации.
public class FileMetadata : BaseEntity
{
    public string FileName { get; private set; }          // имя в хранилище: {guid}.jpg
    public string OriginalFileName { get; private set; }  // как назвал клиент (только для показа)
    public string ContentType { get; private set; }
    public long Size { get; private set; }
    public Guid UploadedBy { get; private set; }
    public User? Uploader { get; private set; }
    public DateTime UploadedAt { get; private set; }
    public string Path { get; private set; }              // относительный путь: 2026/12/01/{guid}.jpg
    public string Hash { get; private set; }
    public bool IsPublic { get; private set; }
    public DateTime? ExpiresAt { get; private set; }
    public int DownloadCount { get; private set; }
    public int? Width { get; private set; }
    public int? Height { get; private set; }
    public bool IsDeleted { get; private set; }

    public ICollection<OutfitAttachment> OutfitAttachments { get; private set; } = new List<OutfitAttachment>();

    private FileMetadata() { FileName = ""; OriginalFileName = ""; ContentType = ""; Path = ""; Hash = ""; }

    public FileMetadata(string fileName, string originalFileName, string contentType, long size,
        Guid uploadedBy, string path, string hash, bool isPublic, DateTime? expiresAt)
    {
        FileName = fileName;
        OriginalFileName = originalFileName;
        ContentType = contentType;
        Size = size;
        UploadedBy = uploadedBy;
        UploadedAt = DateTime.UtcNow;
        Path = path;
        Hash = hash;
        IsPublic = isPublic;
        ExpiresAt = expiresAt;
        DownloadCount = 0;
    }

    public bool IsImage => ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase);
    public bool IsExpired => ExpiresAt.HasValue && ExpiresAt.Value <= DateTime.UtcNow;

    public void SetDimensions(int width, int height) { Width = width; Height = height; }
    public void IncrementDownloads() { DownloadCount++; }
    public void SoftDelete() { IsDeleted = true; UpdatedAt = DateTime.UtcNow; }

    // Может ли пользователь читать файл: публичный — все, иначе владелец или админ.
    public bool CanBeAccessedBy(Guid userId, bool isAdmin) => IsPublic || isAdmin || UploadedBy == userId;

    // Имя файла превью рядом с оригиналом: {guid}_small.jpg
    public string ThumbnailPath(string size)
    {
        var dir = System.IO.Path.GetDirectoryName(Path)?.Replace('\\', '/') ?? "";
        var stem = System.IO.Path.GetFileNameWithoutExtension(FileName);
        return string.IsNullOrEmpty(dir) ? $"{stem}_{size}.jpg" : $"{dir}/{stem}_{size}.jpg";
    }
}

// M2M образ ↔ файл: фото/коллажи образа с порядком показа.
public class OutfitAttachment
{
    public Guid OutfitId { get; private set; }
    public Outfit? Outfit { get; private set; }
    public Guid FileId { get; private set; }
    public FileMetadata? File { get; private set; }
    public int Order { get; private set; }
    public DateTime AttachedAt { get; private set; }

    private OutfitAttachment() { }
    public OutfitAttachment(Guid outfitId, Guid fileId, int order)
    {
        OutfitId = outfitId;
        FileId = fileId;
        Order = order;
        AttachedAt = DateTime.UtcNow;
    }
}
