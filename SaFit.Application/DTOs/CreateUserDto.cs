using SaFit.Domain;

namespace SaFit.Application.DTOs;

public class CreateUserDto
{
    public string Username { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DateTime BirthDate { get; set; }
    public UserCategory Category { get; set; }
}
