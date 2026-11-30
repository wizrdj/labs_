using SaFit.Application.Interfaces;

namespace SaFit.Infrastructure.Auth;

// BCrypt: медленный по дизайну хеш с встроенной солью и work factor (11 раундов ≈ 2^11 итераций).
// Соль генерируем отдельно и храним в PasswordSalt — по спецификации; сама она также зашита в хеш.
public class BcryptPasswordHasher : IPasswordHasher
{
    private const int WorkFactor = 11;

    public string GenerateSalt() => BCrypt.Net.BCrypt.GenerateSalt(WorkFactor);

    public string Hash(string password, string salt) => BCrypt.Net.BCrypt.HashPassword(password, salt);

    // Verify читает соль и work factor из самого хеша, поэтому salt передавать не нужно.
    public bool Verify(string password, string hash)
    {
        try { return BCrypt.Net.BCrypt.Verify(password, hash); }
        catch (Exception) { return false; }   // битый хеш в базе — это «не совпало», а не 500
    }
}
