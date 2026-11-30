using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using SaFit.Application.DTOs;
using SaFit.Application.Interfaces;

namespace SaFit.API.Controllers;

/// <summary>Аутентификация: регистрация, вход по JWT, обновление и отзыв токенов, пароли, email.</summary>
[ApiController]
[Route("api/[controller]")] // => /api/auth
[Produces("application/json")]
[Tags("Аутентификация")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;
    private readonly ICurrentUser _currentUser;

    public AuthController(IAuthService auth, ICurrentUser currentUser)
    {
        _auth = auth;
        _currentUser = currentUser;
    }

    /// <summary>Регистрация нового пользователя. Роль User по умолчанию, письмо с подтверждением — в лог.</summary>
    /// <response code="201">Пользователь создан</response>
    /// <response code="400">Ошибки валидации: слабый пароль, занятый email/username, возраст меньше 18</response>
    [HttpPost("register")]
    [AllowAnonymous]
    [SwaggerOperation(Summary = "Регистрация")]
    [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<UserResponseDto>> Register(RegisterDto dto)
    {
        var user = await _auth.RegisterAsync(dto);
        return CreatedAtAction(nameof(Profile), null, user);
    }

    /// <summary>Вход по email или username. Возвращает access-токен (15 мин) и refresh-токен (14 дней).</summary>
    /// <response code="200">Пара токенов и данные пользователя</response>
    /// <response code="401">Неверный логин/пароль или учётная запись заблокирована</response>
    [HttpPost("login")]
    [AllowAnonymous]
    [SwaggerOperation(Summary = "Вход")]
    [ProducesResponseType(typeof(LoginResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponseDto>> Login(LoginDto dto)
        => Ok(await _auth.LoginAsync(dto));

    /// <summary>Обновить пару токенов по истёкшему access + действующему refresh. Старый refresh отзывается (ротация).</summary>
    /// <response code="401">Refresh недействителен, истёк или уже использован</response>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [SwaggerOperation(Summary = "Обновить токены")]
    [ProducesResponseType(typeof(LoginResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponseDto>> Refresh(RefreshTokenDto dto)
        => Ok(await _auth.RefreshAsync(dto));

    /// <summary>Выход со всех устройств: все refresh-сессии пользователя отзываются.</summary>
    [HttpPost("logout")]
    [Authorize]
    [SwaggerOperation(Summary = "Выход (все сессии)")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout()
    {
        await _auth.LogoutAsync(_currentUser.Id);
        return Ok(new { message = "Все сессии отозваны." });
    }

    /// <summary>Отозвать один refresh-токен (выход с одного устройства).</summary>
    [HttpPost("revoke")]
    [Authorize]
    [SwaggerOperation(Summary = "Отозвать refresh-токен")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Revoke(RevokeTokenDto dto)
    {
        await _auth.RevokeAsync(_currentUser.Id, dto.RefreshToken);
        return Ok(new { message = "Сессия отозвана." });
    }

    /// <summary>Запрос сброса пароля. Ответ всегда 200 — существование email не раскрывается.</summary>
    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [SwaggerOperation(Summary = "Забыли пароль")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordDto dto)
    {
        await _auth.ForgotPasswordAsync(dto);
        return Ok(new { message = "Если такой email зарегистрирован, письмо отправлено." });
    }

    /// <summary>Сброс пароля по токену из письма. Все сессии пользователя отзываются.</summary>
    /// <response code="401">Токен недействителен или истёк (1 час)</response>
    [HttpPost("reset-password")]
    [AllowAnonymous]
    [SwaggerOperation(Summary = "Сбросить пароль")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ResetPassword(ResetPasswordDto dto)
    {
        await _auth.ResetPasswordAsync(dto);
        return Ok(new { message = "Пароль изменён. Войдите заново." });
    }

    /// <summary>Смена пароля авторизованным пользователем (нужен текущий пароль).</summary>
    /// <response code="401">Текущий пароль неверен или нет токена</response>
    [HttpPost("change-password")]
    [Authorize]
    [SwaggerOperation(Summary = "Сменить пароль")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword(ChangePasswordDto dto)
    {
        await _auth.ChangePasswordAsync(_currentUser.Id, dto);
        return Ok(new { message = "Пароль изменён." });
    }

    /// <summary>Подтверждение email по ссылке из письма.</summary>
    [HttpPost("confirm-email")]
    [AllowAnonymous]
    [SwaggerOperation(Summary = "Подтвердить email")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConfirmEmail([FromQuery] Guid userId, [FromQuery] string token)
    {
        var ok = await _auth.ConfirmEmailAsync(userId, token);
        return ok ? Ok(new { message = "Email подтверждён." }) : BadRequest(new { error = "Неверный токен подтверждения." });
    }

    /// <summary>Профиль текущего пользователя — UserId берётся из claims токена.</summary>
    /// <response code="401">Нет или истёк access-токен</response>
    [HttpGet("profile")]
    [Authorize]
    [SwaggerOperation(Summary = "Мой профиль")]
    [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserResponseDto>> Profile()
    {
        var me = await _auth.GetProfileAsync(_currentUser.Id);
        return me == null ? NotFound() : Ok(me);
    }
}
