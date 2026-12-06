# =====================================================================
#  BarberBooking — сборка Windows-версии на Windows.
#  Запуск: powershell -ExecutionPolicy Bypass -File scripts\build-windows.ps1
# =====================================================================
param(
    [string]$Runtime = "win-x64"
)

$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$Out = Join-Path $Root "dist\windows"
$Zip = Join-Path $Root "dist\BarberBooking-$Runtime.zip"
$Project = Join-Path $Root "app\BarberBooking.csproj"

Write-Host "→ Публикация self-contained сборки $Runtime…"
if (Test-Path $Out) { Remove-Item $Out -Recurse -Force }
if (Test-Path $Zip) { Remove-Item $Zip -Force }

& dotnet publish $Project -c Release -r $Runtime --self-contained true `
    -p:PublishSingleFile=false -p:DebugType=None -p:DebugSymbols=false -o $Out
if ($LASTEXITCODE -ne 0) { throw "dotnet publish завершился с ошибкой." }

Get-ChildItem $Out -Filter *.pdb -Recurse | Remove-Item -Force
$Readme = Join-Path $Root "docs\13_Установка_Windows.md"
if (Test-Path $Readme) { Copy-Item $Readme (Join-Path $Out "README-Windows.md") -Force }

Write-Host "→ Упаковка ZIP…"
Compress-Archive -Path (Join-Path $Out "*") -DestinationPath $Zip -Force

Write-Host ""
Write-Host "Готово: $Zip"
Write-Host "Запуск: $Out\BarberBooking.exe"
