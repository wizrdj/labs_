using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SaFit.Application.Common;
using SaFit.Application.Interfaces;
using SaFit.Domain;

namespace SaFit.Infrastructure.Auth;

// JWT = header.payload.signature. Payload — claims (кто, какие роли, до когда), подпись — HMAC-SHA256
// секретом из конфига. Сервер не хранит выданные access-токены: он проверяет подпись и срок.
public class JwtTokenService : ITokenService
{
    private readonly JwtOptions _options;
    private readonly SymmetricSecurityKey _key;

    public JwtTokenService(IOptions<JwtOptions> options)
    {
        _options = options.Value;
        if (string.IsNullOrWhiteSpace(_options.Secret) || _options.Secret.Length < 32)
            throw new InvalidOperationException("Jwt:Secret должен быть не короче 32 символов.");
        _key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Secret));
    }

    public int RefreshTokenExpirationDays => _options.RefreshTokenExpirationDays;

    public AccessTokenResult GenerateAccessToken(User user, IEnumerable<string> roles, IEnumerable<UserClaim> extraClaims)
    {
        var expires = DateTime.UtcNow.AddMinutes(_options.AccessTokenExpirationMinutes);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.GivenName, user.FirstName),
            new(ClaimTypes.Surname, user.LastName),
            new("EmailConfirmed", user.IsEmailConfirmed ? "True" : "False"),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),   // уникальный id токена
        };

        if (user.DateOfBirth.HasValue)
            claims.Add(new Claim(ClaimTypes.DateOfBirth, user.DateOfBirth.Value.ToString("yyyy-MM-dd")));

        // Роли — отдельным claim на каждую: [Authorize(Roles = "Admin")] ищет именно ClaimTypes.Role.
        foreach (var role in roles)
            claims.Add(new Claim(ClaimTypes.Role, role));

        // Custom claims из таблицы UserClaim (SubscriptionLevel=Premium и т.п.)
        foreach (var c in extraClaims)
            claims.Add(new Claim(c.ClaimType, c.ClaimValue));

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expires,
            signingCredentials: new SigningCredentials(_key, SecurityAlgorithms.HmacSha256));

        return new AccessTokenResult(new JwtSecurityTokenHandler().WriteToken(token), expires);
    }

    // 64 случайных байта → Base64. Непредсказуем, не содержит данных, живёт только в руках клиента.
    public string GenerateRefreshToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

    // В базе храним SHA256(refresh): утечка таблицы сессий не даёт воспользоваться токенами.
    public string HashToken(string token)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(bytes);
    }

    // Для /refresh: подпись и issuer/audience проверяем, срок жизни — нет (токен и должен быть истёкшим).
    public Guid? GetUserIdFromExpiredToken(string accessToken)
    {
        var parameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = _options.Issuer,
            ValidateAudience = true,
            ValidAudience = _options.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = _key,
            ValidateLifetime = false,
            ClockSkew = TimeSpan.Zero
        };

        try
        {
            var principal = new JwtSecurityTokenHandler().ValidateToken(accessToken, parameters, out var validated);
            if (validated is not JwtSecurityToken jwt ||
                !jwt.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.InvariantCultureIgnoreCase))
                return null;   // защита от подмены алгоритма (alg: none и т.п.)

            var id = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return Guid.TryParse(id, out var guid) ? guid : null;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
