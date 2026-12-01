using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using Swashbuckle.AspNetCore.Annotations;
using SaFit.API.Files;
using SaFit.Application.Common;
using SaFit.Application.DTOs;
using SaFit.Application.Interfaces;

namespace SaFit.API.Controllers;

/// <summary>Файлы: загрузка (одиночная, множественная, по частям), скачивание, streaming с Range, превью, удаление.</summary>
/// <response code="401">Нет токена</response>
/// <response code="403">Чужой приватный файл</response>
[ApiController]
[Route("api/[controller]")] // => /api/files
[Tags("Файлы")]
[Authorize]
public class FilesController : ControllerBase
{
    private const int StreamBufferSize = 4096;

    private readonly IFileService _files;

    public FilesController(IFileService files) => _files = files;

    /// <summary>Загрузить один файл (multipart/form-data). Проверки: размер, whitelist расширений, magic bytes, имя.</summary>
    /// <response code="400">Файл не прошёл валидацию</response>
    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(60L * 1024 * 1024)]
    [SwaggerOperation(Summary = "Загрузить файл")]
    [ProducesResponseType(typeof(FileMetadataDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<FileMetadataDto>> Upload(IFormFile? file, [FromForm] bool isPublic = false, [FromForm] DateTime? expiresAt = null, CancellationToken ct = default)
    {
        if (file == null || file.Length == 0) return BadRequest(new { error = "Файл не выбран." });

        await using var request = await FormFileAdapter.ToRequestAsync(file, ct);
        var dto = await _files.UploadAsync(request.Request, isPublic, expiresAt, ct);
        return CreatedAtAction(nameof(Info), new { id = dto.Id }, dto);
    }

    /// <summary>Загрузить несколько файлов (≤10, ≤100 MB суммарно). Один невалидный — отклоняются все (транзакция).</summary>
    [HttpPost("upload-multiple")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(110L * 1024 * 1024)]
    [SwaggerOperation(Summary = "Загрузить несколько файлов")]
    [ProducesResponseType(typeof(List<FileMetadataDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<FileMetadataDto>>> UploadMultiple(List<IFormFile> files, [FromForm] bool isPublic = false, CancellationToken ct = default)
    {
        if (files.Count == 0) return BadRequest(new { error = "Файлы не выбраны." });

        var adapters = new List<FormFileAdapter>();
        try
        {
            foreach (var f in files) adapters.Add(await FormFileAdapter.ToRequestAsync(f, ct));
            var result = await _files.UploadMultipleAsync(adapters.Select(a => a.Request).ToList(), isPublic, ct);
            return StatusCode(StatusCodes.Status201Created, result);
        }
        finally
        {
            foreach (var a in adapters) await a.DisposeAsync();
        }
    }

    /// <summary>Мои файлы (Admin — все): пагинация, фильтр kind=image|document, поиск по имени, сортировка по дате.</summary>
    [HttpGet]
    [SwaggerOperation(Summary = "Список файлов")]
    [ProducesResponseType(typeof(PagedResult<FileMetadataDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<FileMetadataDto>>> List([FromQuery] FileQueryParameters query, CancellationToken ct)
        => Ok(await _files.GetPagedAsync(query, ct));

    /// <summary>Метаданные файла без скачивания.</summary>
    [HttpGet("{id:guid}/info")]
    [SwaggerOperation(Summary = "Информация о файле")]
    [ProducesResponseType(typeof(FileMetadataDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FileMetadataDto>> Info(Guid id, CancellationToken ct)
    {
        var dto = await _files.GetInfoAsync(id, ct);
        return dto == null ? NotFound() : Ok(dto);
    }

    /// <summary>Скачать файл целиком. Content-Disposition: attachment с оригинальным именем. Увеличивает DownloadCount.</summary>
    /// <response code="404">Файл не найден или истёк</response>
    [HttpGet("{id:guid}")]
    [SwaggerOperation(Summary = "Скачать файл")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Download(Guid id, [FromQuery] bool inline = false, CancellationToken ct = default)
    {
        var download = await _files.OpenAsync(id, countDownload: true, ct);
        var cd = new ContentDispositionHeaderValue(inline ? "inline" : "attachment");
        cd.SetHttpFileName(download.Metadata.OriginalFileName);   // корректно кодирует кириллицу (RFC 5987)
        Response.Headers[HeaderNames.ContentDisposition] = cd.ToString();
        // File(stream) закроет поток сам. enableRangeProcessing — встроенная поддержка Range; ручная версия — в /stream.
        return File(download.Content, download.Metadata.ContentType, enableRangeProcessing: true);
    }

    /// <summary>
    /// Потоковая отдача с ручной поддержкой Range (206 Partial Content): файл не загружается в память,
    /// копируется в Response.Body кусками по 4 KB. Нужно для видео/аудио (seek) и докачки.
    /// </summary>
    /// <response code="206">Частичное содержимое по заголовку Range</response>
    /// <response code="416">Запрошенный диапазон вне файла</response>
    [HttpGet("{id:guid}/stream")]
    [SwaggerOperation(Summary = "Streaming с Range")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status206PartialContent)]
    [ProducesResponseType(StatusCodes.Status416RangeNotSatisfiable)]
    public async Task StreamFile(Guid id, CancellationToken ct)
    {
        var download = await _files.OpenAsync(id, countDownload: false, ct);
        await using var stream = download.Content;
        var total = stream.Length;

        Response.Headers[HeaderNames.AcceptRanges] = "bytes";
        Response.ContentType = download.Metadata.ContentType;

        long start = 0, end = total - 1;
        var rangeHeader = Request.Headers[HeaderNames.Range].ToString();

        if (!string.IsNullOrEmpty(rangeHeader))
        {
            // Range: bytes=start-end | bytes=start- | bytes=-suffix
            if (!RangeParser.TryParse(rangeHeader, total, out start, out end))
            {
                Response.StatusCode = StatusCodes.Status416RangeNotSatisfiable;
                Response.Headers[HeaderNames.ContentRange] = $"bytes */{total}";
                return;
            }
            Response.StatusCode = StatusCodes.Status206PartialContent;
            Response.Headers[HeaderNames.ContentRange] = $"bytes {start}-{end}/{total}";
        }
        else
        {
            Response.StatusCode = StatusCodes.Status200OK;
        }

        var length = end - start + 1;
        Response.ContentLength = length;

        // Читаем ровно запрошенный диапазон кусками фиксированного размера — память O(4 KB), не O(файл).
        stream.Seek(start, SeekOrigin.Begin);
        var buffer = new byte[StreamBufferSize];
        var remaining = length;
        while (remaining > 0)
        {
            var toRead = (int)Math.Min(buffer.Length, remaining);
            var read = await stream.ReadAsync(buffer.AsMemory(0, toRead), ct);
            if (read == 0) break;
            await Response.Body.WriteAsync(buffer.AsMemory(0, read), ct);
            remaining -= read;
        }
        await Response.Body.FlushAsync(ct);
    }

    /// <summary>Превью изображения: size=small (200×200) | medium (800×600). Генерируется при загрузке или на лету. Кешируется клиентом год.</summary>
    [HttpGet("{id:guid}/thumbnail")]
    [SwaggerOperation(Summary = "Превью изображения")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status304NotModified)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Thumbnail(Guid id, [FromQuery] string size = "small", CancellationToken ct = default)
    {
        var download = await _files.OpenThumbnailAsync(id, size, ct);

        // ETag: хеш файла + размер превью. Совпал с If-None-Match — 304, тело не шлём.
        var etag = new EntityTagHeaderValue($"\"{download.Metadata.Hash[..16]}-{size}\"");
        if (Request.Headers.IfNoneMatch.Any(v => v == etag.ToString()))
        {
            await download.Content.DisposeAsync();
            return StatusCode(StatusCodes.Status304NotModified);
        }

        Response.Headers[HeaderNames.CacheControl] = "public, max-age=31536000";
        Response.Headers[HeaderNames.ETag] = etag.ToString();
        return File(download.Content, "image/jpeg");
    }

    /// <summary>Удалить файл: владелец или Admin. Удаляет с диска вместе с превью; запись — soft delete.</summary>
    [HttpDelete("{id:guid}")]
    [SwaggerOperation(Summary = "Удалить файл")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _files.DeleteAsync(id, ct);
        return NoContent();
    }

    /// <summary>Загрузка по частям для больших файлов: chunk + uploadId + chunkIndex + totalChunks + fileName. Последняя часть собирает файл.</summary>
    [HttpPost("upload/chunked")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(20L * 1024 * 1024)]
    [SwaggerOperation(Summary = "Chunk upload")]
    [ProducesResponseType(typeof(ChunkUploadResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ChunkUploadResultDto>> UploadChunk(IFormFile? chunk, [FromForm] string uploadId, [FromForm] int chunkIndex,
        [FromForm] int totalChunks, [FromForm] string fileName, CancellationToken ct)
    {
        if (chunk == null || chunk.Length == 0) return BadRequest(new { error = "Пустая часть файла." });

        await using var request = await FormFileAdapter.ToRequestAsync(chunk, ct);
        return Ok(await _files.UploadChunkAsync(request.Request, uploadId, chunkIndex, totalChunks, fileName, ct));
    }

    /// <summary>Прогресс chunk-загрузки: сколько частей уже получено.</summary>
    [HttpGet("upload/{uploadId}/progress")]
    [SwaggerOperation(Summary = "Прогресс chunk upload")]
    [ProducesResponseType(typeof(ChunkUploadResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ChunkUploadResultDto>> Progress(string uploadId, CancellationToken ct)
        => Ok(await _files.GetChunkProgressAsync(uploadId, ct));
}
