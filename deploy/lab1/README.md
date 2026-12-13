# ЛР1 — розгортання в AWS

Інструкція відповідає консолі AWS станом на грудень 2026 року: новий інтерфейс із «проєктами»
(Sign up for AWS, Free plan). Розгорнутий результат: https://d8gd3fr3748kl.cloudfront.net

## Архітектура

```
                    ┌──────────────── CloudFront (HTTPS) ────────────────┐
 браузер ──HTTPS──▶ │  /*      → S3 bucket (статика React, через OAC)    │
                    │  /api/*  → Elastic Beanstalk (HTTP :80)            │
                    └────────────────────────────────────────────────────┘
                                                  │
                     VPC, група безпеки default   ▼
                         Elastic Beanstalk: EC2 t3.micro (nginx → Kestrel :5000)
                                                  │ 5432
                                       Amazon RDS for PostgreSQL
```

- Один домен для фронтенду і API: CORS не потрібен, браузер не блокує HTTP-запити до API
  зі сторінки, відкритої по HTTPS; сертифікат CloudFront безкоштовний (`*.cloudfront.net`).
- Elastic Beanstalk (PaaS) сам створює EC2, nginx, Elastic IP, логи та моніторинг.
- RDS — керована PostgreSQL без публічної адреси, доступна лише з VPC.

## 0. Особливості нового інтерфейсу AWS

- Сервіси відкриваються через пошук угорі консолі (`Alt+S`).
- Регіон задає проєкт (для Європи — **Europe (Stockholm), `eu-north-1`**), перемикача регіонів немає.
  Перевірити: Settings → Project → *Additional info* → Region.
- На Free plan гроші не списуються: витрати покривають кредити ($100 + до $100 за активності),
  після їх вичерпання доступ припиняється. Бюджет-алерт не обов'язковий.

## 1. База даних (RDS)

Пошук `RDS` → **Aurora and RDS** → **Create** у блоці *Create with full configuration*
(не чорна кнопка express — вона створює Aurora Serverless з входом лише через IAM).

На формі:
- Engine type: **PostgreSQL** (не Aurora)
- DB instance size: **Free tier** (`db.t4g.micro`, 20 GiB)
- DB instance identifier: `slotbook-db`
- Master username: `slotbook`
- Credentials management: **Self managed**, пароль лише з латинських літер і цифр
  (форма забороняє `/ ' " @`; `;` і пробіл ламають рядок підключення)
- *Set up EC2 connection* — пропустити
- **Create database**

Через 5–10 хв статус **Available**. На вкладці *Connectivity & security* скопіювати Endpoint
(`slotbook-db.xxxx.eu-north-1.rds.amazonaws.com`).

У цьому режимі окрема БД не створюється — використовується стандартна `postgres`; застосунок
створює в ній свої схеми `identity`, `catalog`, `booking` і розширення `btree_gist` сам.
БД отримує групу безпеки `default`.

## 2. Архів API

З кореня репозиторію (PowerShell 7):

```powershell
pwsh -File deploy\lab1\build-api-bundle.ps1
```

Результат: `deploy/lab1/slotbook-api.zip` (`dotnet publish -r linux-x64` + `Procfile`; у `.gitignore`).
Скрипт навмисно лише з ASCII-символів: Windows PowerShell 5.1 неправильно читає UTF-8 без BOM.

## 3. API в Elastic Beanstalk

Пошук `Elastic Beanstalk` → **Deploy application**. Уся форма на одній сторінці:

| Поле | Значення |
|------|----------|
| Deployment mode | **Standard** (Cluster працює на EKS і дорогий) |
| Application name | `slotbook` (Create new application) |
| Environment name | `slotbook-api` |
| Domain name prefix | `slotbook-vk` → `slotbook-vk.eu-north-1.elasticbeanstalk.com` |
| Platform | .NET Core on Linux |
| Platform branch | **.NET 10 running on 64bit Amazon Linux 2023** (за замовчуванням стоїть .NET 11 — застосунок під нього не запуститься) |
| Application code | Local file → `slotbook-api.zip`, version label `lab1-v1` |
| Environment tier / type | Web server / **Single instance** |
| Infrastructure → Instance types | лише `t3.micro` (`t3.small` видалити) |
| Networking → EC2 security groups | **default** — та сама група, що в RDS, тому доступ до БД працює без додаткових правил |
| Monitoring and updates → Managed platform updates | **вимкнути** (інакше помилка `ManagedActionsEnabled` про роль `AWSServiceRoleForElasticBeanstalk`) |
| Service access, key pair | не змінювати / не вибирати |

**Environment properties** (*Add environment properties*):

| Name | Value |
|------|-------|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ConnectionStrings__Default` | `Host=<RDS endpoint>;Port=5432;Database=postgres;Username=slotbook;Password=<пароль>;SSL Mode=Require` |
| `Jwt__Key` | випадковий рядок ≥ 32 символів |
| `Admin__Email` | email адміністратора |
| `Admin__Password` | ≥ 8 символів, з цифрою і малою літерою |
| `SeedDemoData` | `true` |

Згенерувати `Jwt__Key` у PowerShell:

```powershell
-join ((48..57)+(97..122) | Get-Random -Count 36 | % {[char]$_}) + (Get-Random)
```

**Create**. Якщо перша спроба впала з помилкою валідації, архів уже збережено як версію —
у повторній спробі дайте інший label (`lab1-v2`) або виберіть *Existing version*.

Перевірка (≈5 хв, Health: **Ok**):
- `http://slotbook-vk.eu-north-1.elasticbeanstalk.com/api/locations` → JSON з демо-локаціями
- `http://slotbook-vk.eu-north-1.elasticbeanstalk.com/scalar` → документація API

