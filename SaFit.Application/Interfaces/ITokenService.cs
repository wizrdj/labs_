using SaFit.Domain;

namespace SaFit.Application.Interfaces;

public record AccessTokenResult(string Token, DateTime ExpiresAt);

// Генерация и разбор JWT. Реализация в Infrastructure (знает про JwtOptions и подпись).
public interface ITokenService
{
    // Access-токен: claims пользователя + роли + custom claims из UserClaim.
    AccessTokenResult GenerateAccessToken(User user, IEnumerable<string> roles, IEnumerable<UserClaim> extraClaims);

    // Refresh-токен — криптослучайная строка. Клиенту уходит сырой, в базу — хеш.
    string GenerateRefreshToken();
    string HashToken(string token);

    // UserId из истёкшего access-токена: подпись проверяем, срок — нет (для /refresh).
    Guid? GetUserIdFromExpiredToken(string accessToken);

    int RefreshTokenExpirationDays { get; }
}
