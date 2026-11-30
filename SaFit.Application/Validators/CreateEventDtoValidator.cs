using FluentValidation;
using SaFit.Application.DTOs;

namespace SaFit.Application.Validators;

public class CreateEventDtoValidator : AbstractValidator<CreateEventDto>
{
    public CreateEventDtoValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.DressCode).MaximumLength(100);
        RuleFor(x => x.Date).GreaterThan(DateTime.UtcNow).WithMessage("Дата мероприятия должна быть в будущем.");
    }
}
