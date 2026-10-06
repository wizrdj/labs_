using SaFit.Domain;

namespace SaFit.Application.DTOs;

// Облегчённая карточка мероприятия для списков.
public class EventListDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public EventType Type { get; set; }
    public DateTime Date { get; set; }
}
