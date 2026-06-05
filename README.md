# Система онлайн-регистрации на мероприятия

Учебный проект на .NET 10: ASP.NET Core Web API (`Server`) + Blazor WebAssembly (`UNClient`).
PostgreSQL в качестве СУБД, аутентификация на JWT.

## Статус

- [x] Backend: модели, EF Core, миграции
- [x] Backend: аутентификация (JWT) и авторизация по ролям
- [x] Backend: CRUD мероприятий
- [x] Backend: регистрация участников + лист ожидания
- [x] Frontend (Blazor WASM): вход/регистрация, список и детали мероприятий, мои билеты, панель организатора

## Архитектура backend

```
Server/
  Models/          Сущности: User, Event, Registration (+ enum-ы ролей и статусов)
  Data/            AppDbContext + EF Core миграции
  Dtos/            Контракты API (request/response records)
  Services/        PasswordHasher (PBKDF2), TokenService (JWT), хелперы
  Controllers/     AuthController, EventsController, RegistrationsController
```

### Модель данных

- `Users` — пользователи (email уникален, пароль хранится как PBKDF2-хэш + соль).
- `Events` — мероприятия, у каждого есть организатор (FK на `Users`).
- `Registrations` — заявки, уникальны по паре (`UserId`, `EventId`).

Связи: `Users` 1—∞ `Registrations`, `Events` 1—∞ `Registrations`, `Users` 1—∞ `Events` (как организатор).

### Роли

| Роль | Значение | Права |
|------|----------|-------|
| Participant | 0 | просмотр мероприятий, регистрация, свои билеты |
| Organizer | 1 | + создание/редактирование своих мероприятий, список участников |
| Admin | 2 | полный доступ ко всем мероприятиям |

## Запуск

### 1. PostgreSQL

Проект рассчитан на локально установленный PostgreSQL. Создайте БД:

```sql
CREATE DATABASE eventreg;
```

### 2. Конфигурация

Замените плейсхолдеры. Секреты лучше не хранить в `appsettings.json` — используйте User Secrets:

```bash
cd Server
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=eventreg;Username=ВАШ_ЮЗЕР;Password=ВАШ_ПАРОЛЬ"
dotnet user-secrets set "Jwt:Key" "длинный-случайный-секрет-минимум-32-символа"
```

### 3. Применить миграции

```bash
cd Server
dotnet ef database update
```

### 4. Запустить API

```bash
dotnet run
```

OpenAPI-документ (Development): `GET /openapi/v1.json`.
Готовые запросы для проверки — в файле `Server/Server.http`.

### 5. Запустить Blazor-клиент

В отдельном терминале:

```bash
cd UNClient
dotnet run
```

Клиент берёт адрес API из `UNClient/wwwroot/appsettings.json` (`ApiBaseUrl`,
по умолчанию `https://localhost:7234`). CORS на сервере настроен на адреса клиента
(`https://localhost:7274`, `http://localhost:5271`).

Если браузер блокирует обращение к API из-за dev-сертификата, доверьте его:

```bash
dotnet dev-certs https --trust
```

## Frontend (Blazor WebAssembly)

```
UNClient/
  Models/ApiModels.cs       DTO/enum-ы, зеркало контрактов сервера
  Services/                 ApiClient, JwtAuthStateProvider, LocalStorageService
  Pages/                    Login, Register, Events, EventDetails, MyTickets,
                            Organizer, EventEditor, Participants
```

- Токен JWT хранится в `localStorage`, состояние входа — через `AuthenticationStateProvider`.
- Доступ к страницам разграничен атрибутами `[Authorize]` / `[Authorize(Roles = "...")]`
  и `AuthorizeView` в меню.

## Эндпоинты

| Метод | Путь | Доступ |
|-------|------|--------|
| POST | `/api/auth/register` | анонимно |
| POST | `/api/auth/login` | анонимно |
| GET | `/api/auth/me` | авторизован |
| GET | `/api/events` | анонимно (есть `?search=`) |
| GET | `/api/events/{id}` | анонимно |
| POST | `/api/events` | Organizer, Admin |
| PUT | `/api/events/{id}` | владелец / Admin |
| DELETE | `/api/events/{id}` | владелец / Admin |
| GET | `/api/events/{id}/participants` | владелец / Admin |
| POST | `/api/events/{eventId}/registrations` | авторизован |
| GET | `/api/registrations/me` | авторизован |
| DELETE | `/api/registrations/{id}` | владелец заявки |

## Логика мест

- `Capacity = 0` — без ограничения по местам.
- При регистрации, если подтверждённых заявок меньше `Capacity`, статус `Confirmed`, иначе `Waitlisted`.
- При отмене подтверждённой заявки первый из листа ожидания автоматически переводится в `Confirmed`.

## Замечания по безопасности (учебный проект)

- Это черновик — перед продакшеном проведите ревью, тесты и нагрузочную проверку.
- JWT-ключ и строку подключения держите в секретах, а не в репозитории.
- Проверка вместимости не защищена от гонок под высокой нагрузкой (нет блокировки строки/транзакции с уровнем изоляции). Для продакшена добавьте транзакцию `Serializable` или `SELECT ... FOR UPDATE`.
- Не предусмотрены: подтверждение email, refresh-токены, rate limiting, аудит — при необходимости добавляются отдельно.
```
