using AutoMapper;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SaFit.Application.Common;
using SaFit.Application.DTOs;
using SaFit.Application.Interfaces;
using SaFit.Domain;

namespace SaFit.Application.Services;

public class UserService : IUserService
{
    private readonly IAppDbContext _context;
    private readonly IMapper _mapper;
    private readonly IValidator<CreateUserDto> _createValidator;
    private readonly IValidator<UpdateUserDto> _updateValidator;
    private readonly IPasswordHasher _hasher;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditService _audit;

    public UserService(
        IAppDbContext context,
        IMapper mapper,
        IValidator<CreateUserDto> createValidator,
        IValidator<UpdateUserDto> updateValidator,
        IPasswordHasher hasher,
        ICurrentUser currentUser,
        IAuditService audit)
    {
        _context = context;
        _mapper = mapper;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _hasher = hasher;
        _currentUser = currentUser;
        _audit = audit;
    }

    public async Task<IEnumerable<UserListDto>> GetAllAsync()
    {
        var items = await _context.Users.AsNoTracking().ToListAsync();
        return _mapper.Map<IEnumerable<UserListDto>>(items);
    }

    public async Task<PagedResult<UserListDto>> GetPagedAsync(UserQueryParameters query)
    {
        var q = _context.Users.AsNoTracking();

        if (query.Category.HasValue) q = q.Where(x => x.Category == query.Category.Value);
        if (query.IsActive.HasValue) q = q.Where(x => x.IsActive == query.IsActive.Value);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.ToLower();
            q = q.Where(x => x.Username.ToLower().Contains(s)
                          || x.Email.ToLower().Contains(s)
                          || x.FirstName.ToLower().Contains(s)
                          || x.LastName.ToLower().Contains(s));
        }

        var desc = string.Equals(query.SortOrder, "desc", StringComparison.OrdinalIgnoreCase);
        q = query.SortBy?.ToLower() switch
        {
            "firstname" => desc ? q.OrderByDescending(x => x.FirstName) : q.OrderBy(x => x.FirstName),
            "lastname"  => desc ? q.OrderByDescending(x => x.LastName)  : q.OrderBy(x => x.LastName),
            _           => desc ? q.OrderByDescending(x => x.Username)  : q.OrderBy(x => x.Username),
        };

        var totalCount = await q.CountAsync();
        var pageItems = await q.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync();

        return new PagedResult<UserListDto>
        {
            Items = _mapper.Map<IEnumerable<UserListDto>>(pageItems),
            PageNumber = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<UserResponseDto?> GetByIdAsync(Guid id)
    {
        var user = await _context.Users
            .AsNoTracking()
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(x => x.Id == id);
        return user == null ? null : _mapper.Map<UserResponseDto>(user);
    }

    // Создание пользователя администратором: сразу активный и с подтверждённым email.
    public async Task<UserResponseDto> CreateAsync(CreateUserDto dto)
    {
        await _createValidator.ValidateAndThrowAsync(dto);

        var salt = _hasher.GenerateSalt();
        var user = new User(dto.Email.ToLower(), dto.Username, _hasher.Hash(dto.Password, salt), salt,
            dto.FirstName, dto.LastName, dto.DateOfBirth, dto.PhoneNumber, dto.Category);
        user.ConfirmEmailByAdmin();

        _context.Users.Add(user);
        _context.UserRoles.Add(new UserRole(user.Id, await GetRoleIdAsync(RoleNames.User), _currentUser.Id));
        await _context.SaveChangesAsync();

        await _audit.LogAsync(SecurityEventType.UserCreated, true, user.Id, user.Email, new { by = _currentUser.Id });
        return (await GetByIdAsync(user.Id))!;
    }

    public async Task<UserResponseDto> UpdateAsync(Guid id, UpdateUserDto dto)
    {
        await _updateValidator.ValidateAndThrowAsync(dto);

        // Профиль правит владелец или админ — иначе 403.
        if (!_currentUser.CanAccess(id)) throw new ForbiddenAccessException("Можно изменять только свой профиль.");

        var entity = await _context.Users.FindAsync(id);
        if (entity == null) throw new KeyNotFoundException();

        entity.UpdateProfile(dto.FirstName, dto.LastName, dto.DateOfBirth, dto.PhoneNumber, dto.Category);
        await _context.SaveChangesAsync();

        await _audit.LogAsync(SecurityEventType.UserUpdated, true, id, entity.Email);
        return (await GetByIdAsync(id))!;
    }

    // Soft delete: пользователь помечается удалённым, его сессии отзываются.
    public async Task DeleteAsync(Guid id)
    {
        var entity = await _context.Users.Include(u => u.Sessions).FirstOrDefaultAsync(u => u.Id == id);
        if (entity == null) throw new KeyNotFoundException();

        entity.SoftDelete();
        foreach (var s in entity.Sessions) s.Revoke();
        await _context.SaveChangesAsync();

        await _audit.LogAsync(SecurityEventType.UserDeleted, true, id, entity.Email, new { by = _currentUser.Id });
    }

    public async Task SetBlockedAsync(Guid id, bool blocked)
    {
        var entity = await _context.Users.Include(u => u.Sessions).FirstOrDefaultAsync(u => u.Id == id);
        if (entity == null) throw new KeyNotFoundException();

        if (blocked)
        {
            entity.Block();
            foreach (var s in entity.Sessions) s.Revoke();   // заблокированный выходит со всех устройств
        }
        else entity.Unblock();

        await _context.SaveChangesAsync();
        await _audit.LogAsync(blocked ? SecurityEventType.UserBlocked : SecurityEventType.UserUnblocked,
            true, id, entity.Email, new { by = _currentUser.Id });
    }

    public async Task<List<CategoryCountDto>> GetStatsByCategoryAsync()
    {
        return await _context.Users
            .AsNoTracking()
            .GroupBy(x => x.Category)
            .Select(g => new CategoryCountDto { Category = g.Key, Count = g.Count() })
            .ToListAsync();
    }

    public async Task<UserProfileDto?> GetProfileAsync(Guid id)
    {
        return await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new UserProfileDto
            {
                Id = u.Id,
                Username = u.Username,
                FirstName = u.FirstName,
                LastName = u.LastName,
                WardrobeItemsCount = u.WardrobeItems.Count,
                OutfitsCount = u.Outfits.Count,
                FollowersCount = u.Followers.Count,
                FollowingCount = u.Following.Count
            })
            .FirstOrDefaultAsync();
    }

    // AnyAsync транслируется в SQL EXISTS — строки не грузятся.
    public async Task<bool> ExistsByUsernameAsync(string username)
    {
        return await _context.Users.AsNoTracking().AnyAsync(u => u.Username == username);
    }

    // Пользователь с ролями через Include/ThenInclude (Users → UserRoles → Role).
    public async Task<UserRolesDto?> GetWithRolesAsync(Guid id)
    {
        var user = await _context.Users
            .AsNoTracking()
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (user == null) return null;

        return new UserRolesDto
        {
            Id = user.Id,
            Username = user.Username,
            Roles = user.UserRoles.Select(ur => ur.Role!.Name).ToList()
        };
    }

    // Явная транзакция: два SaveChanges (удалить старые роли + вставить новые) с бизнес-проверкой между ними.
    public async Task SetRolesAsync(Guid userId, List<Guid> roleIds)
    {
        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) throw new KeyNotFoundException("Пользователь не найден");

        await using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            var current = await _context.UserRoles.Where(x => x.UserId == userId).ToListAsync();
            var removed = current.Select(c => c.RoleId).Except(roleIds).ToList();
            var added = roleIds.Except(current.Select(c => c.RoleId)).ToList();

            _context.UserRoles.RemoveRange(current);
            await _context.SaveChangesAsync();            // первый SaveChanges

            foreach (var roleId in roleIds)
            {
                var exists = await _context.Roles.AnyAsync(r => r.Id == roleId);
                if (!exists) throw new KeyNotFoundException($"Роль {roleId} не найдена");
            }

            foreach (var roleId in roleIds)
                _context.UserRoles.Add(new UserRole(userId, roleId, _currentUser.IsAuthenticated ? _currentUser.Id : null));
            await _context.SaveChangesAsync();            // второй SaveChanges

            await tx.CommitAsync();

            foreach (var r in added)   await _audit.LogAsync(SecurityEventType.RoleAssigned, true, userId, user.Email, new { roleId = r, by = _currentUser.Id });
            foreach (var r in removed) await _audit.LogAsync(SecurityEventType.RoleRevoked,  true, userId, user.Email, new { roleId = r, by = _currentUser.Id });
        }
        catch
        {
            await tx.RollbackAsync();   // любая ошибка — откат ОБОИХ SaveChanges
            throw;
        }
    }

    private async Task<Guid> GetRoleIdAsync(string roleName)
    {
        var role = await _context.Roles.AsNoTracking().FirstOrDefaultAsync(r => r.Name == roleName);
        if (role == null) throw new InvalidOperationException($"Роль {roleName} отсутствует в seed.");
        return role.Id;
    }
}
