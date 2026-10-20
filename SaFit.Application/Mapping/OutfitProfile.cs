using AutoMapper;
using SaFit.Application.DTOs;
using SaFit.Domain;

namespace SaFit.Application.Mapping;

public class OutfitProfile : Profile
{
    public OutfitProfile()
    {
        CreateMap<Outfit, OutfitResponseDto>()
            .ForMember(d => d.Items, opt => opt.Ignore());

        CreateMap<CreateOutfitDto, Outfit>();
    }
}
