# ЛР4 — інфраструктура як код (Terraform)

Terraform створює в AWS усе, що в ЛР2 робилося вручну в консолі, і запускає на сервері SlotBook.

| Ресурс | Призначення |
|---|---|
| `aws_security_group` + правила | вхідний HTTP (80), вихідний трафік без обмежень |
| `aws_iam_role`, `aws_iam_instance_profile` | роль сервера з політикою `AmazonSSMManagedInstanceCore` — підключення через Session Manager без SSH і відкритого порту 22 |
| `aws_instance` | t3.micro, Amazon Linux 2023 (останній образ з SSM Parameter Store), диск 20 ГБ gp3, IMDSv2 |
| `aws_eip` | постійна публічна адреса, яка не змінюється при заміні сервера |

Скрипт `user-data.sh.tftpl` — шаблон: Terraform підставляє репозиторій, гілку, compose-файл (змінна `stack`: `monolith` або `microservices`) і дані адміністратора.

## Підготовка (Windows)

```powershell
winget install Hashicorp.Terraform
winget install Amazon.AWSCLI
```

Ключ доступу: консоль AWS → IAM → Users → Create user `terraform` → Attach policies directly → `AdministratorAccess` → створити.
Відкрити користувача → Security credentials → Create access key → Command Line Interface (CLI).

```powershell
aws configure
# AWS Access Key ID, AWS Secret Access Key, region: eu-north-1, output: json
aws sts get-caller-identity
```

## Розгортання

```powershell
cd D:\Study\cloud\slotbook\deploy\lab4\terraform
copy terraform.tfvars.example terraform.tfvars    # вписати email і пароль адміністратора
terraform init
terraform plan
terraform apply
```

Після `apply` Terraform виводить `url`; застосунок відповідає через 10–20 хв (збірка образів на сервері).
Підключення до сервера: EC2 → Instances → `slotbook-tf` → Connect → Session Manager.
Хід встановлення: `sudo tail -f /var/log/cloud-init-output.log`.

## Зміни

| Дія | Команда | Що робить Terraform |
|---|---|---|
| Інший тип сервера | `terraform apply -var="instance_type=t3.small"` | зупиняє і змінює сервер на місці |
| Інша версія застосунку | `terraform apply -var="stack=monolith"` | замінює сервер (змінився user data), адреса EIP та сама |
| Що зараз створено | `terraform state list`, `terraform output` | |
| Видалити все | `terraform destroy` | видаляє всі ресурси ЛР4, ресурси ЛР1–ЛР3 не зачіпає |

Файли `terraform.tfvars` і `terraform.tfstate` містять пароль і стан інфраструктури — вони в `.gitignore`.

## Документація

- Terraform, початок роботи з AWS: https://developer.hashicorp.com/terraform/tutorials/aws-get-started
- AWS provider: https://registry.terraform.io/providers/hashicorp/aws/latest/docs
- `aws_instance`, user_data_replace_on_change: https://registry.terraform.io/providers/hashicorp/aws/latest/docs/resources/instance
- `templatefile`: https://developer.hashicorp.com/terraform/language/functions/templatefile
- Змінні і validation: https://developer.hashicorp.com/terraform/language/values/variables
- Стан (state): https://developer.hashicorp.com/terraform/language/state
- Останній AMI через SSM: https://docs.aws.amazon.com/linux/al2023/ug/ec2.html
- Session Manager: https://docs.aws.amazon.com/systems-manager/latest/userguide/session-manager.html

## CI/CD: GitHub Actions → Amazon ECR → EC2

Файл `ci.tf` додає реєстр Amazon ECR (по репозиторію на образ), OIDC-провайдер GitHub і роль `slotbook-tf-github`, яку може отримати лише workflow з гілки `main` цього репозиторію. Ключі AWS у GitHub не зберігаються.

GitHub видає токен із `sub` у форматі `repo:<власник>@<id>/<репозиторій>@<id>:ref:refs/heads/main` (з незмінними ідентифікаторами), тому змінна `github_repo` має вигляд `Kvistler@56128413/Cloud@1490432710`. Значення для іншого репозиторію можна побачити, декодувавши OIDC-токен у workflow.

Після `terraform apply` скопіюйте `github_role_arn` з виводу в GitHub: репозиторій → Settings → Secrets and variables → Actions → вкладка Variables → New repository variable, назва `AWS_ROLE_ARN`.

Workflow `.github/workflows/deploy.yml` запускається при push у `main` (зміни в backend, frontend, compose-файлах) або вручну (Actions → Build and deploy → Run workflow):

1. `build` — паралельно збирає 7 образів (5 сервісів, моноліт, фронтенд) з кешем GitHub Actions і публікує їх в ECR з тегами `<sha коміту>` і `latest`;
2. `deploy` — знаходить сервер `slotbook-tf` і через SSM Run Command виконує на ньому `git pull` і [deploy.sh](deploy.sh): вхід в ECR, `docker compose pull`, `docker compose up -d --no-build`.

На сервері файл `.env` містить `COMPOSE_FILE` (обраний стек) і `IMAGE_PREFIX` (адреса реєстру), тому `docker compose` без параметрів працює з потрібним стеком і бере образи з ECR. Локально `IMAGE_PREFIX` порожній, і образи збираються як раніше.

Перший запуск сервера, коли реєстр ще порожній, збирає образи на сервері (як раніше); наступні оновлення лише завантажують готові образи. Після `terraform destroy` реєстри видаляються разом з образами — після нового `apply` запустіть workflow вручну.
