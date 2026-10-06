using FluentValidation;
using SaFit.Application.DTOs;
using SaFit.Domain;

namespace SaFit.Application.Validators;

public class CreateUserDtoValidator : AbstractValidator<CreateUserDto>
{
    // Репозиторий приходит через DI — для асинхронной проверки уникальности username.
    public CreateUserDtoValidator(IUserRepository repository)
    {
        RuleFor(x => x.Username)
            .NotEmpty()
            .Length(3, 30)
            .Matches("^[a-zA-Z0-9_]+$").WithMessage("Username: только латиница, цифры и '_'.")
            .MustAsync(async (username, ct) => !await repository.ExistsByUsernameAsync(username))
            .WithMessage("Username уже занят.");

        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.BirthDate).LessThan(DateTime.UtcNow).WithMessage("Дата рождения должна быть в прошлом.");
        RuleFor(x => x.Category).IsInEnum();
    }
}
