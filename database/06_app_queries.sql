-- =====================================================================
--  BarberBooking — запросы, используемые приложением для реализации
--  функционала. Параметры обозначены как @имя (Npgsql передаёт их
--  отдельно; в psql подставьте значения вручную).
-- =====================================================================

-- 1. Аутентификация: поиск пользователя по логину (регистронезависимо)
SELECT u.id, u.login, u.full_name, u.phone, u.email, u.role_id, r.code, r.name,
       u.is_active, u.created_at, u.password_salt, u.password_hash
FROM users u
JOIN roles r ON r.id = u.role_id
WHERE lower(u.login) = lower(@login);

-- 2. Список пользователей с поиском по нескольким полям и фильтром по роли
SELECT u.id, u.login, u.full_name, u.phone, u.email, u.role_id, r.name, u.is_active
FROM users u
JOIN roles r ON r.id = u.role_id
WHERE (u.full_name ILIKE @q OR u.login ILIKE @q OR coalesce(u.phone, '') ILIKE @q
       OR coalesce(u.email, '') ILIKE @q)
  AND (@role IS NULL OR u.role_id = @role)
ORDER BY r.id, u.full_name;

-- 3. Барберы: поиск по имени, телефону, специализации + сортировка
SELECT b.id, b.full_name, b.phone, b.specialization, b.experience_years, b.is_active,
       (SELECT count(*) FROM appointments a WHERE a.barber_id = b.id) AS appointment_count
FROM barbers b
WHERE (b.full_name ILIKE @q OR coalesce(b.phone, '') ILIKE @q
       OR coalesce(b.specialization, '') ILIKE @q)
  AND (@include_inactive OR b.is_active)
ORDER BY b.full_name;                    -- или experience_years DESC / appointment_count DESC

-- 4. Услуги: поиск по названию и описанию
SELECT s.id, s.name, s.description, s.price, s.duration_minutes, s.is_active,
       (SELECT count(*) FROM appointments a WHERE a.service_id = s.id) AS appointment_count
FROM services s
WHERE (s.name ILIKE @q OR coalesce(s.description, '') ILIKE @q)
  AND (@include_inactive OR s.is_active)
ORDER BY s.name;                         -- или price / duration_minutes / appointment_count

-- 5. Журнал записей: поиск по нескольким полям, фильтры, сортировка
SELECT a.id, a.client_id, u.full_name AS client_name, u.phone,
       a.barber_id, b.full_name AS barber_name,
       a.service_id, s.name AS service_name,
       a.price, a.duration_minutes, a.starts_at, a.ends_at, a.status, a.comment
FROM appointments a
JOIN users    u ON u.id = a.client_id
JOIN barbers  b ON b.id = a.barber_id
JOIN services s ON s.id = a.service_id
WHERE (@role <> 3 OR a.client_id = @user_id)              -- клиент видит только свои
  AND (@status IS NULL OR a.status = @status)
  AND (@date IS NULL OR a.starts_at::date = @date)
  AND (@barber IS NULL OR a.barber_id = @barber)
  AND (@past OR @date IS NOT NULL OR a.starts_at >= date_trunc('day', localtimestamp))
  AND (u.full_name ILIKE @q OR b.full_name ILIKE @q OR s.name ILIKE @q
       OR coalesce(u.phone, '') ILIKE @q OR coalesce(a.comment, '') ILIKE @q)
ORDER BY a.starts_at ASC, b.full_name ASC                 -- вариант сортировки из белого списка
LIMIT @limit;

-- 6. Свободные слоты барбера на дату (занятые интервалы)
SELECT starts_at, ends_at
FROM appointments
WHERE barber_id = @barber
  AND status <> 'Отменена'
  AND (@exclude_id = 0 OR id <> @exclude_id)
  AND starts_at::date = @date
ORDER BY starts_at;

-- 7. Проверка конфликтов перед сохранением (внутри транзакции)
SELECT
    EXISTS (SELECT 1 FROM appointments
            WHERE barber_id = @barber AND status <> 'Отменена' AND id <> @exclude_id
              AND tsrange(starts_at, ends_at) && tsrange(@start, @end)) AS barber_busy,
    EXISTS (SELECT 1 FROM appointments
            WHERE client_id = @client AND status <> 'Отменена' AND id <> @exclude_id
              AND tsrange(starts_at, ends_at) && tsrange(@start, @end)) AS client_busy;

-- 8. Создание записи (цена и длительность фиксируются из услуги)
INSERT INTO appointments (client_id, barber_id, service_id, starts_at,
                          duration_minutes, price, status, comment, created_by)
VALUES (@client, @barber, @service, @start, @duration, @price, @status, @comment, @created_by)
RETURNING id;

-- 9. Изменение записи
UPDATE appointments
SET client_id = @client, barber_id = @barber, service_id = @service,
    starts_at = @start, duration_minutes = @duration, price = @price,
    status = @status, comment = @comment
WHERE id = @id;

-- 10. Смена статуса и отмена
UPDATE appointments SET status = @status WHERE id = @id;

UPDATE appointments
SET status = 'Отменена'
WHERE id = @id AND status IN ('Ожидает', 'Подтверждена')
  AND (@role <> 3 OR client_id = @user_id);

-- 11. Удаление (только администратор проверяется в приложении)
DELETE FROM appointments WHERE id = @id;

-- 12. Показатели панели управления
SELECT
    count(*) FILTER (WHERE starts_at::date = current_date AND status <> 'Отменена') AS today_total,
    count(*) FILTER (WHERE status = 'Ожидает' AND starts_at >= localtimestamp(0)) AS pending,
    count(*) FILTER (WHERE starts_at >= localtimestamp(0)
                      AND status IN ('Ожидает', 'Подтверждена')) AS upcoming,
    coalesce(sum(price) FILTER (WHERE starts_at::date = current_date
                                AND status <> 'Отменена'), 0) AS today_revenue
FROM appointments
WHERE (@role <> 3 OR client_id = @user_id);

-- 13. Проверка использования доменов
SELECT table_name, column_name, domain_name
FROM information_schema.columns
WHERE table_schema = 'public' AND domain_name IS NOT NULL
ORDER BY table_name, column_name;

-- 14. Проверка отсутствия пересечений (должно быть 0 строк)
SELECT a1.id, a2.id, a1.barber_id, a1.starts_at
FROM appointments a1
JOIN appointments a2
  ON a1.barber_id = a2.barber_id AND a1.id < a2.id
 AND tsrange(a1.starts_at, a1.ends_at) && tsrange(a2.starts_at, a2.ends_at)
WHERE a1.status <> 'Отменена' AND a2.status <> 'Отменена';
