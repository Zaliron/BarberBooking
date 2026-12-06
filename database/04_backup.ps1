# =====================================================================
#  BarberBooking — резервная копия базы (Windows).
#  Запуск:
#    powershell -ExecutionPolicy Bypass -File database\04_backup.ps1
# =====================================================================
param(
    [string]$Database = "barberbooking",
    [string]$DbHost = "localhost",
    [int]$Port = 5432,
    [string]$Username = "postgres",
    [string]$Password = ""
)

$ErrorActionPreference = "Stop"
$env:PGCLIENTENCODING = "UTF8"
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$stamp = Get-Date -Format "yyyyMMdd_HHmmss"
$file = Join-Path $ScriptDir "barberbooking_$stamp.dump"

function Find-PgTool([string]$Name) {
    $cmd = Get-Command "$Name.exe" -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    foreach ($version in @("18", "17", "16", "15")) {
        $candidate = Join-Path $env:ProgramFiles "PostgreSQL\$version\bin\$Name.exe"
        if (Test-Path $candidate) { return $candidate }
    }
    throw "Не найден $Name.exe. Установите PostgreSQL 18."
}

$pgDump = Find-PgTool "pg_dump"
$pgRestore = Find-PgTool "pg_restore"
if ($Password) { $env:PGPASSWORD = $Password }

Write-Host "→ Резервное копирование '$Database' → $file"
& $pgDump -h $DbHost -p $Port -U $Username --format=custom --compress=9 --file=$file $Database
if ($LASTEXITCODE -ne 0) { throw "pg_dump завершился с ошибкой." }

Write-Host "→ Проверка архива (первые строки оглавления):"
& $pgRestore --list $file | Select-Object -First 10

Write-Host ""
Write-Host "Готово: $file ($((Get-Item $file).Length) байт)"
Write-Host "Восстановление:"
Write-Host "  createdb -h $DbHost -p $Port -U $Username ${Database}_restore"
Write-Host "  pg_restore -h $DbHost -p $Port -U $Username -d ${Database}_restore --no-owner `"$file`""
