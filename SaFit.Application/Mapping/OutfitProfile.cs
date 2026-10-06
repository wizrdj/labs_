using AutoMapper;
using SaFit.Application.DTOs;
using SaFit.Domain;

namespace SaFit.Application.Mapping;

public class OutfitProfile : Profile
{
    public OutfitProfile()
    {
        // Items заполняет сервис (связанные данные из другого репозитория) — здесь игнорируем.
        CreateMap<Outfit, OutfitResponseDto>()
            .ForMember(d => d.Items, opt => opt.Ignore());

        // ItemCount — вычисляем из длины списка id.
        CreateMap<Outfit, OutfitListDto>()
            .ForMember(d => d.ItemCount, opt => opt.MapFrom(s => s.WardrobeItemIds.Count));

        CreateMap<CreateOutfitDto, Outfit>();
    }
}
