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
    private readonly IMapper _mapper;
    private readonly IValidator<CreateOutfitDto> _createValidator;
    private readonly IValidator<UpdateOutfitDto> _updateValidator;
    private readonly IAppDbContext _context;

    public OutfitService(
        IMapper mapper,
        IValidator<CreateOutfitDto> createValidator,
        IValidator<UpdateOutfitDto> updateValidator,
        IAppDbContext context)
    {
        _mapper = mapper;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _context = context;
    }

    public async Task<IEnumerable<OutfitListDto>> GetAllAsync()
    {
        // Проекция вместо Include: ItemCount считается подзапросом COUNT в SQL,
        // строки OutfitItem не загружаются.
        return await _context.Outfits
            .AsNoTracking()
            .Select(o => new OutfitListDto
            {
                Id = o.Id,
                UserId = o.UserId,
                Caption = o.Caption,
                ItemCount = o.Items.Count
            })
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
        // Проекция в DTO прямо в запросе: ItemCount — подзапрос COUNT, коллекция не грузится.
        var dtos = await q
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(o => new OutfitListDto
            {
                Id = o.Id,
                UserId = o.UserId,
                Caption = o.Caption,
                ItemCount = o.Items.Count
            })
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
        return ToResponse(outfit);
    }

    public async Task<OutfitResponseDto> CreateAsync(CreateOutfitDto dto)
    {
        await _createValidator.ValidateAndThrowAsync(dto);
        var entity = _mapper.Map<Outfit>(dto);
        _context.Outfits.Add(entity);
        for (int i = 0; i < dto.WardrobeItemIds.Count; i++)
            _context.OutfitItems.Add(new OutfitItem(entity.Id, dto.WardrobeItemIds[i], i));
        await _context.SaveChangesAsync();
        return (await GetByIdAsync(entity.Id))!;

    }

    public async Task<OutfitResponseDto> UpdateAsync(Guid id, UpdateOutfitDto dto)
    {
        await _updateValidator.ValidateAndThrowAsync(dto);

        // Явная транзакция: два SaveChanges (удаление старого состава + вставка нового) с
        // бизнес-проверкой между ними. Один SaveChanges был бы атомарен сам — здесь транзакция
        // оправдана именно двумя шагами и откатом первого при несуществующей вещи.
        await using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            var entity = await _context.Outfits.FindAsync(id);   // с трекингом — чтобы UpdateDetails сохранился
            if (entity == null) throw new KeyNotFoundException();
            entity.UpdateDetails(dto.EventId, dto.Caption);

            // 1. удалить старые строки состава этого образа
            var current = await _context.OutfitItems
                .Where(oi => oi.OutfitId == id)
                .ToListAsync();
            _context.OutfitItems.RemoveRange(current);
            await _context.SaveChangesAsync();            // первый SaveChanges

            // 2. бизнес-проверка: каждая переданная вещь реально существует
            foreach (var wardrobeItemId in dto.WardrobeItemIds)
            {
                var exists = await _context.WardrobeItems.AnyAsync(w => w.Id == wardrobeItemId);
                if (!exists) throw new KeyNotFoundException($"Вещь {wardrobeItemId} не найдена");
            }

            // 3. добавить новый состав с Position = порядок в списке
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
        var entity =  await _context.Outfits.FindAsync(id);
        if (entity == null) throw new KeyNotFoundException();
        _context.Outfits.Remove(entity);
        await _context.SaveChangesAsync();    }

    // Маппит образ в DTO и подтягивает связанные вещи по списку id.
    private OutfitResponseDto ToResponse(Outfit outfit)
    {
        var dto = _mapper.Map<OutfitResponseDto>(outfit);
        var ordered = outfit.Items.OrderBy(i => i.Position).ToList();
        dto.Items = _mapper.Map<List<WardrobeItemListDto>>(ordered.Select(i => i.WardrobeItem));
        dto.WardrobeItemIds = ordered.Select(i => i.WardrobeItemId).ToList();
        return dto;
    }
}