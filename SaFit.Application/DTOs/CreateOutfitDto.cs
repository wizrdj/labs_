namespace SaFit.Application.DTOs;

public class CreateOutfitDto
{
    public Guid? EventId { get; set; }
    public List<Guid> WardrobeItemIds { get; set; } = new();
    public string Caption { get; set; } = string.Empty;
}
