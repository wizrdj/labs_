using AutoMapper;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SaFit.Application.Common;
using SaFit.Application.DTOs;
using SaFit.Application.Interfaces;
using SaFit.Domain;

namespace SaFit.Application.Services;

public class OutfitService : IOutfitService
{
    private readonly IAppDbContext _context;
    private readonly IMapper _mapper;
    private readonly IValidator<CreateOutfitDto> _createValidator;
    private readonly IValidator<UpdateOutfitDto> _updateValidator;
    private readonly ICurrentUser _currentUser;

    public OutfitService(
        IAppDbContext context,
        IMapper mapper,
        IValidator<CreateOutfitDto> createValidator,
        IValidator<UpdateOutfitDto> updateValidator,
        ICurrentUser currentUser)
    {
        _context = context;
        _mapper = mapper;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _currentUser = currentUser;
    }

    // Образы — публичный контент ленты: список видят все авторизованные.
    // А вот править/удалять — только автор или модератор/админ (resource-based authorization).
    public async Task<IEnumerable<OutfitListDto>> GetAllAsync()
    {
        // Проекция вместо Include: ItemCount считается подзапросом COUNT в SQL.
        return await _context.Outfits
            .AsNoTracking()
            .Select(o => new OutfitListDto { Id = o.Id, UserId = o.UserId, Caption = o.Caption, ItemCount = o.Items.Count })
            .ToListAsync();
    }

