# SaFit — бэкенд (Лабораторная работа №3)

Бэкенд мобильной соцсети SaFit: пользователь ведёт цифровой гардероб (фотографии вещей),
добавляет мероприятия и собирает образы. Лаба №3 — переход с файлового хранилища (Лаба №2)
на **PostgreSQL 16 + Entity Framework Core 8**: `DbContext`, конфигурация сущностей через
Fluent API, связи, миграции, специализированные LINQ-запросы и явная транзакция.

Архитектура — **Clean Architecture**. Ключевое решение Лабы №3 (по заданию): Generic Repository
и Unit of Work поверх EF Core **не вводятся** — `DbContext` сам и есть Unit of Work, `DbSet` —
репозиторий. Чтобы не нарушить направление зависимостей, в `Application` объявлен интерфейс
`IAppDbContext` (набор `DbSet<>` + `SaveChangesAsync` + `Database`), а его реализация
`AppDbContext` и конфигурации Fluent API живут в `Infrastructure`. `Domain` остаётся чистым.

## Схема данных (8 таблиц, все связи через Fluent API)

| Таблица | Роль | Связи |
|---|---|---|
| `Users` | пользователь | 1:M → WardrobeItems, Events, Outfits |
| `WardrobeItems` | вещь гардероба | M:1 → User (Cascade) |
| `Events` | мероприятие | M:1 → User (Cascade) |
| `Outfits` | образ | M:1 → User (Cascade), M:1 → Event (**SetNull**, опционально) |
| `OutfitItems` | **M2M** образ↔вещь | составной ключ `(OutfitId, WardrobeItemId)` + поле `Position` |
| `Roles` | роль | seed `HasData` (Admin, User) |
| `UserRoles` | **M2M** юзер↔роль | составной ключ `(UserId, RoleId)`, seed-назначение |
| `Follows` | **M2M** подписки юзер↔юзер | составной ключ `(FollowerId, FollowingId)`, оба FK **Restrict** |

- **one-to-many (4):** три `Cascade` (User → вещи/события/образы) + один `SetNull` (Event → Outfit, т.к. `EventId` nullable).
- **many-to-many (3):** `OutfitItem` (с доп. полем `Position`), `UserRole`, `Follow`.
- **`Follow`** ссылается на `Users` дважды (follower/following) — оба FK с `DeleteBehavior.Restrict`,
  иначе Postgres отклонит схему из-за множественных каскадных путей.
- **Seed** через `HasData()`: роли `Admin`/`User`, тестовый админ, его назначение на роль —
  с фиксированными `Id` и датами (требование детерминированности `HasData`).

## Миграции

EF Core Migrations. Папка `Migrations/` — в `SaFit.Infrastructure`. **Автоприменение при старте
в Development** (`db.Database.MigrateAsync()` в `Program.cs`) — на чистой базе само поднимает
схему и seed.

```bash
# из корня решения
dotnet ef migrations add <Name> --project SaFit.Infrastructure --startup-project SaFit.API
dotnet ef database update      --project SaFit.Infrastructure --startup-project SaFit.API
```

История миграций: `Initial` → `Relationships` → `OutfitItemManyToMany` → `RolesAndSeed` → `Follows`.

## Работа с данными (Задание 3)

`UserService` переведён на `IAppDbContext` целиком и демонстрирует требуемые техники:

- `AsNoTracking()` на всех чтениях;
- `Where` / `OrderBy` / пагинация с метаданными / поиск (`GetPagedAsync`);
- **`GroupBy` + `Count`** — статистика по категориям (`GetStatsByCategoryAsync`, один `GROUP BY` в SQL);
- **`Select`-проекция** счётчиков без загрузки коллекций и без N+1 (`GetProfileAsync`);
- **`Include` / `ThenInclude`** — загрузка ролей (`GetWithRolesAsync`);
- `AnyAsync` (SQL `EXISTS`) — проверка уникальности username.

## Транзакция (Задание 4)

`UserService.SetRolesAsync` — замена набора ролей пользователя: **два `SaveChangesAsync`**
(удаление старых связок + вставка новых) в явной транзакции (`BeginTransactionAsync`).
При бизнес-ошибке (передана несуществующая роль) — `RollbackAsync`: оба шага откатываются,
пользователь не остаётся без ролей. Проверено эндпоинтами и тестом.

## Архитектура

```
SaFit.Domain/          — сущности + join-сущности (OutfitItem, UserRole, Follow), доменная логика
SaFit.Application/     — IAppDbContext, DTO, AutoMapper, FluentValidation, сервисы
SaFit.Infrastructure/  — AppDbContext + Fluent-конфигурации (IEntityTypeConfiguration<T>) + миграции
SaFit.API/             — контроллеры, DI, middleware, Swagger, авто-миграции при старте
SaFit.Tests/           — xUnit + FluentAssertions; сервис-тесты на реальном AppDbContext (SQLite in-memory)
```

## Стек

ASP.NET Core 8.0 · PostgreSQL 16 · Entity Framework Core 8 (Npgsql) · AutoMapper · FluentValidation ·
Swashbuckle (Swagger) · xUnit · FluentAssertions

## Запуск

```bash
docker compose up -d                      # Postgres 16 (строка подключения — ConnectionStrings:Default)
dotnet run --project SaFit.API            # авто-миграции + seed на старте (Development)
```
Swagger UI: `http://localhost:<port>/swagger`. Чистое демо: `docker compose down -v && docker compose up -d`,
затем запуск API — схема и seed накатятся сами.

## Тесты

```bash
dotnet test
```
Сервис-тесты используют реальный `AppDbContext` на `Microsoft.EntityFrameworkCore.Sqlite`
(in-memory, соединение держится открытым) — ближе к Postgres, чем InMemory-провайдер: есть FK,
уникальные индексы и настоящие транзакции (на них проверяется откат `SetRolesAsync`).

## Состояние перехода на EF Core

`UserService` переведён на `IAppDbContext` полностью (показательный сервис Задания 3/4).
`Outfit`/`Event`/`WardrobeItem`-сервисы пока используют файловые репозитории Лабы №2 и
переводятся на контекст в следующей итерации; на этот период поле `Outfit.WardrobeItemIds`
(`uuid[]`) сосуществует с таблицей `OutfitItem`, которая его замещает. Схема БД (Задания 1–2),
специализированные запросы и транзакция (Задания 3–4) реализованы на EF Core.