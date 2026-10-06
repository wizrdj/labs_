using SaFit.Application.Common;
using SaFit.Application.DTOs;

namespace SaFit.Application.Interfaces;

public interface IEventService
{
    Task<IEnumerable<EventListDto>> GetAllAsync();
    Task<IEnumerable<EventListDto>> GetUpcomingAsync();
    Task<PagedResult<EventListDto>> GetPagedAsync(EventQueryParameters query);
    Task<EventResponseDto?> GetByIdAsync(Guid id);
    Task<EventResponseDto> CreateAsync(CreateEventDto dto);
    Task<EventResponseDto> UpdateAsync(Guid id, UpdateEventDto dto);
    Task DeleteAsync(Guid id);
}