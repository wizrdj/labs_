using Microsoft.EntityFrameworkCore;
using SaFit.API.Extensions;
using SaFit.Application.Interfaces;
using SaFit.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// ---------- Инфраструктура ASP.NET ----------
builder.Services.AddControllers();
builder.Services.AddSwaggerWithJwt();

// CORS: конкретные origins из конфига, не AllowAnyOrigin.
var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(options => options.AddPolicy("Default", policy => policy
    .WithOrigins(origins)
    .WithMethods("GET", "POST", "PUT", "DELETE", "PATCH")
    .WithHeaders("Authorization", "Content-Type")
    .AllowCredentials()));

// ---------- База ----------
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

// ---------- Наши слои ----------
builder.Services.AddApplicationServices();
builder.Services.AddValidators();
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddAppAuthorization();
builder.Services.AddFileServices(builder.Configuration);

var app = builder.Build();

// Авто-применение миграций при старте — ТОЛЬКО в Development.
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

// Первым в пайплайне — ловит исключения из всего, что ниже
app.UseMiddleware<SaFit.API.Middleware.ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("Default");

// Порядок важен: сначала аутентификация (кто ты — из токена), потом авторизация (что тебе можно).
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// Для WebApplicationFactory в интеграционных тестах.
public partial class Program { }
