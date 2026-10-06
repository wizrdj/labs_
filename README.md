# SaFit — бэкенд (Лабораторная работа №2)

Бэкенд мобильной соцсети SaFit: пользователь ведёт цифровой гардероб (фотографии вещей),
добавляет мероприятия, а приложение подбирает образ под событие. Лаба №2 — миграция
с самописного TCP-сервера (Лаба №1) на **ASP.NET Core Web API** с файловым хранилищем на JSON
(база данных появится в Лабе №3). Реализована по **Clean Architecture**: сущности и интерфейсы
репозиториев живут в `Domain`, бизнес-логика и DTO — в `Application`, файловые репозитории —
в `Infrastructure`, контроллеры и конфигурация — в `API`. Благодаря интерфейсам в `Domain`
переход на EF Core в Лабе №3 сведётся к новой реализации в `Infrastructure` и одной строке в DI.

Полностью проработаны две сущности — **WardrobeItem** (вещь гардероба) и **Event** (мероприятие) —
насквозь по всем слоям: потокобезопасный `FileStorageRepository<T>` (атомарная запись через
временный файл), специфичные репозитории, DTO + AutoMapper, валидация FluentValidation,
сервисы, RESTful-контроллеры с пагинацией, фильтрами, поиском, сортировкой (и bulk-операциями
для WardrobeItem). Валидация ошибок превращается в `400`, отсутствие сущности — в `404` через
middleware. Документация — Swagger. Тесты — xUnit + Moq + FluentAssertions, покрытие ~65%.

## Архитектура

```
SaFit.Domain/          — сущности (BaseEntity, WardrobeItem, Event), интерфейсы репозиториев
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
Swagger UI: `http://localhost:<port>/swagger`. Данные хранятся в JSON в папке `data/`
(путь настраивается через секцию `Storage` в `appsettings.json`, Options Pattern).
Примеры запросов — в `SaFit.API/SaFit.API.http`.

## Тесты

```bash
dotnet test
```
Покрытие:
```bash
dotnet test --collect:"XPlat Code Coverage"
```

## Основные эндпоинты

| Метод | Путь | Описание |
|-------|------|----------|
| GET | `/api/wardrobeitems` | список (page, pageSize, sortBy, sortOrder, search, category/season/formality) |
| GET | `/api/wardrobeitems/{id}` | вещь по id |
| POST | `/api/wardrobeitems` | создать |
| PUT | `/api/wardrobeitems/{id}` | обновить |
| DELETE | `/api/wardrobeitems/{id}` | удалить |
| POST/DELETE | `/api/wardrobeitems/bulk` | массовое создание/удаление |
| GET | `/api/events` | список (+ фильтр по диапазону дат `dateFrom`/`dateTo`) |
| GET/POST/PUT/DELETE | `/api/events[/{id}]` | CRUD мероприятий |

## Не реализовано (сознательно)

`PATCH` (JsonPatchDocument) и Unit of Work — вынесены за рамки; известно, что требуются,
и как добавить. База данных — Лаба №3.