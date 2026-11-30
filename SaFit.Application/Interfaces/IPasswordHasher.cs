namespace SaFit.Application.Interfaces;

// Хеширование паролей. Реализация — BCrypt в Infrastructure.
public interface IPasswordHasher
{
    string GenerateSalt();
    string Hash(string password, string salt);
    bool Verify(string password, string hash);
}
