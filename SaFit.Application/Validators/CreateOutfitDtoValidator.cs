using FluentValidation;
using SaFit.Application.DTOs;

namespace SaFit.Application.Validators;

public class CreateOutfitDtoValidator : AbstractValidator<CreateOutfitDto>
{
    public CreateOutfitDtoValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Caption).MaximumLength(300);

        RuleFor(x => x.WardrobeItemIds).NotNull();
        // валидация коллекции: каждый id — не пустой Guid
        RuleForEach(x => x.WardrobeItemIds).NotEmpty();
    }
}
