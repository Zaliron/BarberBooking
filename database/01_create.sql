-- =====================================================================
--  BarberBooking — создание структуры базы данных (PostgreSQL 18)
--  База: barberbooking   СУБД: PostgreSQL 18 (Postgres.app, macOS)
--  Скрипт идемпотентен: повторный запуск не уничтожает данные.
-- =====================================================================

SET client_min_messages TO warning;

-- Расширение btree_gist нужно для EXCLUDE-ограничений (защита от пересечений)
CREATE EXTENSION IF NOT EXISTS btree_gist;

BEGIN;

-- ---------------------------------------------------------------------
-- Домены (допустимые значения на уровне СУБД)
-- ---------------------------------------------------------------------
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
        CREATE DOMAIN price_domain AS numeric(10,2)
            CHECK (VALUE >= 0);
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'duration_domain') THEN
        CREATE DOMAIN duration_domain AS smallint
            CHECK (VALUE BETWEEN 15 AND 180);
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'experience_domain') THEN
        CREATE DOMAIN experience_domain AS smallint
            CHECK (VALUE BETWEEN 0 AND 70);
    END IF;
END
$$;


-- ---------------------------------------------------------------------
-- Справочник ролей доступа
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS roles (
    id          smallint     PRIMARY KEY,
    code        varchar(20)  NOT NULL UNIQUE,
    name        varchar(60)  NOT NULL UNIQUE
);

INSERT INTO roles (id, code, name) VALUES
    (1, 'admin',   'Администратор'),
    (2, 'manager', 'Менеджер'),
    (3, 'client',  'Клиент')
ON CONFLICT (id) DO UPDATE SET code = EXCLUDED.code, name = EXCLUDED.name;

-- ---------------------------------------------------------------------
-- Пользователи системы (пароли — PBKDF2-SHA256, соль на пользователя)
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS users (
    id            bigint       GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    login         login_domain NOT NULL,
    full_name     varchar(120) NOT NULL,
    phone         phone_domain,
    email         email_domain,
    password_hash bytea        NOT NULL,
    password_salt bytea        NOT NULL,
    role_id       smallint     NOT NULL REFERENCES roles (id) ON UPDATE CASCADE,
    is_active     boolean      NOT NULL DEFAULT true,
    created_at    timestamptz  NOT NULL DEFAULT now(),
    CONSTRAINT ux_users_login UNIQUE (login),
    CONSTRAINT ck_users_login_fmt CHECK (login ~ '^[A-Za-z0-9_.-]{3,80}$'),
    CONSTRAINT ck_users_fullname CHECK (length(btrim(full_name)) >= 2),
    CONSTRAINT ck_users_hash_len CHECK (octet_length(password_hash) = 32),
    CONSTRAINT ck_users_salt_len CHECK (octet_length(password_salt) = 16)
);

-- Логин не должен различаться только регистром
CREATE UNIQUE INDEX IF NOT EXISTS ux_users_login_lower ON users (lower(login));
CREATE INDEX IF NOT EXISTS ix_users_role ON users (role_id);

-- ---------------------------------------------------------------------
-- Барберы
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS barbers (
    id              bigint       GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    full_name       varchar(120) NOT NULL,
    phone           phone_domain,
    specialization  varchar(120),
    experience_years experience_domain NOT NULL DEFAULT 0 CHECK (experience_years BETWEEN 0 AND 70),
    is_active       boolean      NOT NULL DEFAULT true,
    created_at      timestamptz  NOT NULL DEFAULT now(),
    CONSTRAINT ux_barbers_name UNIQUE (full_name),
    CONSTRAINT ck_barbers_name CHECK (length(btrim(full_name)) >= 2)
);

-- ---------------------------------------------------------------------
-- Услуги (цена и длительность фиксируются в записи на момент брони)
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS services (
    id               bigint        GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    name             varchar(120)  NOT NULL,
    description      varchar(300),
    price            price_domain NOT NULL CHECK (price > 0),
    duration_minutes duration_domain NOT NULL DEFAULT 60 CHECK (duration_minutes BETWEEN 15 AND 180),
    is_active        boolean       NOT NULL DEFAULT true,
    CONSTRAINT ux_services_name UNIQUE (name)
);

