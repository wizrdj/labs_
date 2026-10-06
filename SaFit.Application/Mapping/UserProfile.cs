using AutoMapper;
using SaFit.Application.DTOs;
using SaFit.Domain;

namespace SaFit.Application.Mapping;

public class UserProfile : Profile
{
    public UserProfile()
    {
        CreateMap<User, UserResponseDto>();
        CreateMap<User, UserListDto>();
        CreateMap<CreateUserDto, User>();
    }
}
