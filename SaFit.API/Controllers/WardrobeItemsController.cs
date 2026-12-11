using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaFit.API.Authorization;
using SaFit.API.Realtime;
using SaFit.Domain;
using Swashbuckle.AspNetCore.Annotations;
using SaFit.Application.Common;
using SaFit.Application.DTOs;
using SaFit.Application.Interfaces;

namespace SaFit.API.Controllers;

/// <summary>Вещи цифрового гардероба: CRUD, пагинация, поиск, bulk. Пользователь видит только свои вещи, Admin/Moderator — все.</summary>
/// <response code="401">Нет токена</response>
/// <response code="403">Чужая вещь</response>
[ApiController]
[Authorize]
[Route("api/[controller]")] // => /api/wardrobeitems
[Produces("application/json")]
[Tags("Гардероб")]
public class WardrobeItemsController : ControllerBase
{
    private readonly IWardrobeItemService _service;
    private readonly INotificationService _notifications;
    private Guid CurrentUserId => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;

    public WardrobeItemsController(IWardrobeItemService service, INotificationService notifications)
    {
        _service = service;
        _notifications = notifications;
    }

    /// <summary>Список вещей с пагинацией, фильтрами, поиском и сортировкой.</summary>
    /// <remarks>Пример: <c>/api/wardrobeitems?page=1&amp;pageSize=10&amp;sortBy=color&amp;sortOrder=desc&amp;search=red&amp;category=0</c></remarks>
    [HttpGet]
    [SwaggerOperation(Summary = "Список вещей (страница)")]
    [ProducesResponseType(typeof(PagedResult<WardrobeItemListDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<WardrobeItemListDto>>> GetAll([FromQuery] WardrobeItemQueryParameters query)
    {
        var page = await _service.GetPagedAsync(query);
        return Ok(page);
    }

    /// <summary>Вещи конкретного пользователя. Чужой гардероб — только Admin/Moderator.</summary>
    [HttpGet("by-user/{userId:guid}")]
    [SwaggerOperation(Summary = "Вещи пользователя")]
    [ProducesResponseType(typeof(IEnumerable<WardrobeItemListDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<WardrobeItemListDto>>> GetByUser(Guid userId)
    {
        var items = await _service.GetByUserAsync(userId);
        return Ok(items);
    }

    /// <summary>Статистика: число вещей по категориям (GROUP BY в SQL).</summary>
    [HttpGet("stats/by-category")]
    [Authorize(Policy = Policies.RequirePremiumSubscription)]   // claim-based: SubscriptionLevel=Premium из UserClaim
    [SwaggerOperation(Summary = "Вещи по категориям (Premium)")]
    [ProducesResponseType(typeof(List<WardrobeCategoryCountDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<WardrobeCategoryCountDto>>> StatsByCategory()
        => Ok(await _service.GetStatsByCategoryAsync());

    /// <summary>Одна вещь по идентификатору.</summary>
    [HttpGet("{id:guid}")]
    [SwaggerOperation(Summary = "Вещь по Id")]
    [ProducesResponseType(typeof(WardrobeItemResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WardrobeItemResponseDto>> GetById(Guid id)
    {
        var item = await _service.GetByIdAsync(id);
        if (item == null) return NotFound();
        return Ok(item);
    }

    /// <summary>Создать вещь. Владелец — текущий пользователь из токена, в теле запроса UserId нет.</summary>
    [HttpPost]
    [SwaggerOperation(Summary = "Создать вещь")]
    [ProducesResponseType(typeof(WardrobeItemResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<WardrobeItemResponseDto>> Create(CreateWardrobeItemDto dto)
    {
        var created = await _service.CreateAsync(dto);
        await _notifications.CreateAsync(CurrentUserId, NotificationType.Success, "Новая вещь", "В гардероб добавлена новая вещь.", $"/wardrobeitems/{created.Id}", category: NotificationCategory.Wardrobe);
        await _notifications.PublishWardrobeChanged(CurrentUserId, new { action = "created", id = created.Id });
        // 201 Created + заголовок Location на GET этой вещи
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Полностью обновить вещь.</summary>
    [HttpPut("{id:guid}")]
    [SwaggerOperation(Summary = "Обновить вещь")]
    [ProducesResponseType(typeof(WardrobeItemResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WardrobeItemResponseDto>> Update(Guid id, UpdateWardrobeItemDto dto)
    {
        var updated = await _service.UpdateAsync(id, dto);
        await _notifications.PublishWardrobeChanged(CurrentUserId, new { action = "updated", id });
        return Ok(updated);
    }

    /// <summary>Удалить вещь.</summary>
    [HttpDelete("{id:guid}")]
    [SwaggerOperation(Summary = "Удалить вещь")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _service.DeleteAsync(id);
        await _notifications.PublishWardrobeChanged(CurrentUserId, new { action = "deleted", id });
        return NoContent(); // 204
    }

    /// <summary>Массовое создание вещей. Возвращает результат по каждому элементу.</summary>
    [HttpPost("bulk")]
    [SwaggerOperation(Summary = "Bulk-создание")]
    [ProducesResponseType(typeof(BulkOperationResult), StatusCodes.Status200OK)]
    public async Task<ActionResult<BulkOperationResult>> BulkCreate([FromBody] IEnumerable<CreateWardrobeItemDto> dtos)
    {
        var result = await _service.BulkCreateAsync(dtos);
        return Ok(result);
    }

    /// <summary>Массовое удаление по списку Id. Возвращает результат по каждому элементу.</summary>
    [HttpDelete("bulk")]
    [SwaggerOperation(Summary = "Bulk-удаление")]
    [ProducesResponseType(typeof(BulkOperationResult), StatusCodes.Status200OK)]
    public async Task<ActionResult<BulkOperationResult>> BulkDelete([FromBody] IEnumerable<Guid> ids)
    {
        var result = await _service.BulkDeleteAsync(ids);
        return Ok(result);
    }
}