-- ---------------------------------------------------------------------
-- Записи на приём
--   starts_at — локальное время барбершопа (timestamp без часового пояса),
--   сетка слотов — каждые 30 минут, рабочий день 09:00–20:00.
--   ends_at вычисляется автоматически из длительности услуги.
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS appointments (
    id               bigint        GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    client_id        bigint        NOT NULL REFERENCES users (id)    ON DELETE RESTRICT,
    barber_id        bigint        NOT NULL REFERENCES barbers (id)  ON DELETE RESTRICT,
    service_id       bigint        NOT NULL REFERENCES services (id) ON DELETE RESTRICT,
    starts_at        timestamp(0)  NOT NULL,
    duration_minutes duration_domain NOT NULL CHECK (duration_minutes BETWEEN 15 AND 180),
    price            price_domain NOT NULL CHECK (price >= 0),
    status           appointment_status_domain NOT NULL DEFAULT 'Ожидает',
    comment          varchar(300),
    created_by       bigint        REFERENCES users (id) ON DELETE SET NULL,
    created_at       timestamptz   NOT NULL DEFAULT now(),
    updated_at       timestamptz   NOT NULL DEFAULT now(),
    ends_at          timestamp(0)  GENERATED ALWAYS AS (starts_at + make_interval(mins => duration_minutes::int)) STORED,
    CONSTRAINT ck_appointments_status CHECK (status IN ('Ожидает', 'Подтверждена', 'Выполнена', 'Отменена')),
    CONSTRAINT ck_appointments_slot CHECK (
        extract(minute FROM starts_at) IN (0, 30)
        AND extract(second FROM starts_at) = 0
        AND extract(hour FROM starts_at) BETWEEN 9 AND 19
    ),
    CONSTRAINT ck_appointments_working_hours CHECK (
        starts_at + make_interval(mins => duration_minutes::int)
            <= date_trunc('day', starts_at) + interval '20 hours'
    )
);

-- Защита от двойной записи: один барбер не может вести два приёма одновременно
DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'ex_appointments_barber_slot') THEN
        ALTER TABLE appointments
            ADD CONSTRAINT ex_appointments_barber_slot
            EXCLUDE USING gist (
                barber_id WITH =,
                tsrange(starts_at, ends_at, '[)') WITH &&
            ) WHERE (status <> 'Отменена');
    END IF;
END
$$;

-- Клиент также не может быть записан на два приёма одновременно
DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'ex_appointments_client_slot') THEN
        ALTER TABLE appointments
            ADD CONSTRAINT ex_appointments_client_slot
            EXCLUDE USING gist (
                client_id WITH =,
                tsrange(starts_at, ends_at, '[)') WITH &&
            ) WHERE (status <> 'Отменена');
    END IF;
END
$$;

CREATE INDEX IF NOT EXISTS ix_appointments_starts_at ON appointments (starts_at);
CREATE INDEX IF NOT EXISTS ix_appointments_status    ON appointments (status);
CREATE INDEX IF NOT EXISTS ix_appointments_client    ON appointments (client_id, starts_at DESC);
CREATE INDEX IF NOT EXISTS ix_appointments_barber    ON appointments (barber_id, starts_at);

-- ---------------------------------------------------------------------
-- Автоматическое обновление updated_at
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_touch_updated_at() RETURNS trigger
LANGUAGE plpgsql AS $$
BEGIN
    NEW.updated_at := now();
    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_appointments_touch ON appointments;
CREATE TRIGGER trg_appointments_touch
    BEFORE UPDATE ON appointments
    FOR EACH ROW EXECUTE FUNCTION fn_touch_updated_at();

-- ---------------------------------------------------------------------
-- Представление для отчётов и экспорта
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

-- Проверка результата
SELECT 'Таблиц создано' AS check, count(*) AS total
FROM information_schema.tables
WHERE table_schema = 'public' AND table_type = 'BASE TABLE';
