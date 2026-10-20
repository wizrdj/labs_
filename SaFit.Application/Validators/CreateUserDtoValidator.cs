using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SaFit.Application.DTOs;
using SaFit.Application.Interfaces;

namespace SaFit.Application.Validators;

public class CreateUserDtoValidator : AbstractValidator<CreateUserDto>
{
    // Контекст приходит через DI — асинхронная проверка уникальности username ПРОТИВ БАЗЫ (не файла).
    public CreateUserDtoValidator(IAppDbContext context)
    {
        RuleFor(x => x.Username)
            .NotEmpty()
            .Length(3, 30)
            .Matches("^[a-zA-Z0-9_]+$").WithMessage("Username: только латиница, цифры и '_'.")
            .MustAsync(async (username, ct) => !await context.Users.AnyAsync(u => u.Username == username, ct))
            .WithMessage("Username уже занят.");

        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.BirthDate).LessThan(DateTime.UtcNow).WithMessage("Дата рождения должна быть в прошлом.");
        RuleFor(x => x.Category).IsInEnum();
    }
}
