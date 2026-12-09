# ЛР1 — розгортання в AWS

## Архітектура

```
                    ┌──────────────── CloudFront (HTTPS) ────────────────┐
 браузер ──HTTPS──▶ │  /*      → S3 bucket (статика React)               │
                    │  /api/*  → Elastic Beanstalk (HTTP)                │
                    └────────────────────────────────────────────────────┘
                                                  │
                         Elastic Beanstalk: EC2 (nginx → Kestrel :5000)
                                                  │ 5432
                                       Amazon RDS for PostgreSQL
```

Чому так:
- **Один домен для фронту і API.** CloudFront роздає і статику, і `/api/*`, тому не потрібні CORS,
  а браузер не блокує HTTP-запити до API зі сторінки, відкритої по HTTPS (mixed content).
  HTTPS-сертифікат CloudFront дає безкоштовно на домені `*.cloudfront.net`.
- **Elastic Beanstalk** (PaaS) сам створює EC2, nginx, логи та моніторинг здоров'я. Достатньо завантажити zip.
- **RDS** — керована PostgreSQL з бекапами; БД живе окремо від середовища EB.

Вартість: усе працює в межах кредитів Free plan. Щоб гроші не «витікали», після захисту ЛР
зупиняйте середовище EB і RDS (див. кінець інструкції). Одразу налаштуйте бюджет:
Billing → Budgets → Create budget → шаблон *Zero spend budget* або *Monthly cost budget* на $5.

Регіон: оберіть один і використовуйте його всюди, напр. **eu-central-1 (Frankfurt)**.

---

## 1. RDS PostgreSQL

Console → **RDS** → *Create database*:
- *Standard create*, Engine: **PostgreSQL** (версія 17 або 16)
- Templates: **Free tier** (або Sandbox)
- DB instance identifier: `slotbook-db`
- Master username: `slotbook`, пароль — згенеруйте і збережіть
- Instance class: `db.t4g.micro`, Storage: gp3, 20 GiB, вимкнути *storage autoscaling*
- Connectivity: default VPC, **Public access: No**,
  VPC security group: *Create new* → `slotbook-db-sg`
- Additional configuration → **Initial database name: `slotbook`**
- Вимкнути *Performance Insights* / *Enhanced monitoring* (не потрібні)

Після створення скопіюйте **Endpoint** (вигляду `slotbook-db.xxxx.eu-central-1.rds.amazonaws.com`).

> Розширення `btree_gist`, потрібне для заборони перетину бронювань, міграція створює сама —
> у RDS воно дозволене для власника БД.

## 2. Elastic Beanstalk (API)

Зберіть архів (з кореня репозиторію, Windows):

```powershell
powershell -ExecutionPolicy Bypass -File deploy\lab1\build-api-bundle.ps1
```

Результат: `deploy/lab1/slotbook-api.zip` (у `.gitignore`, у репозиторій не потрапляє).

Console → **Elastic Beanstalk** → *Create application*:
- Environment tier: **Web server environment**
- Application name: `slotbook`, Environment name: `slotbook-api`
- Platform: **.NET Core on Linux**, branch **.NET 10 running on 64bit Amazon Linux 2023**
- Application code: *Upload your code* → `slotbook-api.zip`, version label `lab1-v1`
- Presets: **Single instance (free tier eligible)** — без балансувальника, дешевше
- Service access: *Create and use new service role*; EC2 instance profile —
  якщо немає, створіть роль `aws-elasticbeanstalk-ec2-role` за підказкою в консолі
- Networking: та сама default VPC, *Public IP address* — увімкнути
- Instance type: `t3.micro` (або `t4g.micro`)
- **Environment properties** (змінні середовища):

