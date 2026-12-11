using System.Security.Cryptography;
using AutoMapper;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SaFit.Application.Common;
using SaFit.Application.DTOs;
using SaFit.Application.Interfaces;
using SaFit.Domain;

namespace SaFit.Application.Services;

// Вся логика аутентификации: регистрация, вход, refresh с ротацией, выход, пароли, email.
// Контроллер только переводит HTTP ↔ DTO; здесь — правила.
public class AuthService : IAuthService
{
    private readonly IAppDbContext _db;
    private readonly IMapper _mapper;
    private readonly IPasswordHasher _hasher;
    private readonly ITokenService _tokens;
    private readonly IEmailSender _email;
    private readonly IAuditService _audit;
    private readonly IRequestContext _request;
    private readonly IValidator<RegisterDto> _registerValidator;
    private readonly IValidator<LoginDto> _loginValidator;
    private readonly IValidator<ResetPasswordDto> _resetValidator;
    private readonly IValidator<ChangePasswordDto> _changeValidator;
    private readonly IValidator<ForgotPasswordDto> _forgotValidator;

    private static readonly TimeSpan ResetTokenLifetime = TimeSpan.FromHours(1);

    public AuthService(
        IAppDbContext db,
        IMapper mapper,
        IPasswordHasher hasher,
        ITokenService tokens,
        IEmailSender email,
        IAuditService audit,
        IRequestContext request,
        IValidator<RegisterDto> registerValidator,
        IValidator<LoginDto> loginValidator,
        IValidator<ResetPasswordDto> resetValidator,
        IValidator<ChangePasswordDto> changeValidator,
        IValidator<ForgotPasswordDto> forgotValidator)
    {
        _db = db;
        _mapper = mapper;
        _hasher = hasher;
        _tokens = tokens;
        _email = email;
        _audit = audit;
        _request = request;
        _registerValidator = registerValidator;
        _loginValidator = loginValidator;
        _resetValidator = resetValidator;
        _changeValidator = changeValidator;
        _forgotValidator = forgotValidator;
    }

    // ---------- Регистрация ----------

    public async Task<UserResponseDto> RegisterAsync(RegisterDto dto)
    {
        await _registerValidator.ValidateAndThrowAsync(dto);   // уникальность email/username — внутри, async

        // Пароль → соль + хеш. Сам пароль дальше этой строки не живёт.
        var salt = _hasher.GenerateSalt();
        var hash = _hasher.Hash(dto.Password, salt);

        var user = new User(dto.Email.ToLower(), dto.Username, hash, salt,
            dto.FirstName, dto.LastName, dto.DateOfBirth, dto.PhoneNumber, UserCategory.All);

        // Токен подтверждения email: криптослучайный, хранится в пользователе.
        var confirmToken = GenerateSecureToken();
        user.SetEmailConfirmationToken(confirmToken);

        var userRole = await _db.Roles.AsNoTracking().FirstAsync(r => r.Name == RoleNames.User);

        _db.Users.Add(user);
        _db.UserRoles.Add(new UserRole(user.Id, userRole.Id));   // роль User по умолчанию
        await _db.SaveChangesAsync();

        await _email.SendAsync(user.Email, "Добро пожаловать в SaFit",
            $"Подтвердите email: /api/auth/confirm-email?userId={user.Id}&token={confirmToken}");
        await _audit.LogAsync(SecurityEventType.Register, true, user.Id, user.Email);

        return (await LoadUserDtoAsync(user.Id))!;
    }

    // ---------- Вход ----------

    public async Task<LoginResponseDto> LoginAsync(LoginDto dto)
    {
        await _loginValidator.ValidateAndThrowAsync(dto);

        var login = dto.EmailOrUsername.Trim();
        var loginLower = login.ToLower();

        // Поиск по email ИЛИ username, сразу с ролями и claims — они нужны для токена.
        var user = await _db.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .Include(u => u.Claims)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == loginLower || u.Username == login);

        // Одинаковый ответ на «нет пользователя» и «неверный пароль» — не раскрываем, что существует.
        if (user == null || !_hasher.Verify(dto.Password, user.PasswordHash))
        {
            await _audit.LogAsync(SecurityEventType.FailedLogin, false, user?.Id, login, new { reason = "invalid_credentials" });
            throw new AuthenticationException("Неверный логин или пароль.");
        }

