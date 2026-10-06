using AutoMapper;
using FluentValidation;
using SaFit.Application.Common;
using SaFit.Application.DTOs;
using SaFit.Application.Interfaces;
using SaFit.Domain;

namespace SaFit.Application.Services;

public class OutfitService : IOutfitService
{
    private readonly IOutfitRepository _repository;
    private readonly IWardrobeItemRepository _itemRepository; // для связанных вещей
    private readonly IMapper _mapper;
    private readonly IValidator<CreateOutfitDto> _createValidator;
    private readonly IValidator<UpdateOutfitDto> _updateValidator;

    public OutfitService(
        IOutfitRepository repository,
        IWardrobeItemRepository itemRepository,
        IMapper mapper,
        IValidator<CreateOutfitDto> createValidator,
        IValidator<UpdateOutfitDto> updateValidator)
    {
        _repository = repository;
        _itemRepository = itemRepository;
        _mapper = mapper;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<IEnumerable<OutfitListDto>> GetAllAsync()
    {
        var items = await _repository.GetAllAsync();
        return _mapper.Map<IEnumerable<OutfitListDto>>(items);
    }

    public async Task<PagedResult<OutfitListDto>> GetPagedAsync(OutfitQueryParameters query)
    {
        var items = (await _repository.GetAllAsync()).AsEnumerable();

        if (query.UserId.HasValue) items = items.Where(x => x.UserId == query.UserId.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
            items = items.Where(x => x.Caption.Contains(query.Search, StringComparison.OrdinalIgnoreCase));

        var desc = string.Equals(query.SortOrder, "desc", StringComparison.OrdinalIgnoreCase);
        items = query.SortBy?.ToLower() switch
        {
            "caption" => desc ? items.OrderByDescending(x => x.Caption) : items.OrderBy(x => x.Caption),
            _         => desc ? items.OrderByDescending(x => x.CreatedAt) : items.OrderBy(x => x.CreatedAt),
        };

        var totalCount = items.Count();
        items = items.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize);
        var dtos = _mapper.Map<IEnumerable<OutfitListDto>>(items);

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
        var outfit = await _repository.GetByIdAsync(id);
        if (outfit == null) return null;
        return await ToResponseWithItemsAsync(outfit);
    }

    public async Task<OutfitResponseDto> CreateAsync(CreateOutfitDto dto)
    {
        await _createValidator.ValidateAndThrowAsync(dto);
        var entity = _mapper.Map<Outfit>(dto);
        var created = await _repository.CreateAsync(entity);
        return await ToResponseWithItemsAsync(created);
    }

    public async Task<OutfitResponseDto> UpdateAsync(Guid id, UpdateOutfitDto dto)
    {
        await _updateValidator.ValidateAndThrowAsync(dto);
        var entity = await _repository.GetByIdAsync(id);
        if (entity == null) throw new KeyNotFoundException();
        entity.UpdateDetails(dto.EventId, dto.WardrobeItemIds, dto.Caption);
        var updated = await _repository.UpdateAsync(entity);
        return await ToResponseWithItemsAsync(updated);
    }

    public async Task DeleteAsync(Guid id)
    {
        await _repository.DeleteAsync(id);
    }

    // Маппит образ в DTO и подтягивает связанные вещи по списку id.
    private async Task<OutfitResponseDto> ToResponseWithItemsAsync(Outfit outfit)
    {
        var dto = _mapper.Map<OutfitResponseDto>(outfit);

        var ids = outfit.WardrobeItemIds.ToHashSet();
        var allItems = await _itemRepository.GetAllAsync();
        var related = allItems.Where(i => ids.Contains(i.Id));
        dto.Items = _mapper.Map<List<WardrobeItemListDto>>(related);

        return dto;
    }
}