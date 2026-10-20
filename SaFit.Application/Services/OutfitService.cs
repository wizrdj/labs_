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
        var items = await _context.Outfits.AsNoTracking().Include(o => o.Items).ToListAsync();
        return _mapper.Map<IEnumerable<OutfitListDto>>(items);
    }

    public async Task<PagedResult<OutfitListDto>> GetPagedAsync(OutfitQueryParameters query)
    {
        IQueryable<Outfit> q = _context.Outfits
            .AsNoTracking()
            .Include(o => o.Items);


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
        var pageItems = await q
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();
        var dtos = _mapper.Map<IEnumerable<OutfitListDto>>(pageItems);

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
        var entity =  await _context.Outfits.FindAsync(id);
        if (entity == null) throw new KeyNotFoundException();
        entity.UpdateDetails(dto.EventId, dto.Caption);
        await _context.SaveChangesAsync();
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