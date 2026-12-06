-- =====================================================================
--  BarberBooking — разграничение доступа на уровне PostgreSQL
--  bb_app      — учётная запись приложения: DML с паролями (для входа)
--  bb_readonly — отчётная учётная запись: только чтение, без хешей паролей
--  Скрипт идемпотентен. Запуск:
--    psql -d barberbooking -f database/08_roles.sql
-- =====================================================================

BEGIN;

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'bb_app') THEN
        CREATE ROLE bb_app LOGIN PASSWORD 'bb_app_2026!';
    ELSE
        ALTER ROLE bb_app LOGIN PASSWORD 'bb_app_2026!';
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'bb_readonly') THEN
        CREATE ROLE bb_readonly LOGIN PASSWORD 'bb_readonly_2026!';
    ELSE
        ALTER ROLE bb_readonly LOGIN PASSWORD 'bb_readonly_2026!';
    END IF;
END
$$;

-- Приложение не должно иметь прав суперпользователя или создавать объекты.
ALTER ROLE bb_app      NOSUPERUSER NOCREATEDB NOCREATEROLE NOINHERIT;
ALTER ROLE bb_readonly NOSUPERUSER NOCREATEDB NOCREATEROLE NOINHERIT;

-- Только чтение на уровне сессии: даже случайный INSERT будет отклонён СУБД.
ALTER ROLE bb_readonly SET default_transaction_read_only = on;

DO $$
BEGIN
    EXECUTE format('GRANT CONNECT ON DATABASE %I TO bb_app, bb_readonly', current_database());
END
$$;

GRANT USAGE ON SCHEMA public TO bb_app, bb_readonly;

-- Полный набор операций для приложения (пароли и записи).
GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO bb_app;
GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO bb_app;
GRANT EXECUTE ON ALL FUNCTIONS IN SCHEMA public TO bb_app;

-- Отчётной роли — только чтение. Хеши и соли паролей недоступны:
-- колоночные привилегии выданы на безопасный набор полей.
GRANT SELECT ON roles, barbers, services, appointments, macro_log TO bb_readonly;
GRANT SELECT (id, login, full_name, phone, email, role_id, is_active, created_at)
    ON users TO bb_readonly;
GRANT SELECT ON v_appointments TO bb_readonly;

-- Безопасное представление без хешей и солей — для отчётной роли.
CREATE OR REPLACE VIEW v_users_safe AS
SELECT id, login, full_name, phone, email, role_id, is_active, created_at
FROM users;

GRANT SELECT ON v_users_safe TO bb_readonly;

-- Пользователь приложения не должен менять схему.
REVOKE CREATE ON SCHEMA public FROM PUBLIC;
REVOKE CREATE ON SCHEMA public FROM bb_app, bb_readonly;

COMMIT;

-- Контрольный вывод: роли и их свойства.
SELECT rolname,
       rolcanlogin   AS login,
       rolsuper      AS superuser,
       rolcreatedb   AS createdb,
       rolcreaterole AS createrole
FROM pg_roles
WHERE rolname IN ('bb_app', 'bb_readonly')
ORDER BY rolname;
