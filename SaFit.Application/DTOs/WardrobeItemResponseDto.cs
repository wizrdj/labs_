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
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}