using SaFit.Domain;

namespace SaFit.Application.DTOs;

// Сколько вещей в каждой категории гардероба (GroupBy по Category).
public class WardrobeCategoryCountDto
{
    public Category Category { get; set; }
    public int Count { get; set; }
}