# ЛР3 — моноліт і мікросервіси

Той самий застосунок SlotBook існує у двох варіантах, зібраних з тих самих модулів:

| | Моноліт | Мікросервіси |
|---|---|---|
| Compose-файл | `compose.yaml` | `compose.microservices.yaml` |
| Адреса | http://localhost:8080 | http://localhost:8081 |
| RabbitMQ UI | http://localhost:15672 | http://localhost:15673 |
| .NET-процеси | 1 (`SlotBook.Monolith`) | 5 (gateway, identity, catalog, booking, notifications) |
| Бази даних | одна БД `slotbook`, схеми модулів | окрема БД на кожен сервіс |

```
                                   ┌─▶ identity       ── БД identity
 браузер ─▶ web (nginx) ─▶ gateway ├─▶ catalog        ── БД catalog
                           (YARP)  ├─▶ booking ──HTTP──▶ catalog
                                   │      │           ── БД booking
                                   │      └─ події ─▶ RabbitMQ ─▶ notifications ── БД notifications
                                   └─▶ notifications
```

- **Gateway (YARP)** розподіляє запити за шляхом: `/api/auth` → identity, `/api/locations`, `/api/resources` → catalog,
  `/api/resources/{id}/availability`, `/api/bookings` → booking, `/api/notifications` → notifications.
- **booking → catalog**: у моноліті дані про ресурс беруться викликом методу, у мікросервісах — HTTP-запитом
  `GET /internal/resources/{id}` з політиками повторів і тайм-аутів (`Microsoft.Extensions.Http.Resilience`).
- **notifications** отримує події `booking.created` / `booking.cancelled` з RabbitMQ і зберігає сповіщення
  (сторінка «Сповіщення» у фронтенді). Повторна доставка того самого повідомлення ігнорується за `MessageId`.
- **Один Dockerfile** (`backend/Dockerfile`) з окремим target для кожного сервісу.

## Запуск

```powershell
cd D:\Study\cloud\slotbook
docker compose up -d --build                                   # моноліт
docker compose -f compose.microservices.yaml up -d --build     # мікросервіси
```

Обидва стеки можуть працювати одночасно (різні порти), але для замірів запускайте їх по черзі.

## Навантажувальний тест (k6)

Сценарій `loadtest/booking.js`: 20 користувачів, 0 → 50 віртуальних користувачів за 30 с, 60 с під навантаженням
50 VU, 10 с спаду. Кожна ітерація: список локацій → доступність ресурсу на випадковий день →
(у 30 % випадків) бронювання вільного слоту і його скасування → «мої бронювання», пауза 0,5 с.

```powershell
# 1. моноліт
docker compose -f compose.microservices.yaml down
docker compose up -d --build
docker run --rm --network slotbook_frontend -v "${PWD}/loadtest:/scripts" -e BASE_URL=http://web grafana/k6 run --summary-export=/scripts/results/monolith.json /scripts/booking.js

# 2. мікросервіси
docker compose down
docker compose -f compose.microservices.yaml up -d --build
docker run --rm --network slotbook-ms_frontend -v "${PWD}/loadtest:/scripts" -e BASE_URL=http://web grafana/k6 run --summary-export=/scripts/results/microservices.json /scripts/booking.js
```

Під час кожного прогону в іншому вікні виконайте `docker stats --no-stream` (на 40–60-й секунді), щоб зафіксувати
пам'ять і CPU контейнерів.

## Розгортання на EC2

Сервер з ЛР2 (`slotbook-docker`) переводиться на мікросервісну версію:

```bash
cd ~/slotbook
git pull
echo "MS_WEB_PORT=80" >> .env
docker compose down
docker compose -f compose.microservices.yaml up -d --build
docker compose -f compose.microservices.yaml ps
```

Шість образів на `t3.micro` збираються довше (10–15 хв); стек займає ≈ 700 МБ пам'яті, решту покриває swap з ЛР2.

## Документація

- YARP: https://learn.microsoft.com/aspnet/core/fundamentals/servers/yarp/yarp-overview
- YARP, конфігурація маршрутів: https://learn.microsoft.com/aspnet/core/fundamentals/servers/yarp/config-files
- Microsoft.Extensions.Http.Resilience: https://learn.microsoft.com/dotnet/core/resilience/http-resilience
- RabbitMQ .NET client, споживачі: https://www.rabbitmq.com/client-libraries/dotnet-api-guide#consuming
- Docker: multi-stage builds і `--target`: https://docs.docker.com/build/building/multi-stage/#stop-at-a-specific-build-stage
- Compose: fragments і YAML anchors: https://docs.docker.com/reference/compose-file/fragments/
- Postgres image, init scripts: https://hub.docker.com/_/postgres (розділ «Initialization scripts»)
- k6: https://grafana.com/docs/k6/latest/ , ramping-vus: https://grafana.com/docs/k6/latest/using-k6/scenarios/executors/ramping-vus/
