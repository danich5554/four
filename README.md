# SubscriptionService — ASP.NET Core Backend (Практическая работа)

## Что хочет преподаватель

Преподаватель требует пройти полный цикл тестирования backend-сервиса учёта подписок в соответствии с уточнённым ТЗ (TZ.docx):

1. **Самостоятельный обзор проекта** и беглая инспекция соответствия требованиям (FR-01…FR-08, NFR-01/02).
2. **Публикация** на сервере разработки (IIS Express) или полноценном IIS.
3. **Смоук-тесты** вручную (curl / Postman / файл .http).
4. **Юнит-тесты бизнес-логики** (NUnit) с целевым покрытием ≈80%+ по ветвям, 90%+ по операторам.
5. **Интеграционное тестирование** с использованием тестового веб-сервера и клиента (WebApplicationFactory, см. документацию Microsoft).
6. **Приёмочные тесты** на полноценном веб-сервере.
7. **Мутационное тестирование** (Stryker.NET) и при необходимости рефакторинг юнит-тестов.

Также нужна матрица покрытия требований тестовыми сценариями.

## Что сделано в этом решении

- Исправлен `appsettings.json` (добавлен Jwt:Key для запуска).
- Создан solution + тестовый проект на **NUnit**.
- Юнит-тесты для чистой бизнес-логики:
  - `AnalyticsService` (расчёт monthly/yearly expenses)
  - `PaymentScheduleService` (upcoming payments + границы)
  - `AuthService` (регистрация, валидация, JWT)
- Интеграционные тесты (WebApplicationFactory + попытка замены на InMemory).
- README и структура для сдачи.

Юнит-тесты бизнес-логики проходят. Интеграционные могут требовать дополнительной настройки замены DbContext (типичная проблема с двойной регистрацией провайдера SQLite + InMemory).

## Запуск приложения

```bash
cd SubscriptionService
dotnet run --urls "http://localhost:5026"
```

## Смоук-тесты (пример)

```bash
# Регистрация
curl -X POST http://localhost:5026/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"email":"user@test.com","password":"password123"}'

# Логин
curl -X POST http://localhost:5026/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"user@test.com","password":"password123"}'
# Скопировать token и использовать:
# Authorization: Bearer <token>
```

Или откройте `SubscriptionService/SubscriptionService.http` в Visual Studio / Rider / VS Code (REST Client).

## Запуск тестов

```bash
dotnet test
# С покрытием:
dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=cobertura /p:CoverletOutput=./coverage/
```

## Мутационное тестирование

```bash
dotnet tool install -g dotnet-stryker
cd SubscriptionService.Tests
dotnet stryker
```

## Соответствие ТЗ (краткий обзор)

| Требование | Статус | Комментарий |
|------------|--------|-------------|
| FR-01 Регистрация | ✅ | Email + пароль 8-128, unique, hash |
| FR-02 Авторизация | ✅ | JWT, 2 часа |
| FR-03 Создание подписки | ✅ | Валидации названия, цены, валюты RUB, периода |
| FR-04 Управление | ✅ | CRUD + status + запрет удаления с платежами |
| FR-05 Аналитика | ✅ | monthly / yearly для active |
| FR-06 Upcoming | ✅ | days 0-365, сортировка |
| FR-07 Платежи | ✅ | create + history |
| FR-08 Доступ | ✅ | [Authorize] + filter by userId |
| NFR-01 Хеши | ✅ | PasswordHasher |
| NFR-02 TTL токена | ✅ | 2 часа |

Технологии: C#, ASP.NET Core, SQLite, EF Core, JWT, NUnit — соответствуют разделу 4 ТЗ.
