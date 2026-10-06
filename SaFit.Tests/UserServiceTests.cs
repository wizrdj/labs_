using AutoMapper;
using FluentAssertions;
using Moq;
using SaFit.Application.DTOs;
using SaFit.Application.Services;
using SaFit.Application.Validators;
using SaFit.Domain;

namespace SaFit.Tests;

public class UserServiceTests
{
    private readonly Mock<IUserRepository> _repo = new();
    private readonly Mock<IMapper> _mapper = new();

    private UserService CreateSut() =>
        new UserService(
            _repo.Object,
            _mapper.Object,
            new CreateUserDtoValidator(_repo.Object), // валидатор берёт тот же мок репозитория
            new UpdateUserDtoValidator());

    private static CreateUserDto ValidDto() => new()
    {
        Username = "den",
        Name = "Денис",
        BirthDate = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        Category = UserCategory.All
    };

    [Fact]
    public async Task CreateAsync_valid_maps_saves_and_returns_dto()
    {
        _repo.Setup(r => r.ExistsByUsernameAsync(It.IsAny<string>())).ReturnsAsync(false);
        var dto = ValidDto();
        var entity = new User(dto.Username, dto.Name, dto.BirthDate, dto.Category);
        var response = new UserResponseDto { Id = entity.Id, Username = dto.Username };

        _mapper.Setup(m => m.Map<User>(dto)).Returns(entity);
        _repo.Setup(r => r.CreateAsync(entity)).ReturnsAsync(entity);
        _mapper.Setup(m => m.Map<UserResponseDto>(entity)).Returns(response);

        var result = await CreateSut().CreateAsync(dto);

        result.Should().BeSameAs(response);
        _repo.Verify(r => r.CreateAsync(entity), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_duplicate_username_throws_and_does_not_save()
    {
        _repo.Setup(r => r.ExistsByUsernameAsync("den")).ReturnsAsync(true); // занято

        var act = async () => await CreateSut().CreateAsync(ValidDto());

        await act.Should().ThrowAsync<FluentValidation.ValidationException>();
        _repo.Verify(r => r.CreateAsync(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task GetByIdAsync_missing_returns_null()
    {
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((User?)null);

        (await CreateSut().GetByIdAsync(Guid.NewGuid())).Should().BeNull();
    }

    [Fact]
    public async Task UpdateAsync_missing_throws()
    {
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((User?)null);
        var dto = new UpdateUserDto
        {
            Name = "Новый",
            BirthDate = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            Category = UserCategory.All
        };

        var act = async () => await CreateSut().UpdateAsync(Guid.NewGuid(), dto);

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task GetPagedAsync_reports_total_and_filters_by_category()
    {
        var all = new List<User>
        {
            new("a", "A", new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc), UserCategory.Male),
            new("b", "B", new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc), UserCategory.Female),
            new("c", "C", new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc), UserCategory.Male),
        };
        _repo.Setup(r => r.GetAllAsync()).ReturnsAsync(all);
        _mapper.Setup(m => m.Map<IEnumerable<UserListDto>>(It.IsAny<IEnumerable<User>>()))
               .Returns((IEnumerable<User> src) => src.Select(u => new UserListDto { Id = u.Id }).ToList());

        var page = await CreateSut().GetPagedAsync(new UserQueryParameters { Category = UserCategory.Male });

        page.TotalCount.Should().Be(2); // только Male
    }
}