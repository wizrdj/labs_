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
    private readonly IAppDbContext _context;
    private readonly IMapper _mapper;
    private readonly IValidator<CreateEventDto> _createValidator;
    private readonly IValidator<UpdateEventDto> _updateValidator;
    private readonly ICurrentUser _currentUser;

    public EventService(
        IAppDbContext context,
        IMapper mapper,
        IValidator<CreateEventDto> createValidator,
        IValidator<UpdateEventDto> updateValidator,
        ICurrentUser currentUser)
    {
        _context = context;
        _mapper = mapper;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _currentUser = currentUser;
    }

    private IQueryable<Event> Visible() =>
        _currentUser.IsModeratorOrAdmin
            ? _context.Events.AsNoTracking()
            : _context.Events.AsNoTracking().Where(x => x.UserId == _currentUser.Id);

    public async Task<IEnumerable<EventListDto>> GetAllAsync()
    {
        var items = await Visible().ToListAsync();
        return _mapper.Map<IEnumerable<EventListDto>>(items);
    }

    public async Task<IEnumerable<EventListDto>> GetUpcomingAsync()
    {
        var now = DateTime.UtcNow;
        var items = await Visible().Where(e => e.Date >= now).OrderBy(e => e.Date).ToListAsync();
        return _mapper.Map<IEnumerable<EventListDto>>(items);
    }

    public async Task<PagedResult<EventListDto>> GetPagedAsync(EventQueryParameters query)
    {
        var q = Visible();

        if (query.Type.HasValue) q = q.Where(x => x.Type == query.Type.Value);
        if (query.DateFrom.HasValue) q = q.Where(x => x.Date >= query.DateFrom.Value);
        if (query.DateTo.HasValue) q = q.Where(x => x.Date <= query.DateTo.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.ToLower();
            q = q.Where(x => x.Title.ToLower().Contains(search));
        }

        var desc = string.Equals(query.SortOrder, "desc", StringComparison.OrdinalIgnoreCase);
        q = query.SortBy?.ToLower() switch
        {
            "title" => desc ? q.OrderByDescending(x => x.Title) : q.OrderBy(x => x.Title),
            _       => desc ? q.OrderByDescending(x => x.Date) : q.OrderBy(x => x.Date),
        };

        var totalCount = await q.CountAsync();
        var pageItems = await q.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync();

        return new PagedResult<EventListDto>
        {
            Items = _mapper.Map<IEnumerable<EventListDto>>(pageItems),
            PageNumber = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<EventResponseDto?> GetByIdAsync(Guid id)
    {
        var item = await _context.Events.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return null;
        if (!_currentUser.CanAccess(item.UserId)) throw new ForbiddenAccessException("Чужое мероприятие недоступно.");
        return _mapper.Map<EventResponseDto>(item);
    }

    public async Task<EventResponseDto> CreateAsync(CreateEventDto dto)
    {
        await _createValidator.ValidateAndThrowAsync(dto);
        var entity = new Event(_currentUser.Id, dto.Title, dto.Type, dto.Date, dto.DressCode);
        _context.Events.Add(entity);
        await _context.SaveChangesAsync();
        return _mapper.Map<EventResponseDto>(entity);
    }

    public async Task<EventResponseDto> UpdateAsync(Guid id, UpdateEventDto dto)
    {
        await _updateValidator.ValidateAndThrowAsync(dto);
        var entity = await _context.Events.FindAsync(id);
        if (entity == null) throw new KeyNotFoundException();
        if (!_currentUser.CanAccess(entity.UserId)) throw new ForbiddenAccessException("Редактировать можно только свои мероприятия.");

        entity.UpdateDetails(dto.Title, dto.Type, dto.Date, dto.DressCode);
        await _context.SaveChangesAsync();
        return _mapper.Map<EventResponseDto>(entity);
    }

    public async Task DeleteAsync(Guid id)
    {
        var entity = await _context.Events.FindAsync(id);
        if (entity == null) throw new KeyNotFoundException();
        if (!_currentUser.CanAccess(entity.UserId)) throw new ForbiddenAccessException("Удалять можно только свои мероприятия.");

        _context.Events.Remove(entity);
        await _context.SaveChangesAsync();
    }
}
