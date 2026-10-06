namespace SaFit.Application.DTOs;

public class OutfitListDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Caption { get; set; } = string.Empty;
    public int ItemCount { get; set; }
}
