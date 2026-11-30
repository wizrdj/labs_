using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using SaFit.API.Authorization;
using SaFit.Application.Common;
using SaFit.Application.DTOs;
using SaFit.Application.Interfaces;
using SaFit.Domain;

namespace SaFit.API.Controllers;

/// <summary>Админ-панель: журнал безопасности, блокировка пользователей. Только роль Admin.</summary>
/// <response code="401">Нет токена</response>
/// <response code="403">Токен есть, но роль не Admin или нет нужного permission</response>
[ApiController]
[Route("api/[controller]")] // => /api/admin
[Produces("application/json")]
[Tags("Админ")]
[Authorize(Roles = RoleNames.Admin)]   // role-based на уровне контроллера — для всех actions
public class AdminController : ControllerBase
{
    private readonly IAuditService _audit;
    private readonly IUserService _users;

    public AdminController(IAuditService audit, IUserService users)
    {
        _audit = audit;
        _users = users;
    }

    /// <summary>Все события безопасности: пагинация, фильтр по типу/успеху/датам.</summary>
    [HttpGet("audit")]
    [Authorize(Policy = Policies.CanViewAuditLog)]   // + permission-based: право из базы
    [SwaggerOperation(Summary = "Журнал безопасности")]
    [ProducesResponseType(typeof(PagedResult<AuditLogDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<AuditLogDto>>> Audit([FromQuery] AuditQueryParameters query)
        => Ok(await _audit.QueryAsync(query));

    /// <summary>События конкретного пользователя.</summary>
    [HttpGet("audit/user/{userId:guid}")]
    [Authorize(Policy = Policies.CanViewAuditLog)]
    [SwaggerOperation(Summary = "Журнал по пользователю")]
    [ProducesResponseType(typeof(PagedResult<AuditLogDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<AuditLogDto>>> AuditByUser(Guid userId, [FromQuery] AuditQueryParameters query)
        => Ok(await _audit.QueryByUserAsync(userId, query));

    /// <summary>Подозрительная активность: серии неудачных входов по IP и email, повторное использование refresh.</summary>
    [HttpGet("audit/suspicious")]
    [Authorize(Policy = Policies.CanViewAuditLog)]
    [SwaggerOperation(Summary = "Подозрительная активность")]
    [ProducesResponseType(typeof(List<SuspiciousActivityDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<SuspiciousActivityDto>>> Suspicious([FromQuery] int threshold = 3, [FromQuery] int windowMinutes = 60)
        => Ok(await _audit.GetSuspiciousAsync(threshold, windowMinutes));

    /// <summary>Заблокировать пользователя: IsActive = false, все его сессии отзываются.</summary>
    [HttpPost("users/{id:guid}/block")]
    [Authorize(Policy = Policies.CanManageUsers)]
    [SwaggerOperation(Summary = "Заблокировать пользователя")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Block(Guid id)
    {
        await _users.SetBlockedAsync(id, true);
        return NoContent();
    }

    /// <summary>Разблокировать пользователя.</summary>
    [HttpPost("users/{id:guid}/unblock")]
    [Authorize(Policy = Policies.CanManageUsers)]
    [SwaggerOperation(Summary = "Разблокировать пользователя")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Unblock(Guid id)
    {
        await _users.SetBlockedAsync(id, false);
        return NoContent();
    }
}
