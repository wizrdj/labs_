namespace SaFit.Application.DTOs;

public class UserRolesDto
{
    public Guid Id { get; set; }
    public string Username { get; set; } = "";
    public List<string> Roles { get; set; } = new();
}