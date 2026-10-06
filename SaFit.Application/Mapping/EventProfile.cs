using AutoMapper;
using SaFit.Application.DTOs;
using SaFit.Domain;

namespace SaFit.Application.Mapping;

public class EventProfile : Profile
{
    public EventProfile()
    {
        // IsExpired — метод сущности, автоматически не смаппится: задаём явно (custom member mapping).
        CreateMap<Event, EventResponseDto>()
            .ForMember(d => d.IsExpired, opt => opt.MapFrom(s => s.IsExpired()));

        CreateMap<Event, EventListDto>();
        CreateMap<CreateEventDto, Event>();
    }
}