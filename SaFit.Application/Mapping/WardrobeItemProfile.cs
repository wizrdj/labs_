using AutoMapper;
using SaFit.Application.DTOs;
using SaFit.Domain;
  
namespace SaFit.Application.Mapping;
  
// Profile — базовый класс AutoMapper. Наследуемся от него, маппинги объявляем в конструкторе.
public class WardrobeItemProfile : Profile
{
    public WardrobeItemProfile()
    {
        // сущность -> полный DTO ответа (образец)
        CreateMap<WardrobeItem, WardrobeItemResponseDto>();
  
        CreateMap<WardrobeItem, WardrobeItemListDto>();
        CreateMap<CreateWardrobeItemDto, WardrobeItem>();
    }
}