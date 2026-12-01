using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SaFit.Application.Common;
using SaFit.Application.DTOs;
using SaFit.Application.Interfaces;
using SaFit.Domain;

namespace SaFit.Application.Services;

public class GalleryService : IGalleryService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IFileService _files;
    private readonly IMapper _mapper;
    private readonly FileStorageOptions _options;

    public GalleryService(IAppDbContext db, ICurrentUser currentUser, IFileService files, IMapper mapper, IOptions<FileStorageOptions> options)
    {
        _db = db;
        _currentUser = currentUser;
        _files = files;
        _mapper = mapper;
        _options = options.Value;
    }

    // Галерея образа, по порядку Order. Проекция — коллекции не грузятся целиком.
    public async Task<List<OutfitImageDto>> GetOutfitImagesAsync(Guid outfitId, CancellationToken ct = default)
    {
        if (!await _db.Outfits.AnyAsync(o => o.Id == outfitId, ct)) throw new KeyNotFoundException("Образ не найден.");

        var rows = await _db.OutfitAttachments.AsNoTracking()
            .Where(a => a.OutfitId == outfitId)
            .OrderBy(a => a.Order)
            .Select(a => new { a.FileId, a.Order, a.File!.Width, a.File.Height, a.File.Size, a.File.ContentType })
            .ToListAsync(ct);

        return rows.Select(r => new OutfitImageDto
        {
            FileId = r.FileId,
            Order = r.Order,
            Width = r.Width,
            Height = r.Height,
            FileSize = r.Size,
            FileType = r.ContentType.StartsWith("image/") ? "image" : "document",
            Url = $"{_options.PublicBaseUrl}/{r.FileId}",
            ThumbnailUrl = $"{_options.PublicBaseUrl}/{r.FileId}/thumbnail?size=medium"
        }).ToList();
    }

    public async Task<OutfitImageDto> AttachToOutfitAsync(Guid outfitId, AttachImageDto dto, CancellationToken ct = default)
    {
        var outfit = await _db.Outfits.AsNoTracking().FirstOrDefaultAsync(o => o.Id == outfitId, ct)
                     ?? throw new KeyNotFoundException("Образ не найден.");
        if (!_currentUser.CanAccess(outfit.UserId)) throw new ForbiddenAccessException("Галерею можно менять только в своём образе.");

        var file = await _db.Files.AsNoTracking().FirstOrDefaultAsync(f => f.Id == dto.FileId, ct)
                   ?? throw new KeyNotFoundException("Файл не найден.");

        // Проверки из задания: файл существует, принадлежит пользователю, и это изображение.
        if (file.UploadedBy != outfit.UserId) throw new ForbiddenAccessException("Прикреплять можно только свои файлы.");
        if (!file.IsImage) throw new FluentValidation.ValidationException("В галерею образа — только изображения.");
        if (await _db.OutfitAttachments.AnyAsync(a => a.OutfitId == outfitId && a.FileId == dto.FileId, ct))
            throw new FluentValidation.ValidationException("Это изображение уже в галерее.");

        _db.OutfitAttachments.Add(new OutfitAttachment(outfitId, dto.FileId, dto.Order));
        await _db.SaveChangesAsync(ct);

        return new OutfitImageDto
        {
            FileId = file.Id,
            Order = dto.Order,
            Width = file.Width,
            Height = file.Height,
            FileSize = file.Size,
            FileType = file.IsImage ? "image" : "document",
            Url = $"{_options.PublicBaseUrl}/{file.Id}",
            ThumbnailUrl = $"{_options.PublicBaseUrl}/{file.Id}/thumbnail?size=medium"
        };
    }

    public async Task DetachFromOutfitAsync(Guid outfitId, Guid fileId, bool deleteFile, CancellationToken ct = default)
    {
        var outfit = await _db.Outfits.AsNoTracking().FirstOrDefaultAsync(o => o.Id == outfitId, ct)
                     ?? throw new KeyNotFoundException("Образ не найден.");
        if (!_currentUser.CanAccess(outfit.UserId)) throw new ForbiddenAccessException("Галерею можно менять только в своём образе.");

        var link = await _db.OutfitAttachments.FirstOrDefaultAsync(a => a.OutfitId == outfitId && a.FileId == fileId, ct)
                   ?? throw new KeyNotFoundException("Изображение не прикреплено к образу.");

        _db.OutfitAttachments.Remove(link);
        await _db.SaveChangesAsync(ct);

        // Опционально — удалить и сам файл (с диска + превью).
        if (deleteFile) await _files.DeleteAsync(fileId, ct);
    }

    // Фото вещи: ссылка на свой файл-изображение. null — убрать фото.
    public async Task<WardrobeItemResponseDto> SetWardrobePhotoAsync(Guid wardrobeItemId, Guid? fileId, CancellationToken ct = default)
    {
        var item = await _db.WardrobeItems.FirstOrDefaultAsync(w => w.Id == wardrobeItemId, ct)
                   ?? throw new KeyNotFoundException("Вещь не найдена.");
        if (!_currentUser.CanAccess(item.UserId)) throw new ForbiddenAccessException("Фото можно менять только у своей вещи.");

        FileMetadata? file = null;
        if (fileId.HasValue)
        {
            file = await _db.Files.AsNoTracking().FirstOrDefaultAsync(f => f.Id == fileId.Value, ct)
                   ?? throw new KeyNotFoundException("Файл не найден.");
            if (file.UploadedBy != item.UserId) throw new ForbiddenAccessException("Фото вещи — только из своих файлов.");
            if (!file.IsImage) throw new FluentValidation.ValidationException("Фото вещи должно быть изображением.");
        }

        item.SetPhoto(fileId);
        await _db.SaveChangesAsync(ct);

        var dto = _mapper.Map<WardrobeItemResponseDto>(item);
        // Навигация PhotoFile у tracked-сущности не загружена — размер/тип берём из уже прочитанного файла.
        if (file != null) { dto.PhotoFileSize = file.Size; dto.PhotoFileType = file.IsImage ? "image" : "document"; }
        return dto;
    }
}
