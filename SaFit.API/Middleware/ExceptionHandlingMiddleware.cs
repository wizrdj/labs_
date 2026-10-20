using System.Text.Json;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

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
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            context.Response.ContentType = "application/json";
            var errors = ex.Errors.Select(e => new { e.PropertyName, e.ErrorMessage });
            await context.Response.WriteAsync(JsonSerializer.Serialize(new { errors }));
        }
        catch (KeyNotFoundException) // сущность не найдена -> 404 Not Found
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
        }
        catch (DbUpdateException) // нарушение уникального индекса/FK (напр. гонка по username) -> 409 Conflict
        {
            context.Response.StatusCode = StatusCodes.Status409Conflict;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(
                new { error = "Конфликт: нарушено ограничение уникальности или ссылочной целостности." }));
        }
    }
}