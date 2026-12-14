# ЛР2 — застосунок у контейнерах

Застосунок розгорнуто як набір із 4 контейнерів, описаних у [`compose.yaml`](../../compose.yaml).

```
                 ┌──────────── мережа frontend ────────────┐
 браузер ──:80──▶│ web (nginx) ── /api, /scalar ──▶ api    │
                 └─────────────────────────────────┬───────┘
                                    мережа backend │
                       ┌───────────────────────────┼──────────────┐
                       │  db (PostgreSQL 17)  ◀────┤              │
                       │  rabbitmq (RabbitMQ 4) ◀──┘ події        │
                       └──────────────────────────────────────────┘
```

| Контейнер | Образ | Призначення |
|-----------|-------|-------------|
| `web` | `slotbook-web:lab2` (nginx 1.29-alpine) | статика React; проксі `/api`, `/scalar`, `/openapi` на `api` |
| `api` | `slotbook-api:lab2` (aspnet 10.0 noble-chiseled-extra) | ASP.NET Core моноліт, порт 8080 |
| `db` | `postgres:17-alpine` | БД, дані у volume `db-data` |
| `rabbitmq` | `rabbitmq:4-management-alpine` | брокер повідомлень; UI на порту 15672 |

- **Багатоетапна збірка.** API: SDK-образ збирає, у фінальний образ потрапляє лише результат `dotnet publish`
  на «chiseled»-базі (без shell і пакетного менеджера, користувач не root). Фронтенд: Node збирає, nginx віддає.
- **Дві мережі.** `web` бачить тільки `api`; БД і RabbitMQ доступні лише з `api`.
- **Порядок запуску.** `api` стартує після того, як `db` і `rabbitmq` пройшли healthcheck.
- **Секрети** — у `.env` (не в git), шаблон — `.env.example`.
- **RabbitMQ.** API публікує події `booking.created` і `booking.cancelled` в exchange `slotbook.events`;
  вони накопичуються в черзі `booking-events`. У ЛР3 їх оброблятиме сервіс сповіщень.

## Локальний запуск

Потрібен [Docker Desktop](https://www.docker.com/products/docker-desktop/).

```powershell
cd D:\Study\cloud\slotbook
copy .env.example .env        # за бажання змініть паролі
docker compose up -d --build
```

- застосунок: http://localhost:8080 (адмін: `ADMIN_EMAIL` / `ADMIN_PASSWORD` з `.env`)
- документація API: http://localhost:8080/scalar
- RabbitMQ: http://localhost:15672 (логін `slotbook`, пароль `RABBITMQ_PASSWORD`) → *Queues* → `booking-events`

Корисні команди:

```powershell
docker compose ps                 # стан контейнерів
docker compose logs -f api        # логи API
docker compose images             # розміри образів
docker stats --no-stream          # пам'ять і CPU
docker compose down               # зупинити (дані лишаються у volumes)
docker compose down -v            # зупинити і видалити дані
```

## Розгортання в AWS (EC2 + Docker Compose)

Весь стек працює на одному віртуальному сервері EC2. Docker і застосунок ставить скрипт
[`user-data.sh`](user-data.sh) при першому запуску.

1. Код має бути в GitHub (скрипт клонує репозиторій; для приватного репозиторію потрібен токен
   у `REPO_URL` або тимчасово зробіть його публічним).
2. Відкрийте `deploy/lab2/user-data.sh` і змініть `ADMIN_EMAIL`, `ADMIN_PASSWORD` (≥ 8 символів, цифра і мала літера).
3. Консоль AWS → пошук `EC2` → **Launch instance**:

| Поле | Значення |
|------|----------|
| Name | `slotbook-docker` |
| AMI | **Amazon Linux 2023** (x86_64) |
| Instance type | `t3.micro` |
| Key pair | *Proceed without a key pair* (підключення через EC2 Instance Connect у браузері) |
| Network settings → Firewall | *Create security group*: SSH (22) і **HTTP (80)** з `0.0.0.0/0` |
| Configure storage | **20 GiB** gp3 (образи для збірки займають кілька ГБ) |
| Advanced details → User data | вміст `user-data.sh` (зі зміненими значеннями) |

4. **Launch instance.** Збірка образів на t3.micro займає 10–15 хвилин.
5. Перевірка: інстанс → **Connect** → *EC2 Instance Connect* → Connect, у терміналі:

   ```bash
   sudo tail -f /var/log/cloud-init-output.log   # хід установки; в кінці — docker compose ps
   cd ~/slotbook && docker compose ps
   ```

6. Відкрити `http://<Public IPv4 address>` інстансу.

RabbitMQ UI на EC2 назовні не відкритий. Подивитися його можна, тимчасово додавши в security group
правило TCP 15672 **лише з My IP**, або через `docker compose exec rabbitmq rabbitmqctl list_queues`.

Оновлення після нових комітів:

```bash
cd ~/slotbook && git pull && docker compose up -d --build
```

Вартість: t3.micro + 20 ГБ диска + публічний IPv4 ≈ $12–14 на місяць кредитів.
Після захисту: інстанс → **Instance state → Terminate**.

## Документація

- Dockerfile reference: https://docs.docker.com/reference/dockerfile/
- Багатоетапна збірка: https://docs.docker.com/build/building/multi-stage/
- Docker Compose file reference: https://docs.docker.com/reference/compose-file/
- Compose: порядок запуску і healthcheck: https://docs.docker.com/compose/how-tos/startup-order/
- .NET chiseled-образи: https://learn.microsoft.com/dotnet/core/docker/container-images
- Образи nginx: https://hub.docker.com/_/nginx
- RabbitMQ .NET client: https://www.rabbitmq.com/client-libraries/dotnet-api-guide
- EC2 user data: https://docs.aws.amazon.com/AWSEC2/latest/UserGuide/user-data.html
- EC2 Instance Connect: https://docs.aws.amazon.com/AWSEC2/latest/UserGuide/connect-linux-inst-eic.html
