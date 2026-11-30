using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SaFit.Application.DTOs;
using SaFit.Application.Interfaces;

namespace SaFit.Application.Validators;

// Создание пользователя админом. Те же правила, что при регистрации.
public class CreateUserDtoValidator : AbstractValidator<CreateUserDto>
{
    public CreateUserDtoValidator(IAppDbContext db)
    {
        RuleFor(x => x.Email)
            .NotEmpty().EmailAddress().MaximumLength(200)
            .MustAsync(async (email, ct) => !await db.Users.IgnoreQueryFilters().AnyAsync(u => u.Email == email.ToLower(), ct))
            .WithMessage("Email уже зарегистрирован.");

        RuleFor(x => x.Username)
            .NotEmpty()
            .Length(3, 50)
            .Matches(PasswordRules.UsernamePattern).WithMessage("Username: только латиница, цифры и '_'.")
            .MustAsync(async (username, ct) => !await db.Users.IgnoreQueryFilters().AnyAsync(u => u.Username == username, ct))
            .WithMessage("Username уже занят.");

        RuleFor(x => x.Password).StrongPassword();
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.DateOfBirth).LessThan(DateTime.UtcNow).When(x => x.DateOfBirth.HasValue)
            .WithMessage("Дата рождения должна быть в прошлом.");
        RuleFor(x => x.Category).IsInEnum();
    }
}
