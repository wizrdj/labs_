using AutoMapper;
using SaFit.Application.DTOs;
using SaFit.Domain;

namespace SaFit.Application.Mapping;

// Profile — базовый класс AutoMapper. Наследуемся от него, маппинги объявляем в конструкторе.
// Create-DTO → сущность больше не маппим: владельца берём из токена и создаём сущность явно в сервисе.
public class WardrobeItemProfile : Profile
{
    public WardrobeItemProfile()
    {
        CreateMap<WardrobeItem, WardrobeItemResponseDto>();
        CreateMap<WardrobeItem, WardrobeItemListDto>();
    }
}
