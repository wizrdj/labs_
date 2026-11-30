namespace SaFit.Application.Common;

// Секция "Jwt" в appsettings.json. Options Pattern — как StorageOptions в лабе 2.
public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Secret { get; set; } = string.Empty;   // минимум 32 символа — ключ подписи HMAC-SHA256
    public string Issuer { get; set; } = "SaFit";
    public string Audience { get; set; } = "SaFit.Client";
    public int AccessTokenExpirationMinutes { get; set; } = 15;
    public int RefreshTokenExpirationDays { get; set; } = 14;
}
