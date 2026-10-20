using AutoMapper;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SaFit.Application.Common;
using SaFit.Application.DTOs;
using SaFit.Application.Interfaces;
using SaFit.Domain;

namespace SaFit.Application.Services;

public class WardrobeItemService : IWardrobeItemService
{
    private readonly IAppDbContext _context;
    private readonly IMapper _mapper;
    private readonly IValidator<CreateWardrobeItemDto> _createValidator;
    private readonly IValidator<UpdateWardrobeItemDto> _updateValidator;

    public WardrobeItemService(
        IAppDbContext context,
        IMapper mapper,
        IValidator<CreateWardrobeItemDto> createValidator,
        IValidator<UpdateWardrobeItemDto> updateValidator)
    {
        _context = context;
        _mapper = mapper;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<IEnumerable<WardrobeItemListDto>> GetAllAsync()
    {
        var items = await _context.WardrobeItems.AsNoTracking().ToListAsync();
        return _mapper.Map<IEnumerable<WardrobeItemListDto>>(items);
    }

    public async Task<IEnumerable<WardrobeItemListDto>> GetByUserAsync(Guid userId)
    {
        var items = await _context.WardrobeItems
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .ToListAsync();
        return _mapper.Map<IEnumerable<WardrobeItemListDto>>(items);
    }

    public async Task<PagedResult<WardrobeItemListDto>> GetPagedAsync(WardrobeItemQueryParameters query)
    {
        // IQueryable — фильтры/сортировка/пагинация транслируются в SQL, а не крутятся в памяти
        var q = _context.WardrobeItems.AsNoTracking();

        if (query.Category.HasValue) q = q.Where(x => x.Category == query.Category.Value);
        if (query.Season.HasValue) q = q.Where(x => x.Season == query.Season.Value);
        if (query.Formality.HasValue) q = q.Where(x => x.Formality == query.Formality.Value);

        // поиск по цвету без учёта регистра, провайдеро-независимо (EF → LOWER(col) LIKE LOWER(..))
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.ToLower();
            q = q.Where(x => x.Color.ToLower().Contains(search));
        }

        var desc = string.Equals(query.SortOrder, "desc", StringComparison.OrdinalIgnoreCase);
        q = query.SortBy?.ToLower() switch
        {
            "color" => desc ? q.OrderByDescending(x => x.Color) : q.OrderBy(x => x.Color),
            _       => desc ? q.OrderByDescending(x => x.CreatedAt) : q.OrderBy(x => x.CreatedAt),
        };

        var totalCount = await q.CountAsync();
        var pageItems = await q.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync();
        var dtos = _mapper.Map<IEnumerable<WardrobeItemListDto>>(pageItems);

        return new PagedResult<WardrobeItemListDto>
        {
            Items = dtos,
            PageNumber = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<WardrobeItemResponseDto?> GetByIdAsync(Guid id)
    {
        var item = await _context.WardrobeItems
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return null;
        return _mapper.Map<WardrobeItemResponseDto>(item);
    }

    // Статистика: сколько вещей в каждой категории (GroupBy + Count — один GROUP BY в SQL).
    public async Task<List<WardrobeCategoryCountDto>> GetStatsByCategoryAsync()
    {
        return await _context.WardrobeItems
            .AsNoTracking()
            .GroupBy(x => x.Category)
            .Select(g => new WardrobeCategoryCountDto { Category = g.Key, Count = g.Count() })
            .ToListAsync();
    }

    public async Task<WardrobeItemResponseDto> CreateAsync(CreateWardrobeItemDto dto)
    {
        await _createValidator.ValidateAndThrowAsync(dto);
        var entity = _mapper.Map<WardrobeItem>(dto);
        _context.WardrobeItems.Add(entity);
        await _context.SaveChangesAsync();
        return _mapper.Map<WardrobeItemResponseDto>(entity);
    }

    public async Task<WardrobeItemResponseDto> UpdateAsync(Guid id, UpdateWardrobeItemDto dto)
    {
        await _updateValidator.ValidateAndThrowAsync(dto);
        var entity = await _context.WardrobeItems.FindAsync(id);
        if (entity == null) throw new KeyNotFoundException();
        entity.UpdateDetails(dto.PhotoUrl, dto.Color, dto.Category, dto.Season, dto.Formality);
        await _context.SaveChangesAsync();
        return _mapper.Map<WardrobeItemResponseDto>(entity);
    }

    public async Task DeleteAsync(Guid id)
    {
        var entity = await _context.WardrobeItems.FindAsync(id);
        if (entity == null) throw new KeyNotFoundException();
        _context.WardrobeItems.Remove(entity);
        await _context.SaveChangesAsync();
    }

    public async Task<BulkOperationResult> BulkCreateAsync(IEnumerable<CreateWardrobeItemDto> dtos)
    {
        var result = new BulkOperationResult();
        var index = 0;

        foreach (var dto in dtos)
        {
            try
            {
                var created = await CreateAsync(dto);   // переиспользуем — там валидация+маппинг+сохранение
                result.Results.Add(new BulkItemResult { Index = index, Success = true, Id = created.Id });
            }
            catch (Exception ex)
            {
                result.Results.Add(new BulkItemResult { Index = index, Success = false, Error = ex.Message });
            }
            index++;
        }

        result.TotalProcessed = result.Results.Count;
        result.SucceededCount = result.Results.Count(r => r.Success);
        result.FailedCount    = result.Results.Count(r => !r.Success);
        return result;
    }

    public async Task<BulkOperationResult> BulkDeleteAsync(IEnumerable<Guid> ids)
    {
        var result = new BulkOperationResult();
        var index = 0;

        foreach (var id in ids)
        {
            try
            {
                await DeleteAsync(id);
                result.Results.Add(new BulkItemResult { Index = index, Success = true, Id = id });
            }
            catch (Exception ex)
            {
                result.Results.Add(new BulkItemResult { Index = index, Success = false, Id = id, Error = ex.Message });
            }
            index++;
        }

        result.TotalProcessed = result.Results.Count;
        result.SucceededCount = result.Results.Count(r => r.Success);
        result.FailedCount    = result.Results.Count(r => !r.Success);
        return result;
    }
}
