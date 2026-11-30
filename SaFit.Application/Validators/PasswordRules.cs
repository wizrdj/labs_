using FluentValidation;

namespace SaFit.Application.Validators;

// Правила пароля по заданию: 8+, верхний, нижний, цифра, спецсимвол. Один раз — чтобы
// register / reset / change использовали одно и то же.
public static class PasswordRules
{
    public static IRuleBuilderOptions<T, string> StrongPassword<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithMessage("Пароль обязателен.")
            .MinimumLength(8).WithMessage("Пароль: минимум 8 символов.")
            .Matches("[A-Z]").WithMessage("Пароль: нужна хотя бы одна заглавная буква.")
            .Matches("[a-z]").WithMessage("Пароль: нужна хотя бы одна строчная буква.")
            .Matches("[0-9]").WithMessage("Пароль: нужна хотя бы одна цифра.")
            .Matches("[^a-zA-Z0-9]").WithMessage("Пароль: нужен хотя бы один спецсимвол.");

    public const string UsernamePattern = "^[a-zA-Z0-9_]+$";
    public const string PhonePattern = @"^\+?[0-9]{10,15}$";

    public static bool IsAtLeast18(DateTime? dateOfBirth)
    {
        if (!dateOfBirth.HasValue) return true;
        var today = DateTime.UtcNow.Date;
        var age = today.Year - dateOfBirth.Value.Year;
        if (dateOfBirth.Value.Date > today.AddYears(-age)) age--;
        return age >= 18;
    }
}