    public async Task<PagedResult<OutfitListDto>> GetPagedAsync(OutfitQueryParameters query)
    {
        IQueryable<Outfit> q = _context.Outfits.AsNoTracking();

        if (query.UserId.HasValue) q = q.Where(x => x.UserId == query.UserId.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.ToLower();
            q = q.Where(x => x.Caption.ToLower().Contains(search));
        }

        var desc = string.Equals(query.SortOrder, "desc", StringComparison.OrdinalIgnoreCase);
        q = query.SortBy?.ToLower() switch
        {
            "caption" => desc ? q.OrderByDescending(x => x.Caption) : q.OrderBy(x => x.Caption),
            _         => desc ? q.OrderByDescending(x => x.CreatedAt) : q.OrderBy(x => x.CreatedAt),
        };

        var totalCount = await q.CountAsync();
        var dtos = await q
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(o => new OutfitListDto { Id = o.Id, UserId = o.UserId, Caption = o.Caption, ItemCount = o.Items.Count })
            .ToListAsync();

        return new PagedResult<OutfitListDto>
        {
            Items = dtos,
            PageNumber = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<OutfitResponseDto?> GetByIdAsync(Guid id)
    {
        var outfit = await _context.Outfits
            .AsNoTracking()
            .Include(o => o.Items).ThenInclude(i => i.WardrobeItem)
            .FirstOrDefaultAsync(o => o.Id == id);
        if (outfit == null) return null;

        var dto = ToResponse(outfit);
        // Прикреплённые изображения образа (галерея) — с превью, размером и типом для фронта.
        dto.Images = await _context.OutfitAttachments.AsNoTracking()
            .Where(a => a.OutfitId == id)
            .OrderBy(a => a.Order)
            .Select(a => new OutfitImageDto
            {
                FileId = a.FileId,
                Order = a.Order,
                Width = a.File!.Width,
                Height = a.File.Height,
                FileSize = a.File.Size,
                FileType = a.File.ContentType.StartsWith("image/") ? "image" : "document",
                Url = $"/api/files/{a.FileId}",
                ThumbnailUrl = $"/api/files/{a.FileId}/thumbnail?size=medium"
            })
            .ToListAsync();
        return dto;
    }

    public async Task<OutfitResponseDto> CreateAsync(CreateOutfitDto dto)
    {
        await _createValidator.ValidateAndThrowAsync(dto);

        // Вещи в образ — только свои: чужие id отбрасываются проверкой владельца.
        var ownedCount = await _context.WardrobeItems
            .CountAsync(w => dto.WardrobeItemIds.Contains(w.Id) && w.UserId == _currentUser.Id);
        if (ownedCount != dto.WardrobeItemIds.Distinct().Count())
            throw new ForbiddenAccessException("В образ можно добавлять только свои вещи.");

        var entity = new Outfit(_currentUser.Id, dto.EventId, dto.Caption);
        _context.Outfits.Add(entity);
        for (int i = 0; i < dto.WardrobeItemIds.Count; i++)
            _context.OutfitItems.Add(new OutfitItem(entity.Id, dto.WardrobeItemIds[i], i));

        // Прикрепить сразу переданные изображения — только свои и только картинки (как в галерее).
        if (dto.ImageIds.Count > 0)
        {
            var imageFiles = await _context.Files.Where(f => dto.ImageIds.Contains(f.Id)).ToListAsync();
            if (imageFiles.Count != dto.ImageIds.Distinct().Count())
                throw new KeyNotFoundException("Некоторые изображения не найдены.");
            if (imageFiles.Any(f => f.UploadedBy != _currentUser.Id))
                throw new ForbiddenAccessException("Прикреплять можно только свои изображения.");
            if (imageFiles.Any(f => !f.IsImage))
                throw new ValidationException("Прикреплять к образу можно только изображения.");
            for (int i = 0; i < dto.ImageIds.Count; i++)
                _context.OutfitAttachments.Add(new OutfitAttachment(entity.Id, dto.ImageIds[i], i));
        }

        await _context.SaveChangesAsync();
        return (await GetByIdAsync(entity.Id))!;
    }

    public async Task<OutfitResponseDto> UpdateAsync(Guid id, UpdateOutfitDto dto)
    {
        await _updateValidator.ValidateAndThrowAsync(dto);

        // Явная транзакция: два SaveChanges (удаление старого состава + вставка нового) с
        // бизнес-проверкой между ними и откатом при несуществующей вещи.
        await using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            var entity = await _context.Outfits.FindAsync(id);   // с трекингом — чтобы UpdateDetails сохранился
            if (entity == null) throw new KeyNotFoundException();
            if (!_currentUser.CanAccess(entity.UserId)) throw new ForbiddenAccessException("Редактировать можно только свои образы.");

            entity.UpdateDetails(dto.EventId, dto.Caption);

            var current = await _context.OutfitItems.Where(oi => oi.OutfitId == id).ToListAsync();
            _context.OutfitItems.RemoveRange(current);
            await _context.SaveChangesAsync();            // первый SaveChanges

            foreach (var wardrobeItemId in dto.WardrobeItemIds)
            {
                var exists = await _context.WardrobeItems.AnyAsync(w => w.Id == wardrobeItemId && w.UserId == entity.UserId);
                if (!exists) throw new KeyNotFoundException($"Вещь {wardrobeItemId} не найдена у владельца образа");
            }

            for (int i = 0; i < dto.WardrobeItemIds.Count; i++)
                _context.OutfitItems.Add(new OutfitItem(id, dto.WardrobeItemIds[i], i));
            await _context.SaveChangesAsync();            // второй SaveChanges

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();   // любая ошибка — откат ОБОИХ SaveChanges
            throw;
        }

        return (await GetByIdAsync(id))!;
    }

    public async Task DeleteAsync(Guid id)
    {
        var entity = await _context.Outfits.FindAsync(id);
        if (entity == null) throw new KeyNotFoundException();
        if (!_currentUser.CanAccess(entity.UserId)) throw new ForbiddenAccessException("Удалять можно только свои образы.");

        _context.Outfits.Remove(entity);
        await _context.SaveChangesAsync();
    }

    private OutfitResponseDto ToResponse(Outfit outfit)
    {
        var dto = _mapper.Map<OutfitResponseDto>(outfit);
        var ordered = outfit.Items.OrderBy(i => i.Position).ToList();
        dto.Items = _mapper.Map<List<WardrobeItemListDto>>(ordered.Select(i => i.WardrobeItem));
        dto.WardrobeItemIds = ordered.Select(i => i.WardrobeItemId).ToList();
        return dto;
    }
}
