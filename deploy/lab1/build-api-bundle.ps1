# Збирає zip-архів API для завантаження в AWS Elastic Beanstalk (платформа ".NET 10 on AL2023").
# Запуск з кореня репозиторію:  powershell -ExecutionPolicy Bypass -File deploy\lab1\build-api-bundle.ps1
$ErrorActionPreference = "Stop"
$root    = Resolve-Path "$PSScriptRoot\..\.."
$project = "$root\backend\src\Hosts\SlotBook.Monolith\SlotBook.Monolith.csproj"
$out     = "$root\deploy\lab1\publish"
$zip     = "$root\deploy\lab1\slotbook-api.zip"

if (Test-Path $out) { Remove-Item $out -Recurse -Force }
if (Test-Path $zip) { Remove-Item $zip -Force }

dotnet publish $project -c Release -r linux-x64 --self-contained false -o $out
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

# tar.exe (вбудований у Windows 10+) створює zip зі шляхами через "/", як очікує Linux.
tar.exe -a -c -f $zip -C $out *
Write-Host "Готово: $zip"
