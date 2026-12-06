-- =====================================================================
--  BarberBooking — настройка SQL-сервера для учебного проекта
--  Применяет параметры уровня базы данных (не требует перезапуска):
--    * часовой пояс барбершопа;
--    * ограничения времени выполнения и простоя;
--    * журналирование медленных запросов (если разрешено администратором).
--  Запуск:
--    psql -d barberbooking -f database/09_server_setup.sql
-- =====================================================================

\set ON_ERROR_STOP on

-- Часовой пояс: Екатеринбург (UTC+5), как в расписании барбершопа.
ALTER DATABASE barberbooking SET timezone = 'Asia/Yekaterinburg';

-- Защита от «зависших» запросов и транзакций.
ALTER DATABASE barberbooking SET statement_timeout = '30s';
ALTER DATABASE barberbooking SET idle_in_transaction_session_timeout = '60s';
ALTER DATABASE barberbooking SET lock_timeout = '5s';

-- Медленные запросы длиннее 500 мс попадут в журнал сервера.
ALTER DATABASE barberbooking SET log_min_duration_statement = 500;

-- Параметры соединения приложения.
ALTER DATABASE barberbooking SET application_name = 'BarberBooking';

-- Контроль текущих настроек.
SELECT name, setting, source
FROM pg_settings
WHERE name IN ('TimeZone', 'statement_timeout', 'idle_in_transaction_session_timeout',
               'lock_timeout', 'log_min_duration_statement', 'max_connections',
               'shared_buffers', 'work_mem')
ORDER BY name;
