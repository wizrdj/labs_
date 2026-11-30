using FluentValidation;
using SaFit.Application.DTOs;

namespace SaFit.Application.Validators;

// AbstractValidator<T> — базовый класс FluentValidation. Правила объявляем в конструкторе.
public class CreateWardrobeItemDtoValidator : AbstractValidator<CreateWardrobeItemDto>
{
    public CreateWardrobeItemDtoValidator()
    {
        RuleFor(x => x.PhotoUrl).NotEmpty().MaximumLength(500);
        RuleFor(x => x.Color).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Category).IsInEnum();
        RuleFor(x => x.Season).IsInEnum();
        RuleFor(x => x.Formality).IsInEnum();
    }
}
