using AutoMapper;
using FluentValidation;
using SaFit.Application.Common;
using SaFit.Application.DTOs;
using SaFit.Application.Interfaces;
using SaFit.Domain;

namespace SaFit.Application.Services;

public class EventService : IEventService
{
    private readonly IEventRepository _repository;
    private readonly IMapper _mapper;
    private readonly IValidator<CreateEventDto> _createValidator;
    private readonly IValidator<UpdateEventDto> _updateValidator;

    public EventService(
        IEventRepository repository,
        IMapper mapper,
        IValidator<CreateEventDto> createValidator,
        IValidator<UpdateEventDto> updateValidator)
    {
        _repository = repository;
        _mapper = mapper;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<IEnumerable<EventListDto>> GetAllAsync()
    {
        var items = await _repository.GetAllAsync();
        return _mapper.Map<IEnumerable<EventListDto>>(items);
    }

    public async Task<IEnumerable<EventListDto>> GetUpcomingAsync()
    {
        var items = await _repository.GetAllAsync();
        var upcoming = items.Where(e => !e.IsExpired()); // ещё не прошедшие — через доменный метод
        return _mapper.Map<IEnumerable<EventListDto>>(upcoming);
    }

    public async Task<PagedResult<EventListDto>> GetPagedAsync(EventQueryParameters query)
    {
        var items = (await _repository.GetAllAsync()).AsEnumerable();

        // --- ФИЛЬТРЫ ---
        if (query.Type.HasValue) items = items.Where(x => x.Type == query.Type.Value);
        if (query.DateFrom.HasValue) items = items.Where(x => x.Date >= query.DateFrom.Value);
        if (query.DateTo.HasValue) items = items.Where(x => x.Date <= query.DateTo.Value);

        // --- ПОИСК по Title ---
        if (!string.IsNullOrWhiteSpace(query.Search))
            items = items.Where(x => x.Title.Contains(query.Search, StringComparison.OrdinalIgnoreCase));

        // --- СОРТИРОВКА (по title или по date, asc/desc) ---
        var desc = string.Equals(query.SortOrder, "desc", StringComparison.OrdinalIgnoreCase);
        items = query.SortBy?.ToLower() switch
        {
            "title" => desc ? items.OrderByDescending(x => x.Title) : items.OrderBy(x => x.Title),
            _       => desc ? items.OrderByDescending(x => x.Date) : items.OrderBy(x => x.Date),
        };

        var totalCount = items.Count();
        items = items.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize);
        var dtos = _mapper.Map<IEnumerable<EventListDto>>(items);

        return new PagedResult<EventListDto>
        {
            Items = dtos,
            PageNumber = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<EventResponseDto?> GetByIdAsync(Guid id)
    {
        var item = await _repository.GetByIdAsync(id);
        if (item == null) return null;
        return _mapper.Map<EventResponseDto>(item);
    }

    public async Task<EventResponseDto> CreateAsync(CreateEventDto dto)
    {
        await _createValidator.ValidateAndThrowAsync(dto);
        var entity = _mapper.Map<Event>(dto);
        var created = await _repository.CreateAsync(entity);
        return _mapper.Map<EventResponseDto>(created);
    }

    public async Task<EventResponseDto> UpdateAsync(Guid id, UpdateEventDto dto)
    {
        await _updateValidator.ValidateAndThrowAsync(dto);
        var entity = await _repository.GetByIdAsync(id);
        if (entity == null) throw new KeyNotFoundException();
        // порядок аргументов строго как в сигнатуре: title, type, date, dressCode
        entity.UpdateDetails(dto.Title, dto.Type, dto.Date, dto.DressCode);
        var updated = await _repository.UpdateAsync(entity);
        return _mapper.Map<EventResponseDto>(updated);
    }

    public async Task DeleteAsync(Guid id)
    {
        await _repository.DeleteAsync(id);
    }
}
