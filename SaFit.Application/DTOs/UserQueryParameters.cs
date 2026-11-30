using SaFit.Domain;

namespace SaFit.Application.DTOs;

public class UserQueryParameters
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;

    public string? SortBy { get; set; }      // "username" | "firstname" | "lastname"
    public string? SortOrder { get; set; }   // "asc" | "desc"

    public string? Search { get; set; }      // поиск по Username, Email, FirstName, LastName

    public UserCategory? Category { get; set; }
    public bool? IsActive { get; set; }
}
