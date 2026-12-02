-- =====================================================================
--  BarberBooking — аналитические запросы для отчёта и защиты
--  Выполнять в базе barberbooking (psql или pgAdmin → Query Tool)
-- =====================================================================

-- 1. Журнал записей с расшифровкой справочников
SELECT a.id,
       a.starts_at,
       a.ends_at,
       u.full_name  AS client,
       b.full_name  AS barber,
       s.name       AS service,
       a.price,
       a.status
FROM appointments a
JOIN users    u ON u.id = a.client_id
JOIN barbers  b ON b.id = a.barber_id
JOIN services s ON s.id = a.service_id
ORDER BY a.starts_at, b.full_name;

-- 2. Расписание на сегодня
SELECT a.starts_at::time AS time,
       b.full_name       AS barber,
       u.full_name       AS client,
       s.name            AS service,
       a.status
FROM appointments a
JOIN users    u ON u.id = a.client_id
JOIN barbers  b ON b.id = a.barber_id
JOIN services s ON s.id = a.service_id
WHERE a.starts_at::date = current_date
ORDER BY a.starts_at;

-- 3. Загрузка барберов: количество записей и выручка (без отменённых)
SELECT b.full_name,
       count(a.id)                                              AS appointments,
       count(a.id) FILTER (WHERE a.status = 'Выполнена')        AS completed,
       coalesce(sum(a.price) FILTER (WHERE a.status = 'Выполнена'), 0) AS revenue
FROM barbers b
LEFT JOIN appointments a ON a.barber_id = b.id
GROUP BY b.id, b.full_name
ORDER BY revenue DESC, appointments DESC;

-- 4. Выручка по дням за последние 14 дней (только выполненные)
SELECT a.starts_at::date          AS day,
       count(*)                   AS completed,
       sum(a.price)               AS revenue
FROM appointments a
WHERE a.status = 'Выполнена'
  AND a.starts_at >= current_date - 14
GROUP BY a.starts_at::date
ORDER BY day DESC;

-- 5. Распределение записей по статусам
SELECT status,
       count(*)                                        AS total,
       round(100.0 * count(*) / sum(count(*)) OVER (), 1) AS percent
FROM appointments
GROUP BY status
ORDER BY total DESC;

-- 6. Популярные услуги
SELECT s.name,
       count(a.id)                          AS times_booked,
       coalesce(sum(a.price), 0)             AS total_revenue,
       round(avg(s.duration_minutes), 1)     AS avg_duration
FROM services s
LEFT JOIN appointments a ON a.service_id = s.id AND a.status <> 'Отменена'
GROUP BY s.id, s.name
ORDER BY times_booked DESC, total_revenue DESC;

-- 7. Клиенты: число визитов и сумма (без отменённых)
SELECT u.full_name,
       u.phone,
       count(a.id)                                        AS visits,
       coalesce(sum(a.price) FILTER (WHERE a.status = 'Выполнена'), 0) AS spent
FROM users u
LEFT JOIN appointments a ON a.client_id = u.id AND a.status <> 'Отменена'
WHERE u.role_id = 3
GROUP BY u.id, u.full_name, u.phone
ORDER BY spent DESC, visits DESC;

-- 8. Свободные слоты барбера на конкретную дату (пример: 10.12.2026, барбер №1)
--    В приложении слоты рассчитываются с учётом длительности услуги.
WITH slots AS (
    SELECT generate_series(
               date '2026-12-10' + time '09:00',
               date '2026-12-10' + time '19:30',
               interval '30 minutes') AS slot
),
busy AS (
    SELECT tsrange(starts_at, ends_at) AS period
    FROM appointments
    WHERE barber_id = 1
      AND status <> 'Отменена'
      AND starts_at::date = date '2026-12-10'
)
SELECT s.slot
FROM slots s
WHERE NOT EXISTS (
    SELECT 1 FROM busy b
    WHERE b.period && tsrange(s.slot, s.slot + interval '60 minutes')
)
ORDER BY s.slot;

-- 9. Контроль целостности: пересечения у одного барбера (должно быть 0 строк)
SELECT a1.id AS appointment_1, a2.id AS appointment_2, a1.barber_id, a1.starts_at
FROM appointments a1
JOIN appointments a2
  ON a1.barber_id = a2.barber_id
 AND a1.id < a2.id
 AND tsrange(a1.starts_at, a1.ends_at) && tsrange(a2.starts_at, a2.ends_at)
WHERE a1.status <> 'Отменена' AND a2.status <> 'Отменена';

-- 10. Размер таблиц и индексов
SELECT relname AS object,
       pg_size_pretty(pg_total_relation_size(c.oid)) AS size
FROM pg_class c
JOIN pg_namespace n ON n.oid = c.relnamespace
WHERE n.nspname = 'public' AND c.relkind IN ('r', 'v', 'i')
ORDER BY pg_total_relation_size(c.oid) DESC;
