using System.Text;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using SaFit.API.Auth;
using SaFit.API.Authorization;
using SaFit.API.BackgroundServices;
using SaFit.Application.Common;
using SaFit.Application.Interfaces;
using SaFit.Application.Mapping;
using SaFit.Application.Services;
using SaFit.Application.Validators;
using SaFit.Domain;
using SaFit.Infrastructure.Auth;

namespace SaFit.API.Extensions;

// Группируем регистрации в DI по смыслу, чтобы Program.cs был чистым.
public static class ServiceCollectionExtensions
{
    private const string SwaggerDescription = "Бэкенд SaFit — цифровой гардероб. Лабораторная работа №5 (файлы: загрузка, streaming, превью) поверх №4 (JWT, роли, аудит).";

    // Сервисы приложения + AutoMapper. Работа с данными — через IAppDbContext (EF Core).
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IWardrobeItemService, WardrobeItemService>();
        services.AddScoped<IEventService, EventService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IOutfitService, OutfitService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddAutoMapper(cfg => cfg.AddMaps(typeof(WardrobeItemProfile).Assembly));
        return services;
    }

    // Валидаторы FluentValidation. Transient — лёгкие, создаём по требованию.
    public static IServiceCollection AddValidators(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<CreateWardrobeItemDtoValidator>(ServiceLifetime.Transient);
        return services;
    }

    // Аутентификация: JWT Bearer. Middleware читает заголовок Authorization: Bearer <token>,
    // проверяет подпись/issuer/audience/срок и кладёт claims в HttpContext.User.
    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<JwtOptions>(config.GetSection(JwtOptions.SectionName));
        var jwt = config.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
                  ?? throw new InvalidOperationException("Секция Jwt отсутствует в appsettings.json");

        services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Secret)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero   // по умолчанию 5 минут «прощения» — для лабы отключаем, чтобы expiry был честным
                };
            });

        // Инфраструктура auth
        services.AddHttpContextAccessor();
        services.AddScoped<CurrentUser>();
        services.AddScoped<ICurrentUser>(sp => sp.GetRequiredService<CurrentUser>());
        services.AddScoped<IRequestContext>(sp => sp.GetRequiredService<CurrentUser>());
        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IEmailSender, LogEmailSender>();

        // Журнал безопасности: очередь — singleton, писатель — фоновый сервис.
        services.AddSingleton<AuditQueue>();
        services.AddHostedService<AuditLogWriter>();

        return services;
    }

    // Авторизация: роли, claims, permissions из базы, custom requirements.
    public static IServiceCollection AddAppAuthorization(this IServiceCollection services)
    {
        services.AddScoped<IAuthorizationHandler, MinimumAgeHandler>();
        services.AddScoped<IAuthorizationHandler, PermissionHandler>();
        services.AddScoped<IAuthorizationHandler, ResourceOwnerHandler>();

        services.AddAuthorization(options =>
        {
            // 1–2. Role-based policies
            options.AddPolicy(Policies.RequireAdminRole, p => p.RequireRole(RoleNames.Admin));
            options.AddPolicy(Policies.RequireModeratorOrAdmin, p => p.RequireRole(RoleNames.Admin, RoleNames.Moderator));

            // 3–4. Claim-based policies
            options.AddPolicy(Policies.RequireEmailConfirmed, p => p.RequireClaim("EmailConfirmed", "True"));
            options.AddPolicy(Policies.RequirePremiumSubscription, p => p.RequireClaim("SubscriptionLevel", "Premium", "Enterprise"));

            // 5. Custom requirement: возраст
            options.AddPolicy(Policies.RequireMinimumAge, p => p.AddRequirements(new MinimumAgeRequirement(18)));

            // 6. Resource-based: владелец ресурса
            options.AddPolicy(Policies.ResourceOwner, p => p.AddRequirements(new ResourceOwnerRequirement()));

            // 7+. Permission-based Can{Action}{Entity} — право проверяется в базе
            options.AddPolicy(Policies.CanViewAuditLog,   p => p.AddRequirements(new PermissionRequirement(Permissions.CanViewAuditLog)));
            options.AddPolicy(Policies.CanManageUsers,    p => p.AddRequirements(new PermissionRequirement(Permissions.CanManageUsers)));
            options.AddPolicy(Policies.CanManageRoles,    p => p.AddRequirements(new PermissionRequirement(Permissions.CanManageRoles)));
            options.AddPolicy(Policies.CanViewStatistics, p => p.AddRequirements(new PermissionRequirement(Permissions.CanViewStatistics)));
            options.AddPolicy(Policies.CanModerateOutfits, p => p.AddRequirements(new PermissionRequirement(Permissions.CanModerateOutfits)));
        });

        return services;
    }

    // Лаба 5: файлы. Хранилище — локальный диск за IFileStorage (подмена на S3 — одна строка здесь).
    public static IServiceCollection AddFileServices(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<FileStorageOptions>(config.GetSection(FileStorageOptions.SectionName));
        services.AddSingleton<IFileStorage, SaFit.Infrastructure.Files.LocalFileStorage>();
        services.AddSingleton<IImageProcessor, SaFit.Infrastructure.Files.ImageSharpProcessor>();
        services.AddScoped<IFileService, FileService>();
        services.AddScoped<IGalleryService, GalleryService>();

        // multipart: до 110 MB на upload-multiple
        services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o => o.MultipartBodyLengthLimit = 110L * 1024 * 1024);
        return services;
    }

    // Swagger с кнопкой Authorize: Bearer-схема + глобальное требование токена.
    public static IServiceCollection AddSwaggerWithJwt(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.EnableAnnotations();
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "SaFit API",
                Version = "v1",
                Description = SwaggerDescription
            });

            var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
            var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
            if (File.Exists(xmlPath))
                options.IncludeXmlComments(xmlPath);

            // SecurityDefinition: как передавать токен
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Вставьте access-токен из /api/auth/login (без слова Bearer — Swagger добавит сам)."
            });

            // SecurityRequirement: токен нужен для всех операций (у [AllowAnonymous] он просто игнорируется)
            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                    },
                    Array.Empty<string>()
                }
            });
        });
        return services;
    }
}
