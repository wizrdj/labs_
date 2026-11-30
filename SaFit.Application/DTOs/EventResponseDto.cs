using SaFit.Domain;

namespace SaFit.Application.DTOs;

// Полная карточка мероприятия для клиента. IsExpired — вычисляемое поле (маппится из метода сущности).
public class EventResponseDto : SaFit.Application.Common.IOwnedResource
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public EventType Type { get; set; }
    public DateTime Date { get; set; }
    public string? DressCode { get; set; }
    public bool IsExpired { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
