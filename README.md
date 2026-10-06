# SaFit — бэкенд (Лабораторная работа №2)

Бэкенд мобильной соцсети SaFit: пользователь ведёт цифровой гардероб (фотографии вещей),
добавляет мероприятия и собирает образы. Лаба №2 — миграция с самописного TCP-сервера (Лаба №1)
на **ASP.NET Core Web API** с файловым хранилищем на JSON (база данных появится в Лабе №3).
Архитектура — **Clean Architecture**: сущности и интерфейсы репозиториев в `Domain`,
бизнес-логика и DTO в `Application`, файловые репозитории в `Infrastructure`, контроллеры и
конфигурация в `API`. Благодаря интерфейсам в `Domain` переход на EF Core в Лабе №3 сведётся
к новой реализации в `Infrastructure` и одной строке в DI.

Реализованы **четыре сущности** — `WardrobeItem` (вещь), `Event` (мероприятие), `User`
(пользователь) и `Outfit` (образ, связывает пользователя, вещи и мероприятие по ID) — насквозь
по всем слоям: потокобезопасный `FileStorageRepository<T>` (атомарная запись через временный
файл), специфичные репозитории, DTO + AutoMapper (с кастомным маппингом и вычисляемыми полями),
валидация FluentValidation (включая асинхронную проверку уникальности username и валидацию
коллекций), сервисы, RESTful-контроллеры с пагинацией, фильтрами, поиском, сортировкой, bulk и
бизнес-эндпоинтами. `GET /api/outfits/{id}` возвращает образ **вместе со связанными вещами**.
Ошибки валидации → `400`, отсутствие сущности → `404` (middleware). Документация — Swagger.
Тесты — xUnit + Moq + FluentAssertions, покрытие ~63%.

## Архитектура

```
SaFit.Domain/          — сущности (BaseEntity, WardrobeItem, Event, User, Outfit), интерфейсы репозиториев
SaFit.Application/     — DTO, AutoMapper, FluentValidation, сервисы, интерфейсы сервисов
SaFit.Infrastructure/  — FileStorageRepository<T> + специфичные репозитории (JSON)
SaFit.API/             — контроллеры, DI, Options, middleware, Swagger
SaFit.Tests/           — unit-тесты (репозитории, сервисы, валидаторы, доменная логика)
```

## Стек

ASP.NET Core 8.0 · AutoMapper · FluentValidation · Swashbuckle (Swagger) · xUnit · Moq · FluentAssertions

## Запуск

```bash
dotnet run --project SaFit.API
```
Swagger UI: `http://localhost:<port>/swagger`. Данные — в JSON в папке `data/`
(путь настраивается секцией `Storage` в `appsettings.json`, Options Pattern).
Примеры запросов — в `SaFit.API/SaFit.API.http`.

## Тесты

```bash
dotnet test
dotnet test --collect:"XPlat Code Coverage"
```

## Ресурсы API

`/api/wardrobeitems`, `/api/events`, `/api/users`, `/api/outfits` — полный CRUD с пагинацией
(`page`, `pageSize`, `sortBy`, `sortOrder`, `search`) и фильтрами на каждом ресурсе.
Дополнительно:

| Метод | Путь | Описание |
|-------|------|----------|
| POST/DELETE | `/api/wardrobeitems/bulk` | массовое создание/удаление с результатом по элементу |
| GET | `/api/wardrobeitems/by-user/{userId}` | вещи пользователя |
| GET | `/api/events?dateFrom=&dateTo=` | фильтр по диапазону дат |
| GET | `/api/events/upcoming` | предстоящие мероприятия (бизнес-логика `IsExpired`) |
| GET | `/api/outfits/{id}` | образ со связанными вещами (поле `items`) |

## Не реализовано (сознательно)

`PATCH` (JsonPatchDocument) и Unit of Work — вынесены за рамки; известно, что требуются, и как
добавить. Полноценная аутентификация — Лаба №4, база данных — Лаба №3.