using FluentValidation;
using SaFit.Application.DTOs;

namespace SaFit.Application.Validators;

public class UpdateOutfitDtoValidator : AbstractValidator<UpdateOutfitDto>
{
    public UpdateOutfitDtoValidator()
    {
        RuleFor(x => x.Caption).MaximumLength(300);
        RuleFor(x => x.WardrobeItemIds).NotNull();
        RuleForEach(x => x.WardrobeItemIds).NotEmpty();
    }
}
