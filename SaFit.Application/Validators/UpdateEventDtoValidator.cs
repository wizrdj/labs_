using FluentValidation;
using SaFit.Application.DTOs;

namespace SaFit.Application.Validators;

// AbstractValidator<T> — базовый класс FluentValidation. Правила объявляем в конструкторе.
public class UpdateEventDtoValidator : AbstractValidator<UpdateEventDto>
{
    public UpdateEventDtoValidator()
    {
        RuleFor(x =>x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x=>x.Type).IsInEnum();
        RuleFor(x=>x.DressCode).MaximumLength(100);
        RuleFor(x=>x.Date).GreaterThan(DateTime.UtcNow);
    }
}