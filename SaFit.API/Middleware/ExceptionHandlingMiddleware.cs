using System.Text.Json;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using SaFit.Application.Common;

namespace SaFit.API.Middleware;

// Единая точка обработки исключений: ловит их из сервисов и отдаёт корректный HTTP-код,
// вместо того чтобы каждый контроллер оборачивал всё в try/catch.
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;

    public ExceptionHandlingMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ValidationException ex) // от FluentValidation -> 400 Bad Request
        {
            var errors = ex.Errors.Any()
                ? ex.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }).ToList()
                : new[] { new { PropertyName = "", ErrorMessage = ex.Message } }.ToList();
            await WriteAsync(context, StatusCodes.Status400BadRequest, new { errors });
        }
        catch (AuthenticationException ex) // неверный пароль / недействительный refresh -> 401
        {
            await WriteAsync(context, StatusCodes.Status401Unauthorized, new { error = ex.Message });
        }
        catch (ForbiddenAccessException ex) // чужой ресурс -> 403
        {
            await WriteAsync(context, StatusCodes.Status403Forbidden, new { error = ex.Message });
        }
        catch (KeyNotFoundException ex) // сущность не найдена -> 404 Not Found
        {
            await WriteAsync(context, StatusCodes.Status404NotFound,
                new { error = string.IsNullOrEmpty(ex.Message) ? "Не найдено." : ex.Message });
        }
        catch (FileNotFoundException) // запись в базе есть, а файла на диске нет -> 404
        {
            await WriteAsync(context, StatusCodes.Status404NotFound, new { error = "Файл отсутствует в хранилище." });
        }
        catch (DbUpdateException) // нарушение уникального индекса/FK (напр. гонка по username) -> 409 Conflict
        {
            await WriteAsync(context, StatusCodes.Status409Conflict,
                new { error = "Конфликт: нарушено ограничение уникальности или ссылочной целостности." });
        }
    }

    private static async Task WriteAsync(HttpContext context, int status, object body)
    {
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(body));
    }
}
