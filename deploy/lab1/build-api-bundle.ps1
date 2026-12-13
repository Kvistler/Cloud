# Builds the API zip bundle for AWS Elastic Beanstalk (platform ".NET 10 on AL2023").
# Run from the repository root:
#   pwsh -File deploy\lab1\build-api-bundle.ps1
# (ASCII only on purpose: Windows PowerShell 5.1 misreads UTF-8 files without BOM.)
$ErrorActionPreference = "Stop"
$root    = Resolve-Path "$PSScriptRoot\..\.."
$project = "$root\backend\src\Hosts\SlotBook.Monolith\SlotBook.Monolith.csproj"
$out     = "$root\deploy\lab1\publish"
$zip     = "$root\deploy\lab1\slotbook-api.zip"

if (Test-Path $out) { Remove-Item $out -Recurse -Force }
if (Test-Path $zip) { Remove-Item $zip -Force }

dotnet publish $project -c Release -r linux-x64 --self-contained false -o $out
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

# .NET ZipFile writes entries with "/" separators, as Elastic Beanstalk (Linux) expects.
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($out, $zip)
Write-Host "Done: $zip"
