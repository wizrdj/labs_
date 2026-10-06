using AutoMapper;
using FluentValidation;
using SaFit.Application.Common;
using SaFit.Application.DTOs;
using SaFit.Application.Interfaces;
using SaFit.Domain;

namespace SaFit.Application.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _repository;
    private readonly IMapper _mapper;
    private readonly IValidator<CreateUserDto> _createValidator;
    private readonly IValidator<UpdateUserDto> _updateValidator;

    public UserService(
        IUserRepository repository,
        IMapper mapper,
        IValidator<CreateUserDto> createValidator,
        IValidator<UpdateUserDto> updateValidator)
    {
        _repository = repository;
        _mapper = mapper;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<IEnumerable<UserListDto>> GetAllAsync()
    {
        var items = await _repository.GetAllAsync();
        return _mapper.Map<IEnumerable<UserListDto>>(items);
    }

    public async Task<PagedResult<UserListDto>> GetPagedAsync(UserQueryParameters query)
    {
        var items = (await _repository.GetAllAsync()).AsEnumerable();

        if (query.Category.HasValue) items = items.Where(x => x.Category == query.Category.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
            items = items.Where(x =>
                x.Username.Contains(query.Search, StringComparison.OrdinalIgnoreCase) ||
                x.Name.Contains(query.Search, StringComparison.OrdinalIgnoreCase));

        var desc = string.Equals(query.SortOrder, "desc", StringComparison.OrdinalIgnoreCase);
        items = query.SortBy?.ToLower() switch
        {
            "name"     => desc ? items.OrderByDescending(x => x.Name) : items.OrderBy(x => x.Name),
            _          => desc ? items.OrderByDescending(x => x.Username) : items.OrderBy(x => x.Username),
        };

        var totalCount = items.Count();
        items = items.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize);
        var dtos = _mapper.Map<IEnumerable<UserListDto>>(items);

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
        var item = await _repository.GetByIdAsync(id);
        if (item == null) return null;
        return _mapper.Map<UserResponseDto>(item);
    }

    public async Task<UserResponseDto> CreateAsync(CreateUserDto dto)
    {
        await _createValidator.ValidateAndThrowAsync(dto);
        var entity = _mapper.Map<User>(dto);
        var created = await _repository.CreateAsync(entity);
        return _mapper.Map<UserResponseDto>(created);
    }

    public async Task<UserResponseDto> UpdateAsync(Guid id, UpdateUserDto dto)
    {
        await _updateValidator.ValidateAndThrowAsync(dto);
        var entity = await _repository.GetByIdAsync(id);
        if (entity == null) throw new KeyNotFoundException();
        entity.UpdateDetails(dto.Name, dto.BirthDate, dto.Category);
        var updated = await _repository.UpdateAsync(entity);
        return _mapper.Map<UserResponseDto>(updated);
    }

    public async Task DeleteAsync(Guid id)
    {
        await _repository.DeleteAsync(id);
    }
}
