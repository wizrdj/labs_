using AutoMapper;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SaFit.Application.Common;
using SaFit.Application.DTOs;
using SaFit.Application.Interfaces;
using SaFit.Domain;

namespace SaFit.Application.Services;

public class EventService : IEventService
{
    private readonly IMapper _mapper;
    private readonly IValidator<CreateEventDto> _createValidator;
    private readonly IValidator<UpdateEventDto> _updateValidator;
    private readonly IAppDbContext _context;

    public EventService(
        IAppDbContext context,
        IMapper mapper,
        IValidator<CreateEventDto> createValidator,
        IValidator<UpdateEventDto> updateValidator)
    {
        _context = context;
        _mapper = mapper;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<IEnumerable<EventListDto>> GetAllAsync()
    {
        var items = await _context.Events.AsNoTracking().ToListAsync();
        return _mapper.Map<IEnumerable<EventListDto>>(items);
    }

    public async Task<IEnumerable<EventListDto>> GetUpcomingAsync()
    {
        var now = DateTime.UtcNow;
        var items = await _context.Events.AsNoTracking().Where(e => e.Date >= now).ToListAsync();
        return _mapper.Map<IEnumerable<EventListDto>>(items);
    }

    public async Task<PagedResult<EventListDto>> GetPagedAsync(EventQueryParameters query)
    {
        var q = _context.Events.AsNoTracking();

        // --- ФИЛЬТРЫ ---
        if (query.Type.HasValue) q = q.Where(x => x.Type == query.Type.Value);
        if (query.DateFrom.HasValue) q = q.Where(x => x.Date >= query.DateFrom.Value);
        if (query.DateTo.HasValue) q = q.Where(x => x.Date <= query.DateTo.Value);

        // --- ПОИСК по Title (без регистра, провайдеро-независимо) ---
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.ToLower();
            q = q.Where(x => x.Title.ToLower().Contains(search));
        }

        // --- СОРТИРОВКА (по title или по date, asc/desc) ---
        var desc = string.Equals(query.SortOrder, "desc", StringComparison.OrdinalIgnoreCase);
        q = query.SortBy?.ToLower() switch
        {
            "title" => desc ? q.OrderByDescending(x => x.Title) : q.OrderBy(x => x.Title),
            _       => desc ? q.OrderByDescending(x => x.Date) : q.OrderBy(x => x.Date),
        };

        var totalCount = await q.CountAsync();
        var pageItems = await q
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();
        var dtos = _mapper.Map<IEnumerable<EventListDto>>(pageItems);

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
        var item = await _context.Events
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return null;
        return _mapper.Map<EventResponseDto>(item);
    }

    public async Task<EventResponseDto> CreateAsync(CreateEventDto dto)
    {
        await _createValidator.ValidateAndThrowAsync(dto);
        var entity = _mapper.Map<Event>(dto);
        _context.Events.Add(entity);
        await _context.SaveChangesAsync();
        return _mapper.Map<EventResponseDto>(entity);
    }

    public async Task<EventResponseDto> UpdateAsync(Guid id, UpdateEventDto dto)
    {
        await _updateValidator.ValidateAndThrowAsync(dto);
        var entity = await _context.Events.FindAsync(id);
        if (entity == null) throw new KeyNotFoundException();
        // порядок аргументов строго как в сигнатуре: title, type, date, dressCode
        entity.UpdateDetails(dto.Title, dto.Type, dto.Date, dto.DressCode);
        await _context.SaveChangesAsync();
        return _mapper.Map<EventResponseDto>(entity);
    }

    public async Task DeleteAsync(Guid id)
    {
        var entity = await _context.Events.FindAsync(id);
        if (entity == null) throw new KeyNotFoundException();
        _context.Events.Remove(entity);
        await _context.SaveChangesAsync();    
    }
}
