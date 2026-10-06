using SaFit.Domain;

namespace SaFit.Application.DTOs;

// Что клиент присылает при создании мероприятия. Id/CreatedAt проставит сервер.
public class CreateEventDto
{
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public EventType Type { get; set; }
    public DateTime Date { get; set; }
    public string? DressCode { get; set; }
}
