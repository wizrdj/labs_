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
        CreateMap<WardrobeItem, WardrobeItemResponseDto>()
            // PhotoFileSize/Type — из навигации PhotoFile, когда она загружена (Include); иначе null.
            .ForMember(d => d.PhotoFileSize, o => o.MapFrom(s => s.PhotoFile != null ? (long?)s.PhotoFile.Size : null))
            .ForMember(d => d.PhotoFileType, o => o.MapFrom(s =>
                s.PhotoFile != null ? (s.PhotoFile.ContentType.StartsWith("image/") ? "image" : "document") : null));
        CreateMap<WardrobeItem, WardrobeItemListDto>();
    }
}
