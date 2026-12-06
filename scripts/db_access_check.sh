#!/bin/bash
# =====================================================================
#  BarberBooking — демонстрация разграничения доступа к базе данных
#  Запуск: bash scripts/db_access_check.sh
# =====================================================================
set -u

export PATH="/Applications/Postgres.app/Contents/Versions/18/bin:$PATH"

echo "Проверка ролей PostgreSQL: bb_app и bb_readonly"
echo

echo "1) bb_readonly читает безопасное представление:"
PGPASSWORD="bb_readonly_2026!" psql -h localhost -U bb_readonly -d barberbooking \
    -c "select count(*) as safe_users from v_users_safe;" | sed -n '1,4p'
echo

echo "2) bb_readonly не видит хеши паролей (ожидается ошибка):"
PGPASSWORD="bb_readonly_2026!" psql -h localhost -U bb_readonly -d barberbooking \
    -c "select password_hash from users limit 1;" 2>&1 | sed -n '1,4p'
echo

echo "3) bb_readonly не может изменять данные (ожидается ошибка):"
PGPASSWORD="bb_readonly_2026!" psql -h localhost -U bb_readonly -d barberbooking \
    -c "insert into roles(id, code, name) values (99, 'x', 'x');" 2>&1 | sed -n '1,4p'
echo

echo "4) bb_app читает и может работать с записями:"
PGPASSWORD="bb_app_2026!" psql -h localhost -U bb_app -d barberbooking \
    -c "select count(*) as appointments from v_appointments;" | sed -n '1,4p'
