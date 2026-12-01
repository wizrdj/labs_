using SaFit.Domain;

namespace SaFit.Application.DTOs;

// Что сервер ОТДАЁТ клиенту по одной вещи — полная карточка, включая серверные поля.
public class WardrobeItemResponseDto : SaFit.Application.Common.IOwnedResource
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string PhotoUrl { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public Category Category { get; set; }
    public Season Season { get; set; }
    public Formality Formality { get; set; }
    // Лаба 5: загруженное фото — URL превью и оригинала (null, если фото не загружено)
    public Guid? PhotoFileId { get; set; }
    public string? PhotoThumbnailUrl => PhotoFileId.HasValue ? $"/api/files/{PhotoFileId}/thumbnail?size=small" : null;
    public string? PhotoFileUrl => PhotoFileId.HasValue ? $"/api/files/{PhotoFileId}" : null;
    public long? PhotoFileSize { get; set; }          // размер фото в байтах (если файл загружен)
    public string? PhotoFileType { get; set; }        // "image" | "document"
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}