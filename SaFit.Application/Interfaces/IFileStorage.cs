namespace SaFit.Application.Interfaces;

// Физическое хранилище файлов. Реализация в Infrastructure — локальный диск (LocalFileStorage);
// под S3/MinIO будет другая реализация, сервисы и контроллеры не изменятся.
// Все пути — ОТНОСИТЕЛЬНЫЕ корня хранилища, с прямыми слэшами: "2026/12/01/{guid}.jpg".
public interface IFileStorage
{
    Task SaveAsync(string relativePath, Stream content, CancellationToken ct = default);
    Task<Stream> OpenReadAsync(string relativePath, CancellationToken ct = default);
    Task<bool> ExistsAsync(string relativePath, CancellationToken ct = default);
    Task<long> GetSizeAsync(string relativePath, CancellationToken ct = default);
    Task DeleteAsync(string relativePath, CancellationToken ct = default);
    Task DeleteDirectoryAsync(string relativeDir, CancellationToken ct = default);
    Task<IReadOnlyList<string>> ListAsync(string relativeDir, CancellationToken ct = default);
}

public record ImageDimensions(int Width, int Height, string Format);

// Обработка изображений. Реализация — ImageSharp в Infrastructure.
public interface IImageProcessor
{
    Task<ImageDimensions?> IdentifyAsync(Stream content, CancellationToken ct = default);

    // Превью: вписать в width×height с сохранением пропорций, JPEG quality 85. Возвращает новый поток.
    Task<Stream> CreateThumbnailAsync(Stream content, int width, int height, CancellationToken ct = default);

    // Оптимизация оригинала: удалить EXIF/метаданные, пережать JPEG на quality 90. Возвращает новый поток.
    Task<Stream> OptimizeAsync(Stream content, string contentType, CancellationToken ct = default);
}
