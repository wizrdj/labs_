using AutoMapper;
using SaFit.Application.DTOs;
using SaFit.Domain;

namespace SaFit.Application.Mapping;

public class OutfitProfile : Profile
{
    public OutfitProfile()
    {
        CreateMap<Outfit, OutfitResponseDto>()
            .ForMember(d => d.Items, opt => opt.Ignore())
            .ForMember(d => d.WardrobeItemIds, opt => opt.Ignore());
        CreateMap<Outfit, OutfitListDto>()
            .ForMember(d => d.ItemCount, opt => opt.MapFrom(s => s.Items.Count));
    }
}
