# =====================================================================
#  BarberBooking — создание базы и объектов схемы (Windows).
#  Запуск:
#    powershell -ExecutionPolicy Bypass -File database\00_init_database.ps1
#  Параметры (при необходимости):
#    -Database barberbooking -Username postgres -Password "пароль"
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
if ($Database -notmatch '^[A-Za-z0-9_]+$') {
    throw "Имя базы может содержать только латинские буквы, цифры и подчёркивание."
}

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path

function Find-PgTool([string]$Name) {
    $cmd = Get-Command "$Name.exe" -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }

    foreach ($version in @("18", "17", "16", "15")) {
        $candidate = Join-Path $env:ProgramFiles "PostgreSQL\$version\bin\$Name.exe"
        if (Test-Path $candidate) { return $candidate }
    }
    throw "Не найден $Name.exe. Установите PostgreSQL 18 или добавьте его bin в PATH."
}

$psql = Find-PgTool "psql"
$createdb = Find-PgTool "createdb"
if ($Password) { $env:PGPASSWORD = $Password }

Write-Host "→ Проверка сервера PostgreSQL $DbHost`:$Port …"
& $psql -h $DbHost -p $Port -U $Username -d postgres -tAc "SELECT 1" | Out-Null
if ($LASTEXITCODE -ne 0) { throw "Сервер PostgreSQL не отвечает. Проверьте службу postgresql-x64-18." }

$exists = & $psql -h $DbHost -p $Port -U $Username -d postgres -tAc `
    "SELECT 1 FROM pg_database WHERE datname = '$Database'"
if ($exists -notmatch "1") {
    Write-Host "→ Создание базы данных '$Database' …"
    & $createdb -h $DbHost -p $Port -U $Username $Database
    if ($LASTEXITCODE -ne 0) { throw "Не удалось создать базу данных." }
} else {
    Write-Host "→ База данных '$Database' уже существует."
}

$scripts = @(
    "01_create.sql",
    "05_domains_migration.sql",
    "02_seed.sql",
    "07_macros.sql",
    "08_roles.sql"
)

foreach ($name in $scripts) {
    $path = Join-Path $ScriptDir $name
    Write-Host "→ Применение $name …"
    & $psql -h $DbHost -p $Port -U $Username -d $Database -v ON_ERROR_STOP=1 -f $path
    if ($LASTEXITCODE -ne 0) { throw "Ошибка при выполнении $name." }
}

Write-Host ""
Write-Host "Готово. База '$Database' настроена."
& $psql -h $DbHost -p $Port -U $Username -d $Database -c `
    "SELECT (SELECT count(*) FROM users) AS users, (SELECT count(*) FROM barbers) AS barbers, (SELECT count(*) FROM services) AS services, (SELECT count(*) FROM appointments) AS appointments;"
