# SlotBook — бронювання робочих місць і переговорних

Навчальний проєкт з дисципліни «Хмарні обчислення» (КПІ, ФІОТ).
Автор: Ковтонюк Володимир Ігорович, ІТ-51мн.

Користувач обирає локацію (коворкінг/офіс), ресурс (стіл або переговорну) і вільний час;
адміністратор керує локаціями та ресурсами. Конфлікти бронювань (зокрема одночасні запити)
відсікає сама PostgreSQL через exclusion constraint.

## Розгорнутий застосунок (ЛР1)

- Застосунок: https://d8gd3fr3748kl.cloudfront.net
- API напряму (Elastic Beanstalk): http://slotbook-vk.eu-north-1.elasticbeanstalk.com
- Документація API: http://slotbook-vk.eu-north-1.elasticbeanstalk.com/scalar

## Структура репозиторію

```
backend/                       .NET 10 solution (SlotBook.slnx)
  src/SlotBook.Shared/         спільне: JWT-автентифікація, контракти між модулями, валідація
  src/Modules/
    SlotBook.Identity/         реєстрація, вхід, видача JWT (ASP.NET Core Identity)
    SlotBook.Catalog/          локації та ресурси
    SlotBook.Booking/          слоти, бронювання, перевірка конфліктів
    SlotBook.Notifications/    сповіщення з подій RabbitMQ
  src/Hosts/
    SlotBook.Monolith/         хост моноліту: підключає всі модулі в один процес
    SlotBook.*Service/         хости мікросервісів (по одному модулю)
    SlotBook.Gateway/          API gateway на YARP
frontend/                      React + TypeScript + Vite
deploy/lab1/                   скрипти та інструкція розгортання в AWS (ЛР1)
deploy/lab2/                   контейнери: інструкція, user data для EC2 (ЛР2)
compose.yaml                   моноліт у контейнерах (ЛР2)
compose.microservices.yaml     мікросервісна версія (ЛР3)
loadtest/                      сценарій навантажувального тесту k6 (ЛР3)
```

Бекенд побудований як **модульний моноліт**: кожен модуль — окрема бібліотека зі своїм
`DbContext`, своєю схемою в БД (`identity`, `catalog`, `booking`) і своїми endpoint-ами.
Модулі спілкуються лише через контракти (`ICatalogReader`), тому в ЛР3 їх можна буде
винести в окремі мікросервіси без переписування бізнес-логіки.

## Лабораторні роботи

| ЛР | Тема | Стан |
|----|------|------|
| 1 | Хмарний застосунок: моноліт + PostgreSQL, Elastic Beanstalk, RDS, S3 + CloudFront | розгорнуто |
| 2 | Контейнери: Docker, docker compose, RabbitMQ, EC2 ([інструкція](deploy/lab2/README.md)) | розгорнуто |
| 3 | Моноліт vs мікросервіси: YARP gateway, 4 сервіси, k6 ([інструкція](deploy/lab3/README.md)) | розгорнуто |
| 4 | Інфраструктура як код: Terraform ([інструкція](deploy/lab4/README.md)) | в роботі |

## Запуск у Docker (найпростіше)

```bash
cp .env.example .env
docker compose up -d --build
```

Застосунок: http://localhost:8080, документація API: http://localhost:8080/scalar,
RabbitMQ: http://localhost:15672. Деталі — [deploy/lab2/README.md](deploy/lab2/README.md).

## Локальний запуск без Docker

Потрібно: [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0), [Node.js 20+](https://nodejs.org/), PostgreSQL 14+.

**1. База даних.** Найпростіше — через Docker:

```bash
docker run -d --name slotbook-db -p 5432:5432 \
  -e POSTGRES_USER=slotbook -e POSTGRES_PASSWORD=slotbook -e POSTGRES_DB=slotbook postgres:17
```

Або створіть у встановленому PostgreSQL користувача `slotbook` / пароль `slotbook` і базу `slotbook`.

**2. API** (міграції та демо-дані застосовуються автоматично при старті):

```bash
cd backend
dotnet run --project src/Hosts/SlotBook.Monolith
```

API: http://localhost:5000, документація (Scalar): http://localhost:5000/scalar,
OpenAPI: http://localhost:5000/openapi/v1.json.
Адміністратор для розробки: `admin@slotbook.local` / `Admin12345` (див. `appsettings.Development.json`).

**3. Фронтенд:**

```bash
cd frontend
npm install
npm run dev
```

Відкрити http://localhost:5173. Запити на `/api` Vite проксує на `localhost:5000`.

## Основні endpoint-и

| Метод | Шлях | Доступ |
|-------|------|--------|
| POST | `/api/auth/register`, `/api/auth/login` | усі |
| GET | `/api/auth/me` | авторизовані |
| GET | `/api/locations`, `/api/locations/{id}`, `/api/resources/{id}` | усі |
| POST/PUT/DELETE | `/api/locations…`, `/api/resources…` | Admin |
| GET | `/api/resources/{id}/availability?date=yyyy-MM-dd` | усі |
| GET | `/api/bookings/my` | авторизовані |
| POST | `/api/bookings`, `/api/bookings/{id}/cancel` | авторизовані |
| GET | `/api/bookings` | Admin |
| GET | `/health` | усі |

## Конфігурація

Усі параметри — в `appsettings.json`, у хмарі перевизначаються змінними середовища
(`__` замість `:`):

| Змінна | Призначення |
|--------|-------------|
| `ConnectionStrings__Default` | рядок підключення до PostgreSQL |
| `Jwt__Key` | секрет підпису JWT, ≥ 32 символи |
| `Admin__Email`, `Admin__Password` | адміністратор, створюється при першому старті |
| `SeedDemoData` | `true` — додати демо-локації, якщо каталог порожній |
| `Cors__AllowedOrigins__0` | лише якщо фронтенд на іншому домені (у нашій схемі не потрібно) |
