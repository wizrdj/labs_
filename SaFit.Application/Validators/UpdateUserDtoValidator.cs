using FluentValidation;
using SaFit.Application.DTOs;

namespace SaFit.Application.Validators;

public class UpdateUserDtoValidator : AbstractValidator<UpdateUserDto>
{
    public UpdateUserDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.BirthDate).LessThan(DateTime.UtcNow).WithMessage("Дата рождения должна быть в прошлом.");
        RuleFor(x => x.Category).IsInEnum();
    }
}