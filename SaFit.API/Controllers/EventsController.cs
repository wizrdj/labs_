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

/// <summary>Мероприятия: CRUD, пагинация, фильтр по диапазону дат. Пользователь видит свои, Admin/Moderator — все.</summary>
/// <response code="401">Нет токена</response>
/// <response code="403">Чужое мероприятие</response>
[ApiController]
[Authorize]
[Route("api/[controller]")] // => /api/events
[Produces("application/json")]
[Tags("Мероприятия")]
public class EventsController : ControllerBase
{
    private readonly IEventService _service;
    private readonly INotificationService _notifications;
    private Guid CurrentUserId => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;

    public EventsController(IEventService service, INotificationService notifications)
    {
        _service = service;
        _notifications = notifications;
    }

    /// <summary>Список мероприятий с пагинацией, фильтром по типу и диапазону дат, поиском и сортировкой.</summary>
    /// <remarks>Пример: <c>/api/events?dateFrom=2026-10-01&amp;dateTo=2026-12-31&amp;type=0&amp;sortBy=date</c></remarks>
    [HttpGet]
    [SwaggerOperation(Summary = "Список мероприятий (страница)")]
    [ProducesResponseType(typeof(PagedResult<EventListDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<EventListDto>>> GetAll([FromQuery] EventQueryParameters query)
    {
        var page = await _service.GetPagedAsync(query);
        return Ok(page);
    }

    /// <summary>Предстоящие мероприятия (ещё не прошедшие) — бизнес-эндпоинт через IsExpired().</summary>
    [HttpGet("upcoming")]
    [SwaggerOperation(Summary = "Предстоящие мероприятия")]
    [ProducesResponseType(typeof(IEnumerable<EventListDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<EventListDto>>> GetUpcoming()
    {
        var items = await _service.GetUpcomingAsync();
        return Ok(items);
    }

    /// <summary>Мероприятие по идентификатору.</summary>
    [HttpGet("{id:guid}")]
    [SwaggerOperation(Summary = "Мероприятие по Id")]
    [ProducesResponseType(typeof(EventResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventResponseDto>> GetById(Guid id)
    {
        var item = await _service.GetByIdAsync(id);
        if (item == null) return NotFound();
        return Ok(item);
    }

    /// <summary>Создать мероприятие.</summary>
    [HttpPost]
    [Authorize(Policy = Policies.RequireMinimumAge)]   // custom requirement: мероприятия только 18+
    [SwaggerOperation(Summary = "Создать мероприятие")]
    [ProducesResponseType(typeof(EventResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<EventResponseDto>> Create(CreateEventDto dto)
    {
        var created = await _service.CreateAsync(dto);
        await _notifications.CreateAsync(CurrentUserId, NotificationType.Info, "Мероприятие создано", $"Добавлено мероприятие «{created.Title}».", $"/events/{created.Id}", category: NotificationCategory.System);
        await _notifications.PublishEventChanged(CurrentUserId, new { action = "created", id = created.Id });
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Полностью обновить мероприятие.</summary>
    [HttpPut("{id:guid}")]
    [SwaggerOperation(Summary = "Обновить мероприятие")]
    [ProducesResponseType(typeof(EventResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventResponseDto>> Update(Guid id, UpdateEventDto dto)
    {
        var updated = await _service.UpdateAsync(id, dto);
        await _notifications.PublishEventChanged(CurrentUserId, new { action = "updated", id });
        return Ok(updated);
    }

    /// <summary>Удалить мероприятие.</summary>
    [HttpDelete("{id:guid}")]
    [SwaggerOperation(Summary = "Удалить мероприятие")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _service.DeleteAsync(id);
        await _notifications.PublishEventChanged(CurrentUserId, new { action = "deleted", id });
        return NoContent();
    }
}