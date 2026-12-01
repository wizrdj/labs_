namespace SaFit.Application.DTOs;

public class CreateOutfitDto
{
    public Guid? EventId { get; set; }
    public List<Guid> WardrobeItemIds { get; set; } = new();
    public string Caption { get; set; } = string.Empty;
    // Лаба 5: сразу прикрепить к образу свои загруженные изображения (порядок = порядок в списке).
    public List<Guid> ImageIds { get; set; } = new();
}
