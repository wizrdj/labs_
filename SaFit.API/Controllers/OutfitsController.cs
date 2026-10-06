using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using SaFit.Application.Common;
using SaFit.Application.DTOs;
using SaFit.Application.Interfaces;

namespace SaFit.API.Controllers;

/// <summary>Образы (подборки вещей). GET по id возвращает образ вместе со связанными вещами.</summary>
[ApiController]
[Route("api/[controller]")] // => /api/outfits
[Produces("application/json")]
[Tags("Образы")]
public class OutfitsController : ControllerBase
{
    private readonly IOutfitService _service;

    public OutfitsController(IOutfitService service)
    {
        _service = service;
    }

    /// <summary>Список образов (страница): фильтр по автору, поиск по подписи, сортировка.</summary>
    [HttpGet]
    [SwaggerOperation(Summary = "Список образов")]
    [ProducesResponseType(typeof(PagedResult<OutfitListDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<OutfitListDto>>> GetAll([FromQuery] OutfitQueryParameters query)
    {
        return Ok(await _service.GetPagedAsync(query));
    }

    /// <summary>Образ по Id — вместе со связанными вещами (поле items).</summary>
    [HttpGet("{id:guid}")]
    [SwaggerOperation(Summary = "Образ по Id (со связанными вещами)")]
    [ProducesResponseType(typeof(OutfitResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OutfitResponseDto>> GetById(Guid id)
    {
        var item = await _service.GetByIdAsync(id);
        if (item == null) return NotFound();
        return Ok(item);
    }

    /// <summary>Создать образ.</summary>
    [HttpPost]
    [SwaggerOperation(Summary = "Создать образ")]
    [ProducesResponseType(typeof(OutfitResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<OutfitResponseDto>> Create(CreateOutfitDto dto)
    {
        var created = await _service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Обновить образ.</summary>
    [HttpPut("{id:guid}")]
    [SwaggerOperation(Summary = "Обновить образ")]
    [ProducesResponseType(typeof(OutfitResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OutfitResponseDto>> Update(Guid id, UpdateOutfitDto dto)
    {
        return Ok(await _service.UpdateAsync(id, dto));
    }

    /// <summary>Удалить образ.</summary>
    [HttpDelete("{id:guid}")]
    [SwaggerOperation(Summary = "Удалить образ")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _service.DeleteAsync(id);
        return NoContent();
    }
}