using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using SaFit.Application.Common;
using SaFit.Application.DTOs;
using SaFit.Application.Interfaces;

namespace SaFit.API.Controllers;

/// <summary>Пользователи SaFit: CRUD, пагинация, поиск по username/имени.</summary>
[ApiController]
[Route("api/[controller]")] // => /api/users
[Produces("application/json")]
[Tags("Пользователи")]
public class UsersController : ControllerBase
{
    private readonly IUserService _service;

    public UsersController(IUserService service)
    {
        _service = service;
    }

    /// <summary>Список пользователей (страница).</summary>
    [HttpGet]
    [SwaggerOperation(Summary = "Список пользователей")]
    [ProducesResponseType(typeof(PagedResult<UserListDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<UserListDto>>> GetAll([FromQuery] UserQueryParameters query)
    {
        return Ok(await _service.GetPagedAsync(query));
    }

    /// <summary>Пользователь по Id.</summary>
    [HttpGet("{id:guid}")]
    [SwaggerOperation(Summary = "Пользователь по Id")]
    [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponseDto>> GetById(Guid id)
    {
        var item = await _service.GetByIdAsync(id);
        if (item == null) return NotFound();
        return Ok(item);
    }

    /// <summary>Статистика: число пользователей по категориям (GROUP BY в SQL).</summary>
    [HttpGet("stats/by-category")]
    [SwaggerOperation(Summary = "Пользователи по категориям")]
    [ProducesResponseType(typeof(List<CategoryCountDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<CategoryCountDto>>> StatsByCategory()
        => Ok(await _service.GetStatsByCategoryAsync());

    /// <summary>Профиль со счётчиками связанных данных (Select-проекция, без N+1).</summary>
    [HttpGet("{id:guid}/profile")]
    [SwaggerOperation(Summary = "Профиль пользователя (счётчики)")]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserProfileDto>> Profile(Guid id)
    {
        var p = await _service.GetProfileAsync(id);
        return p == null ? NotFound() : Ok(p);
    }

    /// <summary>Роли пользователя (Include/ThenInclude: Users → UserRoles → Role).</summary>
    [HttpGet("{id:guid}/roles")]
    [SwaggerOperation(Summary = "Роли пользователя")]
    [ProducesResponseType(typeof(UserRolesDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserRolesDto>> GetRoles(Guid id)
    {
        var r = await _service.GetWithRolesAsync(id);
        return r == null ? NotFound() : Ok(r);
    }

    /// <summary>Заменить роли пользователя (явная транзакция: удаление + вставка, откат при ошибке).</summary>
    [HttpPut("{id:guid}/roles")]
    [SwaggerOperation(Summary = "Заменить роли пользователя")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetRoles(Guid id, [FromBody] List<Guid> roleIds)
    {
        await _service.SetRolesAsync(id, roleIds);
        return NoContent();
    }

    /// <summary>Создать пользователя (username уникален).</summary>
    [HttpPost]
    [SwaggerOperation(Summary = "Создать пользователя")]
    [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<UserResponseDto>> Create(CreateUserDto dto)
    {
        var created = await _service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Обновить профиль.</summary>
    [HttpPut("{id:guid}")]
    [SwaggerOperation(Summary = "Обновить пользователя")]
    [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponseDto>> Update(Guid id, UpdateUserDto dto)
    {
        return Ok(await _service.UpdateAsync(id, dto));
    }

    /// <summary>Удалить пользователя.</summary>
    [HttpDelete("{id:guid}")]
    [SwaggerOperation(Summary = "Удалить пользователя")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _service.DeleteAsync(id);
        return NoContent();
    }
}