using SaFit.Domain;

namespace SaFit.Application.DTOs;

// Облегчённая карточка для СПИСКОВ (GET коллекции): только то, что нужно показать в ленте/сетке.
// Не тащим timestamps и лишние поля — списки должны быть лёгкими.
public class WardrobeItemListDto
{
    public Guid Id { get; set; }
    public string PhotoUrl { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public Category Category { get; set; }
    public Guid? PhotoFileId { get; set; }
    public string? ThumbnailUrl => PhotoFileId.HasValue ? $"/api/files/{PhotoFileId}/thumbnail?size=small" : null;
}