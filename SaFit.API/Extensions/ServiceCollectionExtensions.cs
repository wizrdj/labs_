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
    // Singleton — один экземпляр на всё приложение: его SemaphoreSlim должен быть общим,
    // чтобы замок синхронизировал запись между параллельными HTTP-запросами. Состояния-на-запрос у репозитория нет.
    public static IServiceCollection AddRepositories(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<StorageOptions>(config.GetSection(StorageOptions.SectionName));

        services.AddSingleton<IWardrobeItemRepository>(sp =>
        {
            // путь к файлу берём из Options, а не хардкодим
            var opts = sp.GetRequiredService<IOptions<StorageOptions>>().Value;
            var path = Path.Combine(opts.DataDirectory, "wardrobeitems.json");
            return new WardrobeItemRepository(path);
        });

        services.AddSingleton<IEventRepository>(sp =>
        {
            var opts = sp.GetRequiredService<IOptions<StorageOptions>>().Value;
            var path = Path.Combine(opts.DataDirectory, "events.json");
            return new EventRepository(path);
        });

        services.AddSingleton<IUserRepository>(sp =>
        {
            var opts = sp.GetRequiredService<IOptions<StorageOptions>>().Value;
            var path = Path.Combine(opts.DataDirectory, "users.json");
            return new UserRepository(path);
        });

        services.AddSingleton<IOutfitRepository>(sp =>
        {
            var opts = sp.GetRequiredService<IOptions<StorageOptions>>().Value;
            var path = Path.Combine(opts.DataDirectory, "outfits.json");
            return new OutfitRepository(path);
        });

        return services;
    }

    // Сервисы приложения + AutoMapper (сканирует сборку с профилями).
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
