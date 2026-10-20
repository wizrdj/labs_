using SaFit.Application.Common;
using SaFit.Application.DTOs;

namespace SaFit.Application.Interfaces;

public interface IUserService
{
    Task<IEnumerable<UserListDto>> GetAllAsync();
    Task<PagedResult<UserListDto>> GetPagedAsync(UserQueryParameters query);
    Task<UserResponseDto?> GetByIdAsync(Guid id);
    Task<UserResponseDto> CreateAsync(CreateUserDto dto);
    Task<UserResponseDto> UpdateAsync(Guid id, UpdateUserDto dto);
    Task<List<CategoryCountDto>> GetStatsByCategoryAsync();
    Task<UserProfileDto?> GetProfileAsync(Guid id);
    Task<bool> ExistsByUsernameAsync(string username);
    Task<UserRolesDto?> GetWithRolesAsync(Guid id);
    Task SetRolesAsync(Guid userId, List<Guid> roleIds);

    Task DeleteAsync(Guid id);
}
