using SaFit.Domain;

namespace SaFit.Application.DTOs;

// Полное обновление мероприятия (PUT). UserId не меняем, Id — из маршрута.
public class UpdateEventDto
{
    public string Title { get; set; } = string.Empty;
    public EventType Type { get; set; }
    public DateTime Date { get; set; }
    public string? DressCode { get; set; }
}
