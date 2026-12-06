-- =====================================================================
--  BarberBooking — миграция существующей базы к доменам PostgreSQL.
--  Выполняется один раз для базы, созданной до появления доменов.
--  Скрипт идемпотентен: повторный запуск ничего не меняет.
--
--  Запуск:
--    psql -h localhost -d barberbooking -f database/05_domains_migration.sql
-- =====================================================================

BEGIN;

-- Домены должны существовать; создаём при необходимости (как в 01_create.sql).
DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'login_domain') THEN
        CREATE DOMAIN login_domain AS varchar(80)
            CHECK (VALUE ~ '^[A-Za-z0-9_.-]{3,80}$');
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'phone_domain') THEN
        CREATE DOMAIN phone_domain AS varchar(30)
            CHECK (VALUE IS NULL OR VALUE ~ '^\+?[0-9\s\-()]{7,25}$');
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'email_domain') THEN
        CREATE DOMAIN email_domain AS varchar(120)
            CHECK (VALUE IS NULL OR VALUE ~ '^[^@\s]+@[^@\s]+\.[A-Za-zА-Яа-я]{2,}$');
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'appointment_status_domain') THEN
        CREATE DOMAIN appointment_status_domain AS varchar(20)
            CHECK (VALUE IN ('Ожидает', 'Подтверждена', 'Выполнена', 'Отменена'));
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'price_domain') THEN
        CREATE DOMAIN price_domain AS numeric(10,2) CHECK (VALUE >= 0);
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'duration_domain') THEN
        CREATE DOMAIN duration_domain AS smallint CHECK (VALUE BETWEEN 15 AND 180);
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'experience_domain') THEN
        CREATE DOMAIN experience_domain AS smallint CHECK (VALUE BETWEEN 0 AND 70);
    END IF;
END
$$;

-- Представление зависит от типов колонок — пересоздаём после миграции.
DROP VIEW IF EXISTS v_appointments;

-- ---------------------------------------------------------------------
-- users.login
-- ---------------------------------------------------------------------
DO $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM information_schema.columns
        WHERE table_schema = 'public' AND table_name = 'users'
          AND column_name = 'login'
          AND (domain_name IS NULL OR domain_name <> 'login_domain')
    ) THEN
        ALTER TABLE users DROP CONSTRAINT IF EXISTS ux_users_login;
        DROP INDEX IF EXISTS ux_users_login_lower;
        ALTER TABLE users ALTER COLUMN login TYPE login_domain;
        ALTER TABLE users ADD CONSTRAINT ux_users_login UNIQUE (login);
        CREATE UNIQUE INDEX ux_users_login_lower ON users (lower(login));
    END IF;
END
$$;

-- ---------------------------------------------------------------------
-- users.phone, users.email, barbers.phone, barbers.experience_years
-- ---------------------------------------------------------------------
DO $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM information_schema.columns
        WHERE table_schema = 'public' AND table_name = 'users'
          AND column_name = 'phone'
          AND (domain_name IS NULL OR domain_name <> 'phone_domain')
    ) THEN
        ALTER TABLE users ALTER COLUMN phone TYPE phone_domain;
    END IF;

    IF EXISTS (
        SELECT 1 FROM information_schema.columns
        WHERE table_schema = 'public' AND table_name = 'users'
          AND column_name = 'email'
          AND (domain_name IS NULL OR domain_name <> 'email_domain')
    ) THEN
        ALTER TABLE users ALTER COLUMN email TYPE email_domain;
    END IF;

    IF EXISTS (
        SELECT 1 FROM information_schema.columns
        WHERE table_schema = 'public' AND table_name = 'barbers'
          AND column_name = 'phone'
          AND (domain_name IS NULL OR domain_name <> 'phone_domain')
    ) THEN
        ALTER TABLE barbers ALTER COLUMN phone TYPE phone_domain;
    END IF;

    IF EXISTS (
        SELECT 1 FROM information_schema.columns
        WHERE table_schema = 'public' AND table_name = 'barbers'
          AND column_name = 'experience_years'
          AND (domain_name IS NULL OR domain_name <> 'experience_domain')
    ) THEN
        ALTER TABLE barbers ALTER COLUMN experience_years TYPE experience_domain;
    END IF;
END
$$;

