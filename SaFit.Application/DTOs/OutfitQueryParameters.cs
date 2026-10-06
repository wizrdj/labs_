namespace SaFit.Application.DTOs;

public class OutfitQueryParameters
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;

    public string? SortBy { get; set; }      // "caption" | "createdAt"
    public string? SortOrder { get; set; }

    public string? Search { get; set; }      // поиск по Caption
    public Guid? UserId { get; set; }         // фильтр по автору
}
