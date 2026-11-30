using SaFit.Domain;

namespace SaFit.Application.DTOs;

// Что клиент присылает при создании мероприятия. Владелец — из токена, Id/CreatedAt проставит сервер.
public class CreateEventDto
{
    public string Title { get; set; } = string.Empty;
    public EventType Type { get; set; }
    public DateTime Date { get; set; }
    public string? DressCode { get; set; }
}
