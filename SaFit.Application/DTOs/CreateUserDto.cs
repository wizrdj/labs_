using SaFit.Domain;

namespace SaFit.Application.DTOs;

// Создание пользователя администратором (POST /api/users). Обычная регистрация — через /api/auth/register.
public class CreateUserDto
{
    public string Email { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateTime? DateOfBirth { get; set; }
    public string? PhoneNumber { get; set; }
    public UserCategory Category { get; set; }
}
