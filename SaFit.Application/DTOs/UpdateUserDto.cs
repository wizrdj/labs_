using SaFit.Domain;

namespace SaFit.Application.DTOs;

// Username и Email не меняем — это идентификаторы. Id из маршрута.
public class UpdateUserDto
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateTime? DateOfBirth { get; set; }
    public string? PhoneNumber { get; set; }
    public UserCategory Category { get; set; }
}
