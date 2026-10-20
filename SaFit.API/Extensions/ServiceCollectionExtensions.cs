using FluentValidation;
using SaFit.Application.Interfaces;
using SaFit.Application.Mapping;
using SaFit.Application.Services;
using SaFit.Application.Validators;

namespace SaFit.API.Extensions;

// Группируем регистрации в DI по смыслу, чтобы Program.cs был чистым.
public static class ServiceCollectionExtensions
{
    // Сервисы приложения + AutoMapper (сканирует сборку с профилями).
    // Работа с данными — через IAppDbContext (EF Core), отдельных репозиториев нет:
    // DbContext сам Unit of Work, DbSet — репозиторий (Лаба 3).
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IWardrobeItemService, WardrobeItemService>();
        services.AddScoped<IEventService, EventService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IOutfitService, OutfitService>();
        services.AddAutoMapper(cfg => cfg.AddMaps(typeof(WardrobeItemProfile).Assembly));
        return services;
    }

    // Валидаторы FluentValidation. Transient — лёгкие, создаём по требованию.
    public static IServiceCollection AddValidators(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<CreateWardrobeItemDtoValidator>(ServiceLifetime.Transient);
        return services;
    }
}
