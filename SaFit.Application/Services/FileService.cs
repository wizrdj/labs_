using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SaFit.Application.Common;
using SaFit.Application.DTOs;
using SaFit.Application.Interfaces;
using SaFit.Domain;

namespace SaFit.Application.Services;

// Загрузка, хранение, выдача и удаление файлов. Физика — за IFileStorage, картинки — за IImageProcessor,
// метаданные — в базе. Контроллер только переводит IFormFile ↔ FileUploadRequest и ставит HTTP-заголовки.
public class FileService : IFileService
{
    public const string SizeSmall = "small";
    public const string SizeMedium = "medium";
    private static readonly Dictionary<string, (int W, int H)> ThumbnailSizes = new()
    {
        [SizeSmall] = (200, 200),
        [SizeMedium] = (800, 600),
    };

    private const string ChunksDir = "_chunks";
    private const string ChunkTotalMarker = "total.meta";   // хранит totalChunks между вызовами (для прогресса)

    private readonly IAppDbContext _db;
    private readonly IFileStorage _storage;
    private readonly IImageProcessor _images;
    private readonly ICurrentUser _currentUser;
    private readonly FileStorageOptions _options;
    private readonly ILogger<FileService> _logger;

    public FileService(IAppDbContext db, IFileStorage storage, IImageProcessor images,
        ICurrentUser currentUser, IOptions<FileStorageOptions> options, ILogger<FileService> logger)
    {
        _db = db;
        _storage = storage;
        _images = images;
        _currentUser = currentUser;
        _options = options.Value;
        _logger = logger;
    }

    // ---------- Загрузка ----------

    public async Task<FileMetadataDto> UploadAsync(FileUploadRequest file, bool isPublic, DateTime? expiresAt, CancellationToken ct = default)
    {
        var (entity, isNew) = await ValidateAndStoreAsync(file, isPublic, expiresAt, ct);
        if (isNew)
        {
            _db.Files.Add(entity);
            await _db.SaveChangesAsync(ct);
        }
        return ToDto(entity);
    }

    // Все или ничего: сначала валидируем каждый, потом сохраняем все в одной транзакции.
    // Если база откатилась — физические файлы тоже удаляем.
    public async Task<List<FileMetadataDto>> UploadMultipleAsync(IReadOnlyList<FileUploadRequest> files, bool isPublic, CancellationToken ct = default)
    {
        if (files.Count == 0) throw new FluentValidation.ValidationException("Не передано ни одного файла.");
        if (files.Count > _options.MaxFilesPerBatch)
            throw new FluentValidation.ValidationException($"Максимум {_options.MaxFilesPerBatch} файлов за раз.");
        if (files.Sum(f => f.Length) > _options.MaxBatchSizeBytes)
            throw new FluentValidation.ValidationException($"Общий размер больше {_options.MaxBatchSizeMb} MB.");

        // 1. Проверить ВСЕ до того, как сохранить хоть один.
        var errors = new List<string>();
        for (var i = 0; i < files.Count; i++)
        {
            var header = await ReadHeaderAsync(files[i].Content, ct);
            var fileErrors = FileValidator.Validate(files[i].FileName, files[i].ContentType, files[i].Length, header, _options);
            errors.AddRange(fileErrors.Select(e => $"[{i}] {files[i].FileName}: {e}"));
        }
        if (errors.Count > 0)
            throw new FluentValidation.ValidationException(errors.Select(e => new FluentValidation.Results.ValidationFailure("files", e)));

        // 2. Сохранить всё в одной транзакции.
        var saved = new List<FileMetadata>();
        var newlyStored = new List<FileMetadata>();   // только реально записанные на диск сейчас — их и чистить при откате
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            foreach (var f in files)
            {
                var (entity, isNew) = await ValidateAndStoreAsync(f, isPublic, null, ct);
                if (isNew) { _db.Files.Add(entity); newlyStored.Add(entity); }   // дубликат по хешу — переиспользуем запись, диск не трогаем
                saved.Add(entity);
            }
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            foreach (var e in newlyStored) await DeletePhysicalAsync(e, ct);   // база откатилась — чистим только то, что записали сейчас
            throw;
        }

        return saved.Select(ToDto).ToList();
    }

    // ---------- Чтение ----------

    public async Task<PagedResult<FileMetadataDto>> GetPagedAsync(FileQueryParameters query, CancellationToken ct = default)
    {
        // Admin видит все файлы, остальные — только свои.
        var q = _currentUser.IsAdmin
            ? _db.Files.AsNoTracking()
            : _db.Files.AsNoTracking().Where(f => f.UploadedBy == _currentUser.Id);

        if (string.Equals(query.Kind, "image", StringComparison.OrdinalIgnoreCase))
            q = q.Where(f => f.ContentType.StartsWith("image/"));
        else if (string.Equals(query.Kind, "document", StringComparison.OrdinalIgnoreCase))
            q = q.Where(f => !f.ContentType.StartsWith("image/"));

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.ToLower();
            q = q.Where(f => f.OriginalFileName.ToLower().Contains(s));
        }

        q = string.Equals(query.SortOrder, "asc", StringComparison.OrdinalIgnoreCase)
            ? q.OrderBy(f => f.UploadedAt)
            : q.OrderByDescending(f => f.UploadedAt);

        var total = await q.CountAsync(ct);
        var items = await q.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync(ct);

        return new PagedResult<FileMetadataDto>
        {
            Items = items.Select(ToDto).ToList(),
            PageNumber = query.Page,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<FileMetadataDto?> GetInfoAsync(Guid id, CancellationToken ct = default)
    {
        var file = await _db.Files.AsNoTracking().FirstOrDefaultAsync(f => f.Id == id, ct);
        if (file == null) return null;
        EnsureCanRead(file);
        return ToDto(file);
    }

    public async Task<FileDownload> OpenAsync(Guid id, bool countDownload, CancellationToken ct = default)
    {
        var file = await _db.Files.FirstOrDefaultAsync(f => f.Id == id, ct) ?? throw new KeyNotFoundException("Файл не найден.");
        EnsureCanRead(file);
        if (file.IsExpired) throw new KeyNotFoundException("Срок хранения файла истёк.");

        var stream = await _storage.OpenReadAsync(file.Path, ct);

        if (countDownload)
        {
            file.IncrementDownloads();
            await _db.SaveChangesAsync(ct);
            _logger.LogInformation("Файл {FileId} ({Name}) скачан пользователем {UserId}",
                file.Id, file.OriginalFileName, _currentUser.Id);
        }
        return new FileDownload(file, stream);
    }

    // Превью: если ещё не сгенерировано — сделать на лету и сохранить рядом с оригиналом.
    public async Task<FileDownload> OpenThumbnailAsync(Guid id, string size, CancellationToken ct = default)
    {
        if (!ThumbnailSizes.TryGetValue(size.ToLowerInvariant(), out var dims))
            throw new FluentValidation.ValidationException($"Размер превью: {string.Join(", ", ThumbnailSizes.Keys)}.");

        var file = await _db.Files.AsNoTracking().FirstOrDefaultAsync(f => f.Id == id, ct) ?? throw new KeyNotFoundException("Файл не найден.");
        EnsureCanRead(file);
        if (!file.IsImage) throw new FluentValidation.ValidationException("Превью есть только у изображений.");

        var thumbPath = file.ThumbnailPath(size.ToLowerInvariant());
        if (!await _storage.ExistsAsync(thumbPath, ct))
        {
            await using var original = await _storage.OpenReadAsync(file.Path, ct);
            await using var thumb = await _images.CreateThumbnailAsync(original, dims.W, dims.H, ct);
            await _storage.SaveAsync(thumbPath, thumb, ct);
        }

        return new FileDownload(file, await _storage.OpenReadAsync(thumbPath, ct));
    }

    // ---------- Удаление ----------

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var file = await _db.Files.FirstOrDefaultAsync(f => f.Id == id, ct) ?? throw new KeyNotFoundException("Файл не найден.");
        if (!_currentUser.IsAdmin && file.UploadedBy != _currentUser.Id)
            throw new ForbiddenAccessException("Удалять можно только свои файлы.");

        await DeletePhysicalAsync(file, ct);
        file.SoftDelete();                 // запись остаётся (история, ссылки в аудите), файл с диска удалён
        await _db.SaveChangesAsync(ct);
    }

    // ---------- Chunk upload ----------

    // Части складываются в _chunks/{uploadId}/{index}.part. Когда пришли все — собираем, валидируем целиком
    // как обычный файл, сохраняем, чистим временную папку.
    public async Task<ChunkUploadResultDto> UploadChunkAsync(FileUploadRequest chunk, string uploadId, int chunkIndex, int totalChunks, string fileName, CancellationToken ct = default)
    {
        if (!IsSafeUploadId(uploadId)) throw new FluentValidation.ValidationException("uploadId: только буквы, цифры, '-' и '_'.");
        if (totalChunks <= 0 || chunkIndex < 0 || chunkIndex >= totalChunks)
            throw new FluentValidation.ValidationException("Некорректные chunkIndex/totalChunks.");
        var nameErrors = FileValidator.ValidateName(fileName);
        if (nameErrors.Count > 0) throw new FluentValidation.ValidationException(string.Join(" ", nameErrors));

        var dir = $"{ChunksDir}/{_currentUser.Id}/{uploadId}";
        await _storage.SaveAsync($"{dir}/{chunkIndex:D6}.part", chunk.Content, ct);

        // Запоминаем общее число частей, чтобы /progress мог посчитать процент между вызовами.
        if (!await _storage.ExistsAsync($"{dir}/{ChunkTotalMarker}", ct))
            await _storage.SaveAsync($"{dir}/{ChunkTotalMarker}",
                new MemoryStream(System.Text.Encoding.UTF8.GetBytes(totalChunks.ToString())), ct);

        var received = (await _storage.ListAsync(dir, ct)).Count(n => n.EndsWith(".part"));
        if (received < totalChunks)
            return new ChunkUploadResultDto { UploadId = uploadId, ReceivedChunks = received, TotalChunks = totalChunks, Completed = false };

        // Все части на месте: склеить по порядку индексов во временный файл на диске (не в память —
        // файл может быть больше 10 MB), затем провалидировать целиком как обычную загрузку.
        var tempPath = Path.GetTempFileName();
        FileMetadataDto dto;
        await using (var assembled = new FileStream(tempPath, FileMode.Create, FileAccess.ReadWrite, FileShare.None, 81920,
                         FileOptions.Asynchronous | FileOptions.DeleteOnClose))
        {
            for (var i = 0; i < totalChunks; i++)
            {
                await using var part = await _storage.OpenReadAsync($"{dir}/{i:D6}.part", ct);
                await part.CopyToAsync(assembled, ct);
            }
            assembled.Position = 0;

            var request = new FileUploadRequest(assembled, fileName, GuessContentType(fileName), assembled.Length);
            dto = await UploadAsync(request, isPublic: false, expiresAt: null, ct);
        }

        await _storage.DeleteDirectoryAsync(dir, ct);
        return new ChunkUploadResultDto { UploadId = uploadId, ReceivedChunks = totalChunks, TotalChunks = totalChunks, Completed = true, File = dto };
    }

    public async Task<ChunkUploadResultDto> GetChunkProgressAsync(string uploadId, CancellationToken ct = default)
    {
        if (!IsSafeUploadId(uploadId)) throw new FluentValidation.ValidationException("Некорректный uploadId.");
        var dir = $"{ChunksDir}/{_currentUser.Id}/{uploadId}";
        var received = (await _storage.ListAsync(dir, ct)).Count(n => n.EndsWith(".part"));

        // Общее число частей — из маркера, записанного при первой части (0, если загрузка неизвестна/завершена и папка убрана).
        var total = 0;
        if (await _storage.ExistsAsync($"{dir}/{ChunkTotalMarker}", ct))
        {
            await using var marker = await _storage.OpenReadAsync($"{dir}/{ChunkTotalMarker}", ct);
            using var reader = new StreamReader(marker);
            int.TryParse(await reader.ReadToEndAsync(ct), out total);
        }

        return new ChunkUploadResultDto
        {
            UploadId = uploadId,
            ReceivedChunks = received,
            TotalChunks = total,
            Completed = total > 0 && received >= total
        };
    }

    // ---------- Внутреннее ----------

    // Валидация + запись на диск + метаданные (без SaveChanges — вызывающий решает, когда коммитить).
    // Возвращает (entity, isNew): isNew=false — найден дубликат по хешу, вернули существующую запись, на диск не писали.
    private async Task<(FileMetadata Entity, bool IsNew)> ValidateAndStoreAsync(FileUploadRequest file, bool isPublic, DateTime? expiresAt, CancellationToken ct)
    {
        var header = await ReadHeaderAsync(file.Content, ct);
        var errors = FileValidator.Validate(file.FileName, file.ContentType, file.Length, header, _options);
        if (errors.Count > 0)
            throw new FluentValidation.ValidationException(errors.Select(e => new FluentValidation.Results.ValidationFailure("file", e)));

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var storedName = $"{Guid.NewGuid()}{ext}";
        var now = DateTime.UtcNow;
        var relativePath = $"{now:yyyy}/{now:MM}/{now:dd}/{storedName}";   // структура по датам

        // Изображения: оптимизировать (EXIF долой, quality 90) и узнать размеры.
        Stream toSave = file.Content;
        ImageDimensions? info = null;
        if (FileValidator.IsImageExtension(ext))
        {
            file.Content.Position = 0;
            info = await _images.IdentifyAsync(file.Content, ct);
            if (info == null)
                throw new FluentValidation.ValidationException("Изображение повреждено или формат не распознан.");
            file.Content.Position = 0;
            toSave = await _images.OptimizeAsync(file.Content, file.ContentType, ct);
        }

        toSave.Position = 0;
        var hash = Convert.ToHexString(await SHA256.HashDataAsync(toSave, ct));
        toSave.Position = 0;
        var size = toSave.Length;

        // Дедупликация: если у ЭТОГО пользователя уже есть файл с таким же содержимым (хешем) —
        // возвращаем его, не пишем копию на диск и не создаём новую запись. Экономия места.
        // Scope — на пользователя: вернуть чужую запись нельзя (у неё другой UploadedBy → 403 при скачивании),
        // поэтому дедуп в рамках владельца. query filter уже отсекает soft-deleted.
        var duplicate = await _db.Files
            .FirstOrDefaultAsync(f => f.UploadedBy == _currentUser.Id && f.Hash == hash, ct);
        if (duplicate != null)
        {
            if (!ReferenceEquals(toSave, file.Content)) await toSave.DisposeAsync();
            _logger.LogInformation("Дубликат файла по хешу — переиспользована запись {FileId} для пользователя {UserId}",
                duplicate.Id, _currentUser.Id);
            return (duplicate, false);
        }

        await _storage.SaveAsync(relativePath, toSave, ct);
        if (!ReferenceEquals(toSave, file.Content)) await toSave.DisposeAsync();

        var entity = new FileMetadata(storedName, file.FileName, file.ContentType, size,
            _currentUser.Id, relativePath, hash, isPublic, expiresAt);
        if (info != null) entity.SetDimensions(info.Width, info.Height);

        // Превью small/medium — сразу при загрузке.
        if (info != null)
        {
            foreach (var (sizeName, dims) in ThumbnailSizes)
            {
                await using var original = await _storage.OpenReadAsync(relativePath, ct);
                await using var thumb = await _images.CreateThumbnailAsync(original, dims.W, dims.H, ct);
                await _storage.SaveAsync(entity.ThumbnailPath(sizeName), thumb, ct);
            }
        }

        return (entity, true);
    }

    private async Task DeletePhysicalAsync(FileMetadata file, CancellationToken ct)
    {
        await _storage.DeleteAsync(file.Path, ct);
        if (file.IsImage)
            foreach (var sizeName in ThumbnailSizes.Keys)
                await _storage.DeleteAsync(file.ThumbnailPath(sizeName), ct);
    }

    private void EnsureCanRead(FileMetadata file)
    {
        if (!file.CanBeAccessedBy(_currentUser.Id, _currentUser.IsAdmin))
            throw new ForbiddenAccessException("Нет доступа к файлу.");
    }

    private static async Task<byte[]> ReadHeaderAsync(Stream content, CancellationToken ct)
    {
        content.Position = 0;
        var buffer = new byte[FileValidator.HeaderLength];
        var read = 0;
        while (read < buffer.Length)
        {
            var n = await content.ReadAsync(buffer.AsMemory(read, buffer.Length - read), ct);
            if (n == 0) break;
            read += n;
        }
        content.Position = 0;
        return buffer[..read];
    }

    private static bool IsSafeUploadId(string id) =>
        !string.IsNullOrWhiteSpace(id) && id.Length <= 64 && id.All(c => char.IsLetterOrDigit(c) || c == '-' || c == '_');

    private static string GuessContentType(string fileName) => Path.GetExtension(fileName).ToLowerInvariant() switch
    {
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        ".gif" => "image/gif",
        ".webp" => "image/webp",
        ".pdf" => "application/pdf",
        ".doc" => "application/msword",
        ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        ".xls" => "application/vnd.ms-excel",
        ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        _ => "application/octet-stream"
    };

    public FileMetadataDto ToDto(FileMetadata f) => new()
    {
        Id = f.Id,
        OriginalFileName = f.OriginalFileName,
        ContentType = f.ContentType,
        Size = f.Size,
        IsPublic = f.IsPublic,
        UploadedAt = f.UploadedAt,
        ExpiresAt = f.ExpiresAt,
        DownloadCount = f.DownloadCount,
        Width = f.Width,
        Height = f.Height,
        Url = $"{_options.PublicBaseUrl}/{f.Id}",
        ThumbnailUrl = f.IsImage ? $"{_options.PublicBaseUrl}/{f.Id}/thumbnail?size=small" : null
    };
}