-- ---------------------------------------------------------------------
-- services.price, services.duration_minutes
-- ---------------------------------------------------------------------
DO $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM information_schema.columns
        WHERE table_schema = 'public' AND table_name = 'services'
          AND column_name = 'price'
          AND (domain_name IS NULL OR domain_name <> 'price_domain')
    ) THEN
        ALTER TABLE services ALTER COLUMN price TYPE price_domain;
    END IF;

    IF EXISTS (
        SELECT 1 FROM information_schema.columns
        WHERE table_schema = 'public' AND table_name = 'services'
          AND column_name = 'duration_minutes'
          AND (domain_name IS NULL OR domain_name <> 'duration_domain')
    ) THEN
        ALTER TABLE services ALTER COLUMN duration_minutes TYPE duration_domain;
    END IF;
END
$$;

-- ---------------------------------------------------------------------
-- appointments: снимаем зависимые объекты, меняем типы, возвращаем всё.
-- ---------------------------------------------------------------------
DO $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM information_schema.columns
        WHERE table_schema = 'public' AND table_name = 'appointments'
          AND (
                (column_name = 'duration_minutes' AND (domain_name IS NULL OR domain_name <> 'duration_domain'))
             OR (column_name = 'price'            AND (domain_name IS NULL OR domain_name <> 'price_domain'))
             OR (column_name = 'status'           AND (domain_name IS NULL OR domain_name <> 'appointment_status_domain'))
          )
    ) THEN
        ALTER TABLE appointments DROP CONSTRAINT IF EXISTS ex_appointments_barber_slot;
        ALTER TABLE appointments DROP CONSTRAINT IF EXISTS ex_appointments_client_slot;
        ALTER TABLE appointments DROP CONSTRAINT IF EXISTS ck_appointments_working_hours;
        ALTER TABLE appointments DROP CONSTRAINT IF EXISTS ck_appointments_status;
        ALTER TABLE appointments DROP CONSTRAINT IF EXISTS appointments_duration_minutes_check;
        ALTER TABLE appointments DROP CONSTRAINT IF EXISTS appointments_price_check;
        ALTER TABLE appointments DROP COLUMN IF EXISTS ends_at;

        ALTER TABLE appointments ALTER COLUMN duration_minutes TYPE duration_domain;
        ALTER TABLE appointments ALTER COLUMN price TYPE price_domain;
        ALTER TABLE appointments ALTER COLUMN status TYPE appointment_status_domain;

        ALTER TABLE appointments
            ADD COLUMN ends_at timestamp(0)
            GENERATED ALWAYS AS (starts_at + make_interval(mins => duration_minutes::int)) STORED;

        ALTER TABLE appointments
            ADD CONSTRAINT ck_appointments_working_hours CHECK (
                starts_at + make_interval(mins => duration_minutes::int)
                    <= date_trunc('day', starts_at) + interval '20 hours'
            );

        ALTER TABLE appointments
            ADD CONSTRAINT ex_appointments_barber_slot
            EXCLUDE USING gist (
                barber_id WITH =,
                tsrange(starts_at, ends_at, '[)') WITH &&
            ) WHERE (status <> 'Отменена');

        ALTER TABLE appointments
            ADD CONSTRAINT ex_appointments_client_slot
            EXCLUDE USING gist (
                client_id WITH =,
                tsrange(starts_at, ends_at, '[)') WITH &&
            ) WHERE (status <> 'Отменена');
    END IF;
END
$$;

-- ---------------------------------------------------------------------
-- Возвращаем представление
-- ---------------------------------------------------------------------
CREATE OR REPLACE VIEW v_appointments AS
SELECT a.id,
       a.client_id,
       u.full_name      AS client_name,
       u.phone          AS client_phone,
       a.barber_id,
       b.full_name      AS barber_name,
       a.service_id,
       s.name           AS service_name,
       a.price,
       a.duration_minutes,
       a.starts_at,
       a.ends_at,
       a.status,
       a.comment,
       a.created_at
FROM appointments a
JOIN users    u ON u.id = a.client_id
JOIN barbers  b ON b.id = a.barber_id
JOIN services s ON s.id = a.service_id;

COMMIT;

-- Контроль: колонки, использующие домены
SELECT table_name, column_name, domain_name
FROM information_schema.columns
WHERE table_schema = 'public' AND domain_name IS NOT NULL
ORDER BY table_name, column_name;
