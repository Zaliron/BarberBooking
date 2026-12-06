#!/bin/bash
# =====================================================================
#  BarberBooking — создание базы данных и всех объектов схемы
#  Запуск:  bash database/00_init_database.sh
#  Требует PostgreSQL 18 (Postgres.app) на localhost:5432.
# =====================================================================
set -euo pipefail

PG_BIN="/Applications/Postgres.app/Contents/Versions/18/bin"
if [ -d "$PG_BIN" ]; then
    export PATH="$PG_BIN:$PATH"
fi

DB_NAME="${BARBER_DB_NAME:-barberbooking}"
DB_HOST="${BARBER_DB_HOST:-localhost}"
DB_PORT="${BARBER_DB_PORT:-5432}"
DB_USER="${BARBER_DB_USER:-$(whoami)}"
SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"

echo "→ Проверка сервера PostgreSQL $DB_HOST:$DB_PORT …"
if ! pg_isready -h "$DB_HOST" -p "$DB_PORT" >/dev/null 2>&1; then
    echo "ОШИБКА: сервер PostgreSQL не отвечает. Запустите Postgres.app." >&2
    exit 1
fi

if psql -h "$DB_HOST" -p "$DB_PORT" -U "$DB_USER" -d postgres -tAc \
        "SELECT 1 FROM pg_database WHERE datname = '$DB_NAME'" | grep -q 1; then
    echo "→ База данных '$DB_NAME' уже существует."
else
    echo "→ Создание базы данных '$DB_NAME' …"
    psql -h "$DB_HOST" -p "$DB_PORT" -U "$DB_USER" -d postgres \
         -c "CREATE DATABASE \"$DB_NAME\" OWNER \"$DB_USER\" ENCODING 'UTF8';"
fi

echo "→ Применение схемы (01_create.sql) …"
psql -h "$DB_HOST" -p "$DB_PORT" -U "$DB_USER" -d "$DB_NAME" -v ON_ERROR_STOP=1 \
     -f "$SCRIPT_DIR/01_create.sql"

echo "→ Миграция доменов (05_domains_migration.sql, безопасно для новой и существующей базы) …"
psql -h "$DB_HOST" -p "$DB_PORT" -U "$DB_USER" -d "$DB_NAME" -v ON_ERROR_STOP=1 \
     -f "$SCRIPT_DIR/05_domains_migration.sql" >/dev/null

echo "→ Загрузка демонстрационных данных (02_seed.sql) …"
psql -h "$DB_HOST" -p "$DB_PORT" -U "$DB_USER" -d "$DB_NAME" -v ON_ERROR_STOP=1 \
     -f "$SCRIPT_DIR/02_seed.sql"

echo "→ Создание макросов (07_macros.sql) …"
psql -h "$DB_HOST" -p "$DB_PORT" -U "$DB_USER" -d "$DB_NAME" -v ON_ERROR_STOP=1 \
     -f "$SCRIPT_DIR/07_macros.sql" >/dev/null

echo "→ Настройка ролей доступа (08_roles.sql) …"
psql -h "$DB_HOST" -p "$DB_PORT" -U "$DB_USER" -d "$DB_NAME" -v ON_ERROR_STOP=1 \
     -f "$SCRIPT_DIR/08_roles.sql" >/dev/null

echo
echo "Готово. База '$DB_NAME' настроена."
psql -h "$DB_HOST" -p "$DB_PORT" -U "$DB_USER" -d "$DB_NAME" -c \
    "SELECT (SELECT count(*) FROM users) AS users, (SELECT count(*) FROM barbers) AS barbers, (SELECT count(*) FROM services) AS services, (SELECT count(*) FROM appointments) AS appointments;"
