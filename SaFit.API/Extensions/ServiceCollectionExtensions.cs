using FluentValidation;
using Microsoft.Extensions.Options;
using SaFit.API.Configuration;
using SaFit.Application.Interfaces;
using SaFit.Application.Mapping;
using SaFit.Application.Services;
using SaFit.Application.Validators;
using SaFit.Domain;
using SaFit.Infrastructure;

namespace SaFit.API.Extensions;

// Группируем регистрации в DI по смыслу, чтобы Program.cs был чистым.
public static class ServiceCollectionExtensions
{
    // Репозитории + Options с путём к хранилищу.
    // Scoped — один экземпляр репозитория на HTTP-запрос.
    public static IServiceCollection AddRepositories(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<StorageOptions>(config.GetSection(StorageOptions.SectionName));

        services.AddScoped<IWardrobeItemRepository>(sp =>
        {
            // путь к файлу берём из Options, а не хардкодим
            var opts = sp.GetRequiredService<IOptions<StorageOptions>>().Value;
            var path = Path.Combine(opts.DataDirectory, "wardrobeitems.json");
            return new WardrobeItemRepository(path);
        });

        services.AddScoped<IEventRepository>(sp =>
        {
            var opts = sp.GetRequiredService<IOptions<StorageOptions>>().Value;
            var path = Path.Combine(opts.DataDirectory, "events.json");
            return new EventRepository(path);
        });

        return services;
    }

    // Сервисы приложения + AutoMapper (сканирует сборку с профилями).
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IWardrobeItemService, WardrobeItemService>();
        services.AddScoped<IEventService, EventService>();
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