| Name | Value |
|------|-------|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ConnectionStrings__Default` | `Host=<RDS endpoint>;Port=5432;Database=slotbook;Username=slotbook;Password=<пароль>;SSL Mode=Require;Trust Server Certificate=true` |
| `Jwt__Key` | випадковий рядок ≥ 32 символів (напр. з `[guid]::NewGuid().ToString('N') * 2` у PowerShell) |
| `Admin__Email` | ваш email адміністратора |
| `Admin__Password` | пароль адміністратора (≥ 8 символів, з цифрою і малою літерою) |
| `SeedDemoData` | `true` |

Створення займає ~5 хв. Перший запуск, найімовірніше, буде **Severe/Degraded**:
EC2 ще не має доступу до RDS. Виправляємо:

**Доступ EB → RDS.** EC2 → *Security Groups* → знайдіть групу інстансу EB
(назва містить `slotbook-api` та `AWSEBSecurityGroup`), скопіюйте її ID.
Потім `slotbook-db-sg` → *Edit inbound rules* → *Add rule*: Type **PostgreSQL**, Source — ID групи EB.
Після цього в EB: *Actions → Restart app server(s)*.

Перевірка: відкрийте **Domain** середовища (`slotbook-api.eba-xxxx.eu-central-1.elasticbeanstalk.com`):
- `/` → `{"service":"SlotBook.Monolith","status":"ok"}`
- `/api/locations` → JSON з демо-локаціями
- `/scalar` → інтерактивна документація API

Логи: EB → *Logs → Request logs → Last 100 lines* (файл `web.stdout.log`).

Оновлення API: зібрати новий zip → EB → *Upload and deploy* → новий version label.

## 3. S3 + CloudFront (фронтенд)

**Збірка:**

```bash
cd frontend
npm ci
npm run build      # результат у frontend/dist
```

**S3:** Console → S3 → *Create bucket* → `slotbook-web-<ваш-нік>` (той самий регіон),
*Block all public access* — **залишити увімкненим** (доступ буде тільки через CloudFront).
Завантажте **вміст** `frontend/dist` (не саму папку) у корінь бакета.

**CloudFront Function** (для маршрутів React Router):
CloudFront → *Functions* → *Create function* `slotbook-spa-rewrite`, runtime `cloudfront-js-2.0`,
код — з файлу `deploy/lab1/spa-rewrite.js` → *Save* → *Publish*.

**Distribution:** CloudFront → *Create distribution*:
1. Origin: обрати S3-бакет; Origin access: **Origin access control (OAC)** → *Create new OAC*.
   Після створення CloudFront покаже банер з bucket policy — натисніть *Copy policy* і вставте в
   S3 → бакет → *Permissions → Bucket policy*.
2. Default behavior: Viewer protocol policy **Redirect HTTP to HTTPS**, Cache policy *CachingOptimized*;
   *Function associations → Viewer request* → CloudFront Function `slotbook-spa-rewrite`.
3. WAF: *Do not enable security protections* (платне).
4. Default root object: `index.html`.

Після створення distribution додайте друге джерело для API:
- *Origins → Create origin*: Origin domain — домен середовища EB (без `http://`),
  Protocol: **HTTP only**, port 80.
- *Behaviors → Create behavior*:
  - Path pattern: `/api/*`, Origin — щойно створений EB origin
  - Viewer protocol policy: Redirect HTTP to HTTPS
  - Allowed HTTP methods: **GET, HEAD, OPTIONS, PUT, POST, PATCH, DELETE**
  - Cache policy: **CachingDisabled**
  - Origin request policy: **AllViewerExceptHostHeader** (передає заголовок `Authorization` і query string)
  - Function associations: **жодних** (rewrite потрібен лише для статики)

Зачекайте, поки статус стане *Deployed* (~5 хв), і відкрийте `https://dxxxxxxxx.cloudfront.net`.

Оновлення фронтенду: `npm run build` → завантажити `dist` у S3 з заміною →
CloudFront → *Invalidations → Create* → `/*`.

## 4. Перевірка

1. Відкрити посилання CloudFront, зареєструватися.
2. Обрати локацію → ресурс → день → два сусідні слоти → «Забронювати».
3. «Мої бронювання» → бронювання є, його можна скасувати.
4. Увійти як адміністратор → «Адміністрування» → додати локацію та ресурс.
5. Зробити скріншоти для звіту (головна, бронювання, мої бронювання, адмінка,
   середовище EB *Health: Ok*, RDS, CloudFront).

## 5. Економія після захисту

- EB: *Actions → Terminate environment* (застосунок і версії залишаться, середовище можна відновити — *Restore environment*).
- RDS: *Actions → Stop temporarily* (AWS автоматично запустить її через 7 днів) або видалити з фінальним snapshot.
- S3 і CloudFront майже нічого не коштують, їх можна лишити.

## Документація

- Elastic Beanstalk, .NET on Linux: https://docs.aws.amazon.com/elasticbeanstalk/latest/dg/create-deploy-dotnet-core-linux.html
- Procfile для .NET on Linux: https://docs.aws.amazon.com/elasticbeanstalk/latest/dg/dotnet-linux-procfile.html
- Змінні середовища EB: https://docs.aws.amazon.com/elasticbeanstalk/latest/dg/environments-cfg-softwaresettings.html
- RDS for PostgreSQL, розширення: https://docs.aws.amazon.com/AmazonRDS/latest/UserGuide/PostgreSQL.Concepts.General.FeatureSupport.Extensions.html
- CloudFront + S3 через OAC: https://docs.aws.amazon.com/AmazonCloudFront/latest/DeveloperGuide/private-content-restricting-access-to-s3.html
- CloudFront Functions: https://docs.aws.amazon.com/AmazonCloudFront/latest/DeveloperGuide/cloudfront-functions.html
- Керовані політики CloudFront: https://docs.aws.amazon.com/AmazonCloudFront/latest/DeveloperGuide/using-managed-origin-request-policies.html
- PostgreSQL exclusion constraints: https://www.postgresql.org/docs/current/ddl-constraints.html#DDL-CONSTRAINTS-EXCLUSION
- ASP.NET Core Identity: https://learn.microsoft.com/aspnet/core/security/authentication/identity
- Minimal APIs: https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis
