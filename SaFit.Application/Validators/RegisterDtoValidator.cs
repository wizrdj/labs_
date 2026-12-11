using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SaFit.Application.DTOs;
using SaFit.Application.Interfaces;

namespace SaFit.Application.Validators;

public class RegisterDtoValidator : AbstractValidator<RegisterDto>
{
    public RegisterDtoValidator(IAppDbContext db)
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(200)
            .MustAsync(async (email, ct) => !await db.Users.IgnoreQueryFilters().AnyAsync(u => u.Email.ToLower() == email.Trim().ToLower(), ct))
            .WithMessage("Email уже зарегистрирован.");

        RuleFor(x => x.Username)
            .NotEmpty()
            .Length(3, 50)
            .Matches(PasswordRules.UsernamePattern).WithMessage("Username: только латиница, цифры и '_'.")
            .MustAsync(async (username, ct) => !await db.Users.IgnoreQueryFilters().AnyAsync(u => u.Username == username, ct))
            .WithMessage("Username уже занят.");

        RuleFor(x => x.Password).StrongPassword();
        RuleFor(x => x.ConfirmPassword).Equal(x => x.Password).WithMessage("Пароли не совпадают.");

        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);

        RuleFor(x => x.DateOfBirth)
            .LessThan(DateTime.UtcNow).WithMessage("Дата рождения не может быть в будущем.")
            .Must(PasswordRules.IsAtLeast18).WithMessage("Регистрация только с 18 лет.")
            .When(x => x.DateOfBirth.HasValue);

        RuleFor(x => x.PhoneNumber)
            .Matches(PasswordRules.PhonePattern).WithMessage("Телефон: от 10 до 15 цифр, можно с '+'.")
            .When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber));
    }
}

public class LoginDtoValidator : AbstractValidator<LoginDto>
{
    public LoginDtoValidator()
    {
        RuleFor(x => x.EmailOrUsername).NotEmpty();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public class ResetPasswordDtoValidator : AbstractValidator<ResetPasswordDto>
{
    public ResetPasswordDtoValidator()
    {
        RuleFor(x => x.Token).NotEmpty();
        RuleFor(x => x.NewPassword).StrongPassword();
        RuleFor(x => x.ConfirmNewPassword).Equal(x => x.NewPassword).WithMessage("Пароли не совпадают.");
    }
}

public class ChangePasswordDtoValidator : AbstractValidator<ChangePasswordDto>
{
    public ChangePasswordDtoValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty();
        RuleFor(x => x.NewPassword).StrongPassword()
            .NotEqual(x => x.CurrentPassword).WithMessage("Новый пароль должен отличаться от текущего.");
        RuleFor(x => x.ConfirmNewPassword).Equal(x => x.NewPassword).WithMessage("Пароли не совпадают.");
    }
}

public class ForgotPasswordDtoValidator : AbstractValidator<ForgotPasswordDto>
{
    public ForgotPasswordDtoValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
    }
}
