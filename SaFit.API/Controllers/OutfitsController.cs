using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using SaFit.API.Authorization;
using SaFit.API.Realtime;
using SaFit.Domain;
using SaFit.Application.Common;
using SaFit.Application.DTOs;
using SaFit.Application.Interfaces;

namespace SaFit.API.Controllers;

/// <summary>Образы (подборки вещей). Лента — для всех авторизованных; править и удалять — автор, Admin или Moderator.</summary>
/// <response code="401">Нет токена</response>
/// <response code="403">Чужой образ</response>
[ApiController]
[Route("api/[controller]")] // => /api/outfits
[Produces("application/json")]
[Tags("Образы")]
[Authorize]
public class OutfitsController : ControllerBase
{
    private readonly IOutfitService _service;
    private readonly IAuthorizationService _authorization;
    private readonly INotificationService _notifications;
    private Guid CurrentUserId => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;

    public OutfitsController(IOutfitService service, IAuthorizationService authorization, INotificationService notifications)
    {
        _service = service;
        _authorization = authorization;
        _notifications = notifications;
    }

    /// <summary>Лента образов (страница): фильтр по автору, поиск по подписи, сортировка.</summary>
    [HttpGet]
    [SwaggerOperation(Summary = "Список образов")]
    [ProducesResponseType(typeof(PagedResult<OutfitListDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<OutfitListDto>>> GetAll([FromQuery] OutfitQueryParameters query)
        => Ok(await _service.GetPagedAsync(query));

    /// <summary>Образ по Id — вместе со связанными вещами (поле items).</summary>
    [HttpGet("{id:guid}")]
    [SwaggerOperation(Summary = "Образ по Id (со связанными вещами)")]
    [ProducesResponseType(typeof(OutfitResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OutfitResponseDto>> GetById(Guid id)
    {
        var item = await _service.GetByIdAsync(id);
        return item == null ? NotFound() : Ok(item);
    }

    /// <summary>Создать образ из своих вещей. Автор — текущий пользователь. Нужно право CanPublishOutfit.</summary>
    [HttpPost]
    [Authorize(Policy = Policies.RequireEmailConfirmed)]
    [SwaggerOperation(Summary = "Создать образ")]
    [ProducesResponseType(typeof(OutfitResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<OutfitResponseDto>> Create(CreateOutfitDto dto)
    {
        var created = await _service.CreateAsync(dto);
        await _notifications.CreateAsync(CurrentUserId, NotificationType.Success, "Образ создан", "Новый образ сохранён в вашем профиле.", $"/outfits/{created.Id}", category: NotificationCategory.Social);
        await _notifications.PublishOutfitChanged(CurrentUserId, new { action = "created", id = created.Id });
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Обновить образ. Resource-based authorization: policy ResourceOwner проверяется по загруженному ресурсу.</summary>
    [HttpPut("{id:guid}")]
    [SwaggerOperation(Summary = "Обновить образ")]
    [ProducesResponseType(typeof(OutfitResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OutfitResponseDto>> Update(Guid id, UpdateOutfitDto dto)
    {
        var existing = await _service.GetByIdAsync(id);
        if (existing == null) return NotFound();

        // Явная проверка владения: handler ResourceOwnerRequirement получает ресурс и текущего пользователя.
        var result = await _authorization.AuthorizeAsync(User, existing, Policies.ResourceOwner);
        if (!result.Succeeded) return Forbid();

        var updated = await _service.UpdateAsync(id, dto);
        await _notifications.PublishOutfitChanged(CurrentUserId, new { action = "updated", id });
        return Ok(updated);
    }

    /// <summary>Удалить образ: автор, Admin или Moderator (resource-based).</summary>
    [HttpDelete("{id:guid}")]
    [SwaggerOperation(Summary = "Удалить образ")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var existing = await _service.GetByIdAsync(id);
        if (existing == null) return NotFound();

        var result = await _authorization.AuthorizeAsync(User, existing, Policies.ResourceOwner);
        if (!result.Succeeded) return Forbid();

        await _service.DeleteAsync(id);
        await _notifications.PublishOutfitChanged(CurrentUserId, new { action = "deleted", id });
        return NoContent();
    }
}
