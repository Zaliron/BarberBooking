#!/bin/bash
# =====================================================================
#  BarberBooking — резервное копирование базы PostgreSQL 18.
#  Запуск:  bash database/04_backup.sh [файл.dump]
#  Восстановление: см. подсказку в конце вывода.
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
STAMP="$(date +%Y%m%d_%H%M%S)"
OUT="${1:-$(cd "$(dirname "$0")" && pwd)/barberbooking_${STAMP}.dump}"

echo "→ Резервное копирование базы '$DB_NAME' → $OUT"
pg_dump -h "$DB_HOST" -p "$DB_PORT" -U "$DB_USER" -d "$DB_NAME" \
    --format=custom --no-owner --file="$OUT"

echo "→ Проверка архива (первые строки оглавления):"
pg_restore -l "$OUT" | head -10

echo
echo "Готово: $OUT ($(du -h "$OUT" | cut -f1))"
echo
echo "Восстановление в новую базу:"
echo "  createdb -h $DB_HOST -p $DB_PORT -U $DB_USER barberbooking_restore"
echo "  pg_restore -h $DB_HOST -p $DB_PORT -U $DB_USER -d barberbooking_restore --no-owner \"$OUT\""
