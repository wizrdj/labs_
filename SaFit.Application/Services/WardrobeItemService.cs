using AutoMapper;
using FluentValidation;
using SaFit.Application.Common;
using SaFit.Application.DTOs;
using SaFit.Application.Interfaces;
using SaFit.Domain;

namespace SaFit.Application.Services;

public class WardrobeItemService : IWardrobeItemService
{
    private readonly IWardrobeItemRepository _repository;
    private readonly IMapper _mapper;
    private readonly IValidator<CreateWardrobeItemDto> _createValidator;
    private readonly IValidator<UpdateWardrobeItemDto> _updateValidator;

    // Конструктор: зависимости приходят снаружи (DI их подставит сам).
    public WardrobeItemService(
        IWardrobeItemRepository repository,
        IMapper mapper,
        IValidator<CreateWardrobeItemDto> createValidator,
        IValidator<UpdateWardrobeItemDto> updateValidator)
    {
        _repository = repository;
        _mapper = mapper;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<IEnumerable<WardrobeItemListDto>> GetAllAsync()
    {

        var items = await _repository.GetAllAsync();
        return _mapper.Map<IEnumerable<WardrobeItemListDto>>(items);
    }

    public async Task<IEnumerable<WardrobeItemListDto>> GetByUserAsync(Guid userId)
    {
        var items = await _repository.FindByUserAsync(userId);
        return _mapper.Map<IEnumerable<WardrobeItemListDto>>(items);
    }

    public async Task<PagedResult<WardrobeItemListDto>> GetPagedAsync(WardrobeItemQueryParameters query)
    {
        // старт: берём все вещи, дальше фильтруем/сортируем в памяти
        var items = (await _repository.GetAllAsync()).AsEnumerable();

        // --- ФИЛЬТРЫ (каждый применяется, только если задан) ---
        if (query.Category.HasValue) items = items.Where(x => x.Category == query.Category.Value);
        if (query.Season.HasValue) items = items.Where(x => x.Season == query.Season.Value);
        if (query.Formality.HasValue) items = items.Where(x => x.Formality == query.Formality.Value);
        

        // --- ПОИСК по цвету: частичное совпадение, без учёта регистра ---
        if (!string.IsNullOrWhiteSpace(query.Search)) 
            items = items.Where(x => x.Color.Contains(query.Search, StringComparison.OrdinalIgnoreCase));

        // --- СОРТИРОВКА (образец: по цвету или по дате создания, asc/desc) ---
        var desc = string.Equals(query.SortOrder, "desc", StringComparison.OrdinalIgnoreCase);
        items = query.SortBy?.ToLower() switch
        {
            "color" => desc ? items.OrderByDescending(x => x.Color) : items.OrderBy(x => x.Color),
            _       => desc ? items.OrderByDescending(x => x.CreatedAt) : items.OrderBy(x => x.CreatedAt),
        };

        // --- ВСЕГО (до пагинации!) ---
        var totalCount = items.Count();

        // --- СТРАНИЦА: пропустить (Page-1)*PageSize, взять PageSize ---
        items = items.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize);

        var dtos = _mapper.Map<IEnumerable<WardrobeItemListDto>>(items);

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
        var item = await _repository.GetByIdAsync(id);
        if (item == null) return null;
        else return _mapper.Map<WardrobeItemResponseDto>(item);
    }

    public async Task<WardrobeItemResponseDto> CreateAsync(CreateWardrobeItemDto dto)
    { 
        await _createValidator.ValidateAndThrowAsync(dto);   // упадёт, если невалидно
        var entity  = _mapper.Map<WardrobeItem>(dto);
        var created = await _repository.CreateAsync(entity);
        return _mapper.Map<WardrobeItemResponseDto>(created);
    }

    public async Task<WardrobeItemResponseDto> UpdateAsync(Guid id, UpdateWardrobeItemDto dto)
    {
        await _updateValidator.ValidateAndThrowAsync(dto);
        var entity = await _repository.GetByIdAsync(id);
        if (entity == null) throw new KeyNotFoundException();
        entity.UpdateDetails(dto.PhotoUrl, dto.Color, dto.Category, dto.Season, dto.Formality);
        var updated = await _repository.UpdateAsync(entity);
        return _mapper.Map<WardrobeItemResponseDto>(updated);
    }

    public async Task DeleteAsync(Guid id)
    {
        await _repository.DeleteAsync(id);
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