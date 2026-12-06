-- =====================================================================
--  BarberBooking — макросы базы данных (автоматизированные операции)
--  Макрос — именованная серверная функция, которая за один вызов
--  выполняет последовательность действий и фиксирует результат в журнале.
--  Скрипт идемпотентен: повторный запуск безопасен.
-- =====================================================================

BEGIN;

-- Журнал выполнения макросов: кто, когда, что и сколько изменил.
CREATE TABLE IF NOT EXISTS macro_log (
    id          bigint       GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    macro_code  varchar(40)  NOT NULL,
    title       varchar(120) NOT NULL,
    params      varchar(200),
    affected    integer      NOT NULL DEFAULT 0,
    actor       varchar(80)  NOT NULL DEFAULT current_user,
    executed_at timestamptz  NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS ix_macro_log_executed_at ON macro_log (executed_at DESC);

-- ---------------------------------------------------------------------
-- Макрос 1. Подтвердить все будущие ожидающие записи.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION bb_macro_confirm_pending()
RETURNS integer
LANGUAGE plpgsql
AS $$
DECLARE
    v_count integer;
BEGIN
    UPDATE appointments
       SET status = 'Подтверждена'
     WHERE status = 'Ожидает'
       AND starts_at >= localtimestamp(0);

    GET DIAGNOSTICS v_count = ROW_COUNT;

    INSERT INTO macro_log (macro_code, title, params, affected, actor)
    VALUES ('confirm_pending', 'Подтверждение ожидающих записей', 'все будущие', v_count, current_user);

    RETURN v_count;
END;
$$;

COMMENT ON FUNCTION bb_macro_confirm_pending() IS
    'Макрос: подтверждает все будущие записи со статусом «Ожидает» и пишет результат в macro_log.';

-- ---------------------------------------------------------------------
-- Макрос 2. Закрыть прошедшие подтверждённые визиты (статус «Выполнена»).
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION bb_macro_close_past()
RETURNS integer
LANGUAGE plpgsql
AS $$
DECLARE
    v_count integer;
BEGIN
    UPDATE appointments
       SET status = 'Выполнена'
     WHERE status = 'Подтверждена'
       AND ends_at < localtimestamp(0);

    GET DIAGNOSTICS v_count = ROW_COUNT;

    INSERT INTO macro_log (macro_code, title, params, affected, actor)
    VALUES ('close_past', 'Закрытие прошедших визитов', 'все прошедшие', v_count, current_user);

    RETURN v_count;
END;
$$;

COMMENT ON FUNCTION bb_macro_close_past() IS
    'Макрос: переводит прошедшие подтверждённые записи в статус «Выполнена».';

-- ---------------------------------------------------------------------
-- Макрос 3. Индексация цен активных услуг на заданный процент.
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION bb_macro_index_prices(p_percent numeric)
RETURNS integer
LANGUAGE plpgsql
AS $$
DECLARE
    v_count integer;
BEGIN
    IF p_percent IS NULL OR p_percent <= 0 OR p_percent > 50 THEN
        RAISE EXCEPTION 'Процент индексации должен быть больше 0 и не более 50.';
    END IF;

    UPDATE services
       SET price = round(price * (1 + p_percent / 100.0), 2)
     WHERE is_active;

    GET DIAGNOSTICS v_count = ROW_COUNT;

    INSERT INTO macro_log (macro_code, title, params, affected, actor)
    VALUES ('index_prices', 'Индексация цен активных услуг',
            'percent=' || trim(to_char(p_percent, 'FM999990.99')), v_count, current_user);

    RETURN v_count;
END;
$$;

COMMENT ON FUNCTION bb_macro_index_prices(numeric) IS
    'Макрос: увеличивает цены активных услуг на p_percent (0 < p_percent <= 50).';

COMMIT;

-- Контрольный вывод
SELECT 'Макросов создано' AS check, count(*) AS total
FROM pg_proc
WHERE proname IN ('bb_macro_confirm_pending', 'bb_macro_close_past', 'bb_macro_index_prices');
