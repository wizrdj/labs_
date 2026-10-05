using SaFit.Domain;

namespace SaFit.Application.DTOs;

// Параметры запроса списка вещей: приходят из query-string (?page=2&search=red&category=0 ...).
// Все nullable-фильтры опциональны: не задан => не фильтруем по нему.
public class WardrobeItemQueryParameters
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;

    public string? SortBy { get; set; }      // напр. "color" | "createdAt"
    public string? SortOrder { get; set; }   // "asc" | "desc"

    public string? Search { get; set; }      // поиск по Color (частичное совпадение)

    public Category? Category { get; set; }
    public Season? Season { get; set; }
    public Formality? Formality { get; set; }
}
