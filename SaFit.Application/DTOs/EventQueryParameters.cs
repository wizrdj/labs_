using SaFit.Domain;

namespace SaFit.Application.DTOs;

// Параметры запроса списка мероприятий. DateFrom/DateTo — фильтр по диапазону дат (расширенная функциональность).
public class EventQueryParameters
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;

    public string? SortBy { get; set; }      // напр. "title" | "date"
    public string? SortOrder { get; set; }   // "asc" | "desc"

    public string? Search { get; set; }      // поиск по Title

    public EventType? Type { get; set; }
    public DateTime? DateFrom { get; set; }  // мероприятия начиная с этой даты
    public DateTime? DateTo { get; set; }    // ... и до этой
}