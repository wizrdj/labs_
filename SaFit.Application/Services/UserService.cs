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
    private readonly IMapper _mapper;
    private readonly IValidator<CreateUserDto> _createValidator;
    private readonly IValidator<UpdateUserDto> _updateValidator;
    private readonly IAppDbContext _context;

    public UserService(
        
        IMapper mapper,
        IValidator<CreateUserDto> createValidator,
        IValidator<UpdateUserDto> updateValidator,
        IAppDbContext context)
    {
        _mapper = mapper;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _context = context;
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
        if (!string.IsNullOrWhiteSpace(query.Search)) q = q.Where(x => x.Username.Contains(query.Search) || x.Name.Contains(query.Search));

        var desc = string.Equals(query.SortOrder, "desc", StringComparison.OrdinalIgnoreCase);
        q = query.SortBy?.ToLower() switch
        {
            "name"     => desc ? q.OrderByDescending(x => x.Name) : q.OrderBy(x => x.Name),
            _          => desc ? q.OrderByDescending(x => x.Username) : q.OrderBy(x => x.Username),
        };

        var totalCount = await q.CountAsync();
        var pageItems = await q.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync();
        var dtos = _mapper.Map<IEnumerable<UserListDto>>(pageItems);

        return new PagedResult<UserListDto>
        {
            Items = dtos,
            PageNumber = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<UserResponseDto?> GetByIdAsync(Guid id)
    {
        var item = await _context.Users
            .AsNoTracking()
            .Where(x => x.Id == id)
            .FirstOrDefaultAsync();
        if (item == null) return null;
        return _mapper.Map<UserResponseDto>(item);
    }

    public async Task<UserResponseDto> CreateAsync(CreateUserDto dto)
    {
        await _createValidator.ValidateAndThrowAsync(dto);
        var entity = _mapper.Map<User>(dto);
        _context.Users.Add(entity);
        await _context.SaveChangesAsync();
        return _mapper.Map<UserResponseDto>(entity);

    }

    public async Task<UserResponseDto> UpdateAsync(Guid id, UpdateUserDto dto)
    {
        await _updateValidator.ValidateAndThrowAsync(dto);
        var entity =  await _context.Users.FindAsync(id);
        if (entity == null) throw new KeyNotFoundException();
        entity.UpdateDetails(dto.Name, dto.BirthDate, dto.Category);
        await _context.SaveChangesAsync();
        return _mapper.Map<UserResponseDto>(entity);
    }

    public async Task DeleteAsync(Guid id)
    {
        var entity =  await _context.Users.FindAsync(id);
        if (entity == null) throw new KeyNotFoundException();
        _context.Users.Remove(entity);
        await _context.SaveChangesAsync();
    }
    
    public async Task<List<CategoryCountDto>> GetStatsByCategoryAsync()
    {
        return await _context.Users
            .AsNoTracking()
            .GroupBy(x => x.Category)
            .Select(g => new CategoryCountDto
            {
                Category = g.Key,              // ключ группы
                Count = g.Count()
            })  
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
            Name = u.Name,
            WardrobeItemsCount = u.WardrobeItems.Count,
            OutfitsCount = u.Outfits.Count,
            FollowersCount = u.Followers.Count,
            FollowingCount = u.Following.Count
        })  
        .FirstOrDefaultAsync();
    }

    // Проверка уникальности username: AnyAsync транслируется в SQL EXISTS — строки не грузятся.
    public async Task<bool> ExistsByUsernameAsync(string username)
    {
        return await _context.Users
            .AsNoTracking()
            .AnyAsync(u => u.Username == username);
    }
}
