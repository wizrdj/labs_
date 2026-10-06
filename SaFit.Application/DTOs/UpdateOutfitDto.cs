namespace SaFit.Application.DTOs;

// UserId не меняем. Id из маршрута.
public class UpdateOutfitDto
{
    public Guid? EventId { get; set; }
    public List<Guid> WardrobeItemIds { get; set; } = new();
    public string Caption { get; set; } = string.Empty;
}