using AutoMapper;
using SaFit.Application.DTOs;
using SaFit.Domain;

namespace SaFit.Application.Mapping;

public class UserProfile : Profile
{
    public UserProfile()
    {
        // Roles заполняет сервис (Include UserRoles → Role), AutoMapper их не знает.
        CreateMap<User, UserResponseDto>()
            .ForMember(d => d.Roles, opt => opt.MapFrom(s => s.UserRoles.Where(ur => ur.Role != null).Select(ur => ur.Role!.Name).ToList()));
        CreateMap<User, UserListDto>();
        CreateMap<SecurityAuditLog, AuditLogDto>();
    }
}
