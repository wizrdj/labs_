using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using SaFit.Application.DTOs;
using SaFit.Application.Interfaces;

namespace SaFit.API.Controllers;

/// <summary>Файлы в сущностях SaFit: галерея образа и фото вещи гардероба.</summary>
[ApiController]
[Route("api")]
[Produces("application/json")]
[Tags("Галерея")]
[Authorize]
public class GalleryController : ControllerBase
{
    private readonly IGalleryService _gallery;

    public GalleryController(IGalleryService gallery) => _gallery = gallery;

    /// <summary>Изображения образа по порядку, с URL оригинала и превью.</summary>
    [HttpGet("outfits/{outfitId:guid}/images")]
    [SwaggerOperation(Summary = "Галерея образа")]
    [ProducesResponseType(typeof(List<OutfitImageDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<OutfitImageDto>>> GetImages(Guid outfitId, CancellationToken ct)
        => Ok(await _gallery.GetOutfitImagesAsync(outfitId, ct));

    /// <summary>Прикрепить загруженное изображение к образу (сначала POST /api/files/upload, потом сюда fileId).</summary>
    [HttpPost("outfits/{outfitId:guid}/images")]
    [SwaggerOperation(Summary = "Добавить изображение в галерею")]
    [ProducesResponseType(typeof(OutfitImageDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<OutfitImageDto>> Attach(Guid outfitId, AttachImageDto dto, CancellationToken ct)
    {
        var img = await _gallery.AttachToOutfitAsync(outfitId, dto, ct);
        return CreatedAtAction(nameof(GetImages), new { outfitId }, img);
    }

    /// <summary>Отвязать изображение от образа. deleteFile=true — заодно удалить файл.</summary>
    [HttpDelete("outfits/{outfitId:guid}/images/{fileId:guid}")]
    [SwaggerOperation(Summary = "Убрать изображение из галереи")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Detach(Guid outfitId, Guid fileId, [FromQuery] bool deleteFile = false, CancellationToken ct = default)
    {
        await _gallery.DetachFromOutfitAsync(outfitId, fileId, deleteFile, ct);
        return NoContent();
    }

    /// <summary>Установить фото вещи из загруженного файла (fileId = null — убрать фото).</summary>
    [HttpPut("wardrobeitems/{id:guid}/photo")]
    [SwaggerOperation(Summary = "Фото вещи")]
    [ProducesResponseType(typeof(WardrobeItemResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WardrobeItemResponseDto>> SetPhoto(Guid id, [FromBody] SetPhotoDto dto, CancellationToken ct)
        => Ok(await _gallery.SetWardrobePhotoAsync(id, dto.FileId, ct));
}