        if (!user.CanLogin())
        {
            await _audit.LogAsync(SecurityEventType.FailedLogin, false, user.Id, user.Email, new { reason = "inactive_or_deleted" });
            throw new AuthenticationException("Учётная запись заблокирована.");
        }

        var response = IssueTokens(user, session: null);
        user.RecordLogin();
        await _db.SaveChangesAsync();

        await _audit.LogAsync(SecurityEventType.Login, true, user.Id, user.Email);
        return response;
    }

    // ---------- Refresh с ротацией ----------

    public async Task<LoginResponseDto> RefreshAsync(RefreshTokenDto dto)
    {
        // 1. UserId из истёкшего access-токена: подпись проверяется, срок — нет.
        var userId = _tokens.GetUserIdFromExpiredToken(dto.AccessToken)
                     ?? throw new AuthenticationException("Некорректный access-токен.");

        var user = await _db.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .Include(u => u.Claims)
            .FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new AuthenticationException("Пользователь не найден.");

        if (!user.CanLogin()) throw new AuthenticationException("Учётная запись заблокирована.");

        // 2. Сессия по ХЕШУ refresh-токена — сырой токен в базе не лежит.
        var hash = _tokens.HashToken(dto.RefreshToken);
        var session = await _db.UserSessions.FirstOrDefaultAsync(s => s.UserId == userId && s.RefreshTokenHash == hash);

        if (session == null || !session.IsActive)
        {
            // Повторное использование отозванного refresh — признак кражи токена: гасим все сессии.
            if (session != null && session.IsRevoked)
            {
                var all = await _db.UserSessions.Where(s => s.UserId == userId && !s.IsRevoked).ToListAsync();
                foreach (var s in all) s.Revoke();
                await _db.SaveChangesAsync();
                await _audit.LogAsync(SecurityEventType.SuspiciousActivity, false, userId, user.Email, new { reason = "revoked_refresh_reused" });
            }
            await _audit.LogAsync(SecurityEventType.TokenRefresh, false, userId, user.Email, new { reason = "invalid_refresh" });
            throw new AuthenticationException("Refresh-токен недействителен или истёк.");
        }

        // 3. Ротация: в той же сессии — новый refresh, старый уже не подойдёт.
        var response = IssueTokens(user, session);
        await _db.SaveChangesAsync();

        await _audit.LogAsync(SecurityEventType.TokenRefresh, true, user.Id, user.Email);
        return response;
    }

    // ---------- Выход ----------

    public async Task LogoutAsync(Guid userId)
    {
        var sessions = await _db.UserSessions.Where(s => s.UserId == userId && !s.IsRevoked).ToListAsync();
        foreach (var s in sessions) s.Revoke();
        await _db.SaveChangesAsync();
        await _audit.LogAsync(SecurityEventType.Logout, true, userId, null, new { revokedSessions = sessions.Count });
    }

    public async Task RevokeAsync(Guid userId, string refreshToken)
    {
        var hash = _tokens.HashToken(refreshToken);
        var session = await _db.UserSessions.FirstOrDefaultAsync(s => s.UserId == userId && s.RefreshTokenHash == hash)
                      ?? throw new KeyNotFoundException("Сессия не найдена.");
        session.Revoke();
        await _db.SaveChangesAsync();
        await _audit.LogAsync(SecurityEventType.Logout, true, userId, null, new { session = session.Id });
    }

    // ---------- Пароли ----------

    public async Task ForgotPasswordAsync(ForgotPasswordDto dto)
    {
        await _forgotValidator.ValidateAndThrowAsync(dto);

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == dto.Email.Trim().ToLower());
        // Ответ одинаковый в любом случае — не раскрываем, есть ли такой email.
        if (user == null)
        {
            await _audit.LogAsync(SecurityEventType.PasswordResetRequested, false, null, dto.Email, new { reason = "unknown_email" });
            return;
        }

        var token = GenerateSecureToken();
        user.SetPasswordResetToken(token, ResetTokenLifetime);
        await _db.SaveChangesAsync();

        await _email.SendAsync(user.Email, "Сброс пароля SaFit",
            $"Ссылка для сброса (действует 1 час): /reset-password?token={token}");
        await _audit.LogAsync(SecurityEventType.PasswordResetRequested, true, user.Id, user.Email);
    }

    public async Task ResetPasswordAsync(ResetPasswordDto dto)
    {
        await _resetValidator.ValidateAndThrowAsync(dto);

        var user = await _db.Users.Include(u => u.Sessions)
            .FirstOrDefaultAsync(u => u.PasswordResetToken == dto.Token);

        if (user == null || !user.IsPasswordResetTokenValid(dto.Token))
        {
            await _audit.LogAsync(SecurityEventType.PasswordReset, false, user?.Id, user?.Email, new { reason = "invalid_or_expired_token" });
            throw new AuthenticationException("Токен сброса недействителен или истёк.");
        }

        var salt = _hasher.GenerateSalt();
        user.SetPassword(_hasher.Hash(dto.NewPassword, salt), salt);   // SetPassword обнуляет reset-токен
        foreach (var s in user.Sessions) s.Revoke();                    // все устройства — заново
        await _db.SaveChangesAsync();

        await _audit.LogAsync(SecurityEventType.PasswordReset, true, user.Id, user.Email);
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordDto dto)
    {
        await _changeValidator.ValidateAndThrowAsync(dto);

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId) ?? throw new KeyNotFoundException();

        if (!_hasher.Verify(dto.CurrentPassword, user.PasswordHash))
        {
            await _audit.LogAsync(SecurityEventType.PasswordChanged, false, userId, user.Email, new { reason = "wrong_current_password" });
            throw new AuthenticationException("Текущий пароль неверен.");
        }

        var salt = _hasher.GenerateSalt();
        user.SetPassword(_hasher.Hash(dto.NewPassword, salt), salt);
        await _db.SaveChangesAsync();

        await _audit.LogAsync(SecurityEventType.PasswordChanged, true, userId, user.Email);
    }

    // ---------- Email ----------

    public async Task<bool> ConfirmEmailAsync(Guid userId, string token)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return false;

        var ok = user.ConfirmEmail(token);
        if (ok) await _db.SaveChangesAsync();

        await _audit.LogAsync(SecurityEventType.EmailConfirmed, ok, userId, user.Email);
        return ok;
    }

    public Task<UserResponseDto?> GetProfileAsync(Guid userId) => LoadUserDtoAsync(userId);

    // ---------- Внутреннее ----------

    // Пара токенов. session == null → новая сессия (login); иначе ротация в существующей (refresh).
    private LoginResponseDto IssueTokens(User user, UserSession? session)
    {
        var roles = user.UserRoles.Where(ur => ur.Role != null).Select(ur => ur.Role!.Name).ToList();
        var access = _tokens.GenerateAccessToken(user, roles, user.Claims);

        var refreshRaw = _tokens.GenerateRefreshToken();
        var refreshHash = _tokens.HashToken(refreshRaw);
        var refreshExpires = DateTime.UtcNow.AddDays(_tokens.RefreshTokenExpirationDays);

        if (session == null)
            _db.UserSessions.Add(new UserSession(user.Id, refreshHash, refreshExpires, _request.UserAgent, _request.IpAddress));
        else
            session.Rotate(refreshHash, refreshExpires);

        var userDto = _mapper.Map<UserResponseDto>(user);
        userDto.Roles = roles;

        return new LoginResponseDto
        {
            AccessToken = access.Token,
            AccessTokenExpiry = access.ExpiresAt,
            RefreshToken = refreshRaw,
            RefreshTokenExpiry = refreshExpires,
            User = userDto
        };
    }

    private async Task<UserResponseDto?> LoadUserDtoAsync(Guid id)
    {
        var user = await _db.Users.AsNoTracking()
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == id);
        return user == null ? null : _mapper.Map<UserResponseDto>(user);
    }

    // 32 случайных байта → URL-безопасная строка. Для confirm-email и reset-password.
    private static string GenerateSecureToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes).Replace("+", "-").Replace("/", "_").TrimEnd('=');
    }
}
