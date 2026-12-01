using Microsoft.Extensions.Options;
using SaFit.Application.Common;
using SaFit.Application.Interfaces;

namespace SaFit.Infrastructure.Files;

// Хранилище на локальном диске. Корень — FileStorage:RootPath. Любой относительный путь
// проверяется на выход за корень (path traversal) ДО обращения к файловой системе.
public class LocalFileStorage : IFileStorage
{
    private readonly string _root;

    public LocalFileStorage(IOptions<FileStorageOptions> options)
    {
        _root = Path.GetFullPath(options.Value.RootPath);
        Directory.CreateDirectory(_root);
    }

    public LocalFileStorage(string rootPath)
    {
        _root = Path.GetFullPath(rootPath);
        Directory.CreateDirectory(_root);
    }

    public async Task SaveAsync(string relativePath, Stream content, CancellationToken ct = default)
    {
        var full = Resolve(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);

        // Пишем во временный файл и переименовываем — как в лабе 2: либо целый файл, либо никакого.
        var tmp = full + ".tmp";
        await using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
        {
            await content.CopyToAsync(fs, ct);
        }
        File.Move(tmp, full, overwrite: true);
    }

    public Task<Stream> OpenReadAsync(string relativePath, CancellationToken ct = default)
    {
        var full = Resolve(relativePath);
        if (!File.Exists(full)) throw new FileNotFoundException("Файл отсутствует в хранилище.", relativePath);
        // 4 KB буфер + useAsync: поток читается кусками, не целиком в память (streaming).
        Stream s = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
        return Task.FromResult(s);
    }

    public Task<bool> ExistsAsync(string relativePath, CancellationToken ct = default)
        => Task.FromResult(File.Exists(Resolve(relativePath)));

    public Task<long> GetSizeAsync(string relativePath, CancellationToken ct = default)
        => Task.FromResult(new FileInfo(Resolve(relativePath)).Length);

    public Task DeleteAsync(string relativePath, CancellationToken ct = default)
    {
        var full = Resolve(relativePath);
        if (File.Exists(full)) File.Delete(full);
        return Task.CompletedTask;
    }

    public Task DeleteDirectoryAsync(string relativeDir, CancellationToken ct = default)
    {
        var full = Resolve(relativeDir);
        if (Directory.Exists(full)) Directory.Delete(full, recursive: true);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<string>> ListAsync(string relativeDir, CancellationToken ct = default)
    {
        var full = Resolve(relativeDir);
        IReadOnlyList<string> names = Directory.Exists(full)
            ? Directory.GetFiles(full).Select(f => Path.GetFileName(f)).OrderBy(n => n).ToList()
            : new List<string>();
        return Task.FromResult(names);
    }

    // Относительный путь → абсолютный внутри корня. "../" и абсолютные пути отбрасываются.
    private string Resolve(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath) || Path.IsPathRooted(relativePath))
            throw new ForbiddenAccessException("Некорректный путь к файлу.");

        var full = Path.GetFullPath(Path.Combine(_root, relativePath.Replace('/', Path.DirectorySeparatorChar)));
        if (!full.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.Ordinal) && full != _root)
            throw new ForbiddenAccessException("Путь выходит за пределы хранилища.");
        return full;
    }
}
