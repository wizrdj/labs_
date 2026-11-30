namespace SaFit.Application.Common;

// Исключения прикладного слоя. Middleware переводит их в HTTP-коды:
// ForbiddenAccessException → 403, AuthenticationException → 401, KeyNotFoundException → 404.
public class ForbiddenAccessException : Exception
{
    public ForbiddenAccessException(string message = "Доступ запрещён.") : base(message) { }
}

public class AuthenticationException : Exception
{
    public AuthenticationException(string message = "Неверные учётные данные.") : base(message) { }
}