Логи: середовище → *Logs* → *Request logs* (`web.stdout.log`).
Оновлення: новий zip → **Upload and deploy** → новий version label.

## 4. Фронтенд у S3

```powershell
cd frontend
npm ci
npm run build
```

Пошук `S3` → **Create bucket** (бакет `elasticbeanstalk-…` створив EB для своїх архівів, його не чіпати):
- Bucket type: General purpose, namespace: **Global**
- Bucket name: `slotbook-web-vk`
- Object Ownership: ACLs disabled; **Block all public access — увімкнено**
- решта за замовчуванням → **Create bucket**

Відкрити бакет → **Upload** → перетягнути **вміст** `frontend/dist` (виділити все всередині, не саму папку:
інакше шляхи отримають префікс `dist/`). Має бути 4 об'єкти: `index.html`, `favicon.svg`, `assets/*.js`, `assets/*.css`.

## 5. CloudFront

Пошук `CloudFront` → **Create distribution** (майстер з 4 кроків):

1. **Get started:** name `slotbook-web`, *Single website configuration*, домен порожній.
2. **Specify origin:** Origin type **Amazon S3** → **Browse S3** → кружечок біля `slotbook-web-vk`
   (не заходити в бакет) → Choose. Галочка *Allow private S3 bucket access to CloudFront* —
   CloudFront сам налаштує OAC і bucket policy. Origin і cache settings — рекомендовані.
3. **Enable security:** **Do not enable security protections** (WAF платний і на Free plan із CloudFront недоступний).
4. **Review and create** → **Create distribution**.

Попередження *Billing: Missing permissions* на сторінці distribution на роботу не впливає.

### 5.1. Default root object

Вкладка *General* → *Settings* → **Edit** → Default root object: `index.html` → Save.

### 5.2. Функція для маршрутів React

Ліве меню **Functions** → **Create function**: name `slotbook-spa-rewrite`, runtime `cloudfront-js-2.0`.
Код — з `deploy/lab1/spa-rewrite.js` → *Save changes* → вкладка *Publish* → **Publish function**.

Distribution → *Behaviors* → **Default (\*)** → Edit → *Function associations* → Viewer request:
CloudFront Functions, `slotbook-spa-rewrite` → Save.

### 5.3. Джерело і правило для API

*Origins* → **Create origin**: домен `slotbook-vk.eu-north-1.elasticbeanstalk.com`,
Protocol **HTTP only**, port 80 → Create. (Перевірити: якщо стоїть *Match viewer* / *HTTPS only* —
будуть помилки 502/504, бо в EB немає сертифіката.)

*Behaviors* → **Create behavior**:

| Поле | Значення |
|------|----------|
| Path pattern | `/api/*` |
| Origin | `slotbook-vk.eu-north-1.elasticbeanstalk.com` |
| Viewer protocol policy | Redirect HTTP to HTTPS |
| Allowed HTTP methods | **GET, HEAD, OPTIONS, PUT, POST, PATCH, DELETE** |
| Cache policy | **CachingDisabled** |
| Origin request policy | **AllViewerExceptHostHeader** (передає `Authorization` і query string) |
| Function associations | жодних |

Після *Deploying* (кілька хвилин) відкрити `https://<distribution>.cloudfront.net`.

Оновлення фронтенду: `npm run build` → завантажити `dist` у S3 із заміною →
CloudFront → *Invalidations* → **Create** → `/*`.

## 6. Перевірка

1. Відкрити адресу CloudFront, зареєструватися.
2. Локація → ресурс → день → сусідні слоти → «Забронювати».
3. «Мої бронювання» → скасувати.
4. Увійти адміністратором (`Admin__Email` / `Admin__Password`) → «Адміністрування».

## 7. Вартість і зупинка

Приблизно $25–30 кредитів на місяць (RDS, EC2 t3.micro, публічні IPv4). Після захисту:
- EB: *Actions → Terminate environment* (застосунок і версії лишаються, можна *Restore*);
- RDS: *Actions → Stop temporarily* (через 7 днів AWS запустить її знову) або видалити з фінальним snapshot;
- S3 і CloudFront майже нічого не коштують.

## Документація

- Elastic Beanstalk, .NET on Linux: https://docs.aws.amazon.com/elasticbeanstalk/latest/dg/create-deploy-dotnet-core-linux.html
- Procfile для .NET on Linux: https://docs.aws.amazon.com/elasticbeanstalk/latest/dg/dotnet-linux-procfile.html
- Змінні середовища EB: https://docs.aws.amazon.com/elasticbeanstalk/latest/dg/environments-cfg-softwaresettings.html
- Регіони проєктів у новому інтерфейсі AWS: https://docs.aws.amazon.com/accounts/latest/reference/project-regions.html
- Сервіси Free plan: https://docs.aws.amazon.com/accounts/latest/reference/supported-services-sign-up-new.html
- RDS for PostgreSQL, розширення: https://docs.aws.amazon.com/AmazonRDS/latest/UserGuide/PostgreSQL.Concepts.General.FeatureSupport.Extensions.html
- CloudFront + S3 через OAC: https://docs.aws.amazon.com/AmazonCloudFront/latest/DeveloperGuide/private-content-restricting-access-to-s3.html
- CloudFront Functions: https://docs.aws.amazon.com/AmazonCloudFront/latest/DeveloperGuide/cloudfront-functions.html
- Керовані політики CloudFront: https://docs.aws.amazon.com/AmazonCloudFront/latest/DeveloperGuide/using-managed-origin-request-policies.html
