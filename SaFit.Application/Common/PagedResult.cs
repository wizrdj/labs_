namespace SaFit.Application.Common;

// Обёртка над страницей результатов + метаданные пагинации.
// TotalPages/HasNextPage/HasPreviousPage вычисляются сами из TotalCount и размера страницы.
public class PagedResult<T>
{
    public IEnumerable<T> Items { get; set; } = new List<T>();
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }

    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling(TotalCount / (double)PageSize) : 0;
    public bool HasNextPage => PageNumber < TotalPages;
    public bool HasPreviousPage => PageNumber > 1;
}