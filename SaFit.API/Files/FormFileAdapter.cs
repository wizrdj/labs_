using SaFit.Application.Common;

namespace SaFit.API.Files;

// IFormFile → FileUploadRequest. IFormFile — тип ASP.NET, в Application его быть не должно.
// Буферизуем в seekable-поток: валидатору нужно прочитать первые байты и вернуться в начало.
// До 1 MB — в памяти, больше — во временном файле на диске (не держим 50 MB в RAM).
public sealed class FormFileAdapter : IAsyncDisposable
{
    private const long InMemoryThreshold = 1024 * 1024;

    private readonly Stream _buffer;
    private readonly string? _tempPath;
    public FileUploadRequest Request { get; }

    private FormFileAdapter(Stream buffer, string? tempPath, FileUploadRequest request)
    {
        _buffer = buffer;
        _tempPath = tempPath;
        Request = request;
    }

    public static async Task<FormFileAdapter> ToRequestAsync(IFormFile file, CancellationToken ct)
    {
        Stream buffer;
        string? temp = null;
        if (file.Length <= InMemoryThreshold)
        {
            buffer = new MemoryStream((int)file.Length);
        }
        else
        {
            temp = Path.GetTempFileName();
            buffer = new FileStream(temp, FileMode.Create, FileAccess.ReadWrite, FileShare.None, 81920,
                FileOptions.Asynchronous | FileOptions.DeleteOnClose);
        }

        await using (var src = file.OpenReadStream())
            await src.CopyToAsync(buffer, ct);
        buffer.Position = 0;

        // Path.GetFileName отрезает любые каталоги из имени — защита от "../../x" ещё до валидатора.
        var name = Path.GetFileName(file.FileName ?? string.Empty);
        var request = new FileUploadRequest(buffer, name, file.ContentType ?? "application/octet-stream", buffer.Length);
        return new FormFileAdapter(buffer, temp, request);
    }

    public async ValueTask DisposeAsync()
    {
        await _buffer.DisposeAsync();
        if (_tempPath != null && File.Exists(_tempPath))
        {
            try { File.Delete(_tempPath); } catch { /* DeleteOnClose уже удалил */ }
        }
    }
}

// Разбор заголовка Range: bytes=0-1023 | bytes=1024- | bytes=-500 (последние 500 байт).
// Несколько диапазонов через запятую не поддерживаем — берём только первый.
public static class RangeParser
{
    public static bool TryParse(string header, long total, out long start, out long end)
    {
        start = 0; end = total - 1;
        if (total <= 0 || !header.StartsWith("bytes=", StringComparison.OrdinalIgnoreCase)) return false;

        var spec = header["bytes=".Length..].Split(',')[0].Trim();
        var dash = spec.IndexOf('-');
        if (dash < 0) return false;

        var left = spec[..dash].Trim();
        var right = spec[(dash + 1)..].Trim();

        if (left.Length == 0)
        {
            // суффикс: последние N байт
            if (!long.TryParse(right, out var suffix) || suffix <= 0) return false;
            start = Math.Max(0, total - suffix);
            end = total - 1;
            return true;
        }

        if (!long.TryParse(left, out start) || start < 0 || start >= total) return false;

        if (right.Length == 0) end = total - 1;
        else if (!long.TryParse(right, out end) || end < start) return false;

        end = Math.Min(end, total - 1);
        return true;
    }
}
