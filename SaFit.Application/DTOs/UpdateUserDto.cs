using SaFit.Domain;

namespace SaFit.Application.DTOs;

// Username не меняем — это хэндл. Id из маршрута.
public class UpdateUserDto
{
    public string Name { get; set; } = string.Empty;
    public DateTime BirthDate { get; set; }
    public UserCategory Category { get; set; }
}
