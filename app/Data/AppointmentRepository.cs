using System;
using System.Collections.Generic;
using System.Linq;
using BarberBooking.Infrastructure;
using BarberBooking.Models;
using BarberBooking.Services;
using Npgsql;
using NpgsqlTypes;

namespace BarberBooking.Data;

/// <summary>Записи на приём: поиск, создание, изменение, отмена, проверка конфликтов.</summary>
public static class AppointmentRepository
{
    private const string SelectSql = @"
SELECT a.id, a.client_id, u.full_name, u.phone, a.barber_id, b.full_name, a.service_id, s.name,
       a.price, a.duration_minutes, a.starts_at, a.ends_at, a.status, a.comment, a.created_at
FROM appointments a
JOIN users u ON u.id = a.client_id
JOIN barbers b ON b.id = a.barber_id
JOIN services s ON s.id = a.service_id";

    private static Appointment Map(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetInt64(0),
        ClientId = reader.GetInt64(1),
        ClientName = reader.GetString(2),
        ClientPhone = reader.IsDBNull(3) ? null : reader.GetString(3),
        BarberId = reader.GetInt64(4),
        BarberName = reader.GetString(5),
        ServiceId = reader.GetInt64(6),
        ServiceName = reader.GetString(7),
        Price = reader.GetDecimal(8),
        DurationMinutes = reader.GetInt16(9),
        StartsAt = reader.GetDateTime(10),
        EndsAt = reader.GetDateTime(11),
        Status = reader.GetString(12),
        Comment = reader.IsDBNull(13) ? null : reader.GetString(13),
        CreatedAt = reader.GetDateTime(14)
    };

    private static readonly Dictionary<string, string> SortColumns = new()
    {
        ["date_asc"] = "a.starts_at ASC, b.full_name ASC",
        ["date_desc"] = "a.starts_at DESC, b.full_name ASC",
        ["barber"] = "b.full_name ASC, a.starts_at ASC",
        ["client"] = "u.full_name ASC, a.starts_at ASC",
        ["price_desc"] = "a.price DESC, a.starts_at ASC",
        ["status"] = "a.status ASC, a.starts_at ASC"
    };

    public static Appointment? GetById(long id)
        => Db.QueryFirst(SelectSql + " WHERE a.id = @id", Map, Db.BigInt("@id", id));

    public static List<Appointment> Search(UserAccount actor, AppointmentFilter filter)
    {
        var order = SortColumns.TryGetValue(filter.Sort, out var column) ? column : SortColumns["date_asc"];
        var status = string.IsNullOrWhiteSpace(filter.Status) || filter.Status == "Все" ? null : filter.Status;

        var sql = SelectSql + $@"
WHERE (@role <> 3 OR a.client_id = @uid)
  AND (@status IS NULL OR a.status = @status)
  AND (@date IS NULL OR a.starts_at::date = @date)
  AND (@barber IS NULL OR a.barber_id = @barber)
  AND (@client IS NULL OR a.client_id = @client)
  AND (@past OR @date IS NOT NULL OR a.starts_at >= date_trunc('day', localtimestamp))
  AND (u.full_name ILIKE @q ESCAPE '\'
       OR b.full_name ILIKE @q ESCAPE '\'
       OR s.name ILIKE @q ESCAPE '\'
       OR coalesce(u.phone, '') ILIKE @q ESCAPE '\'
       OR coalesce(a.comment, '') ILIKE @q ESCAPE '\')
ORDER BY {order}
LIMIT @limit";

        return Db.Query(sql, Map,
            Db.Int("@role", actor.RoleId),
            Db.BigInt("@uid", actor.Id),
            Db.Text("@status", status),
            Db.Date("@date", filter.Date),
            Db.BigInt("@barber", filter.BarberId),
            Db.BigInt("@client", filter.ClientId),
            Db.Bool("@past", filter.IncludePast),
            Db.Text("@q", Db.LikePattern(filter.Search)),
            Db.Int("@limit", filter.Limit));
    }

    public static List<Appointment> Upcoming(UserAccount actor, int limit)
        => Db.Query(SelectSql + @"
WHERE a.starts_at >= localtimestamp(0)
  AND a.status IN ('Ожидает', 'Подтверждена')
  AND (@role <> 3 OR a.client_id = @uid)
ORDER BY a.starts_at ASC
LIMIT @limit", Map,
            Db.Int("@role", actor.RoleId),
            Db.BigInt("@uid", actor.Id),
            Db.Int("@limit", limit));

    /// <summary>Свободные слоты барбера на указанную дату (шаг 30 минут, 09:00–20:00).</summary>
    public static List<DateTime> GetFreeSlots(long barberId, DateTime date, int durationMinutes,
        long excludeAppointmentId = 0)
    {
        var busy = Db.Query(
            @"SELECT starts_at, ends_at FROM appointments
              WHERE barber_id = @b AND status <> 'Отменена'
                AND (@exclude = 0 OR id <> @exclude)
                AND starts_at::date = @date",
            reader => (Start: reader.GetDateTime(0), End: reader.GetDateTime(1)),
            Db.BigInt("@b", barberId),
            Db.BigInt("@exclude", excludeAppointmentId),
            Db.Date("@date", date));

        var result = new List<DateTime>();
        var dayStart = date.Date.AddHours(9);
        var dayEnd = date.Date.AddHours(20);

        for (var slot = dayStart; slot < dayEnd; slot = slot.AddMinutes(30))
        {
            var end = slot.AddMinutes(durationMinutes);
            if (end > dayEnd) break;
            if (slot <= DateTime.Now) continue;
            if (busy.Any(interval => slot < interval.End && end > interval.Start)) continue;

            result.Add(slot);
        }

        return result;
    }

    public static long Create(UserAccount actor, long clientId, long barberId, long serviceId,
        DateTime startsAt, string? status, string? comment)
    {
        if (actor.IsClient && clientId != actor.Id)
            throw new ValidationException("Клиент может записываться только на себя.");

        if (actor.IsClient)
            status = AppointmentStatus.Pending;

        status = string.IsNullOrWhiteSpace(status) ? AppointmentStatus.Pending : status;
        if (status is not (AppointmentStatus.Pending or AppointmentStatus.Confirmed))
            throw new ValidationException("Новая запись может быть только «Ожидает» или «Подтверждена».");

        if (!UserRepository.IsActiveClient(clientId))
            throw new ValidationException("Клиент не найден или заблокирован.");

        var barber = BarberRepository.GetById(barberId)
            ?? throw new ValidationException("Барбер не найден.");
        if (!barber.IsActive)
            throw new ValidationException("Барбер не принимает новые записи.");

        var service = ServiceRepository.GetById(serviceId)
            ?? throw new ValidationException("Услуга не найдена.");
        if (!service.IsActive)
            throw new ValidationException("Услуга недоступна для записи.");

        Validator.AppointmentTime(startsAt, service.DurationMinutes, requireFuture: true);
        comment = NullIfEmpty(Validator.OptionalText(comment, 300, "Комментарий"));

        using var connection = Db.Open();
        using var transaction = connection.BeginTransaction();

        EnsureNoConflict(connection, transaction, barberId, clientId, startsAt, service.DurationMinutes, 0);

        long id;
        using (var command = new NpgsqlCommand(@"
INSERT INTO appointments (client_id, barber_id, service_id, starts_at, duration_minutes, price,
                          status, comment, created_by)
VALUES (@client, @barber, @service, @start, @duration, @price, @status, @comment, @created_by)
RETURNING id", connection, transaction))
        {
            command.Parameters.Add(Db.BigInt("@client", clientId));
            command.Parameters.Add(Db.BigInt("@barber", barberId));
            command.Parameters.Add(Db.BigInt("@service", serviceId));
            command.Parameters.Add(Db.Timestamp("@start", startsAt));
            command.Parameters.Add(Db.SmallInt("@duration", service.DurationMinutes));
            command.Parameters.Add(Db.Numeric("@price", service.Price));
            command.Parameters.Add(Db.Text("@status", status));
            command.Parameters.Add(Db.Text("@comment", comment));
            command.Parameters.Add(Db.BigInt("@created_by", actor.Id));
            id = Convert.ToInt64(command.ExecuteScalar());
        }

        transaction.Commit();
        Logger.Info($"{actor.Login} создал запись id={id}: клиент {clientId}, барбер {barberId}, {startsAt:dd.MM.yyyy HH:mm}");
        return id;
    }

    public static void Update(UserAccount actor, long id, long clientId, long barberId, long serviceId,
        DateTime startsAt, string status, string? comment)
    {
        var current = GetById(id) ?? throw new ValidationException("Запись не найдена.");

        if (actor.IsClient)
        {
            if (current.ClientId != actor.Id)
                throw new ValidationException("Можно изменять только свои записи.");
            if (current.Status != AppointmentStatus.Pending)
                throw new ValidationException(
                    "Изменять можно только записи со статусом «Ожидает». Для отмены используйте кнопку «Отменить».");

            clientId = actor.Id;
            status = current.Status;
        }

        if (current.Status is AppointmentStatus.Completed or AppointmentStatus.Cancelled)
            throw new ValidationException("Завершённые и отменённые записи нельзя редактировать.");

        if (!UserRepository.IsActiveClient(clientId))
            throw new ValidationException("Клиент не найден или заблокирован.");

        var barber = BarberRepository.GetById(barberId)
            ?? throw new ValidationException("Барбер не найден.");
        if (!barber.IsActive)
            throw new ValidationException("Барбер не принимает новые записи.");

        var service = ServiceRepository.GetById(serviceId)
            ?? throw new ValidationException("Услуга не найдена.");
        if (!service.IsActive)
            throw new ValidationException("Услуга недоступна для записи.");

        status = string.IsNullOrWhiteSpace(status) ? current.Status : status;
        if (status != current.Status && !BookingRules.CanTransition(current.Status, status, actor))
            throw new ValidationException($"Недопустимый переход статуса: «{current.Status}» → «{status}».");

        var timeChanged = startsAt != current.StartsAt;
        Validator.AppointmentTime(startsAt, service.DurationMinutes, requireFuture: timeChanged);
        comment = NullIfEmpty(Validator.OptionalText(comment, 300, "Комментарий"));

        using var connection = Db.Open();
        using var transaction = connection.BeginTransaction();

        EnsureNoConflict(connection, transaction, barberId, clientId, startsAt,
            service.DurationMinutes, id);

        using (var command = new NpgsqlCommand(@"
UPDATE appointments
SET client_id = @client, barber_id = @barber, service_id = @service, starts_at = @start,
    duration_minutes = @duration, price = @price, status = @status, comment = @comment
WHERE id = @id", connection, transaction))
        {
            command.Parameters.Add(Db.BigInt("@client", clientId));
            command.Parameters.Add(Db.BigInt("@barber", barberId));
            command.Parameters.Add(Db.BigInt("@service", serviceId));
            command.Parameters.Add(Db.Timestamp("@start", startsAt));
            command.Parameters.Add(Db.SmallInt("@duration", service.DurationMinutes));
            command.Parameters.Add(Db.Numeric("@price", service.Price));
            command.Parameters.Add(Db.Text("@status", status));
            command.Parameters.Add(Db.Text("@comment", comment));
            command.Parameters.Add(Db.BigInt("@id", id));

            if (command.ExecuteNonQuery() == 0)
                throw new ValidationException("Запись не найдена.");
        }

        transaction.Commit();
        Logger.Info($"{actor.Login} изменил запись id={id}");
    }

    public static void ChangeStatus(UserAccount actor, long id, string newStatus)
    {
        if (actor.IsClient)
            throw new ValidationException("Клиент может только отменить свою запись.");

        var current = GetById(id) ?? throw new ValidationException("Запись не найдена.");
        if (current.Status == newStatus) return;

        if (!BookingRules.CanTransition(current.Status, newStatus, actor))
            throw new ValidationException($"Недопустимый переход статуса: «{current.Status}» → «{newStatus}».");

        Db.Execute("UPDATE appointments SET status = @status WHERE id = @id",
            Db.Text("@status", newStatus), Db.BigInt("@id", id));

        Logger.Info($"{actor.Login} изменил статус записи id={id}: {current.Status} → {newStatus}");
    }

    public static void Cancel(UserAccount actor, long id)
    {
        var current = GetById(id) ?? throw new ValidationException("Запись не найдена.");

        if (actor.IsClient && current.ClientId != actor.Id)
            throw new ValidationException("Можно отменить только свою запись.");

        if (current.Status is not (AppointmentStatus.Pending or AppointmentStatus.Confirmed))
            throw new ValidationException("Отменить можно только ожидающую или подтверждённую запись.");

        var sql = "UPDATE appointments SET status = 'Отменена' WHERE id = @id " +
                  "AND status IN ('Ожидает', 'Подтверждена')";
        var parameters = new List<NpgsqlParameter> { Db.BigInt("@id", id) };

        if (actor.IsClient)
        {
            sql += " AND client_id = @client";
            parameters.Add(Db.BigInt("@client", actor.Id));
        }

        if (Db.Execute(sql, parameters.ToArray()) == 0)
            throw new ValidationException("Запись уже нельзя отменить — обновите список.");

        Logger.Info($"{actor.Login} отменил запись id={id}");
    }

    public static void Delete(UserAccount actor, long id)
    {
        if (!actor.IsAdmin)
            throw new ValidationException("Удалять записи может только администратор.");

        if (Db.Execute("DELETE FROM appointments WHERE id = @id", Db.BigInt("@id", id)) == 0)
            throw new ValidationException("Запись не найдена.");

        Logger.Info($"{actor.Login} удалил запись id={id}");
    }

    private static void EnsureNoConflict(NpgsqlConnection connection, NpgsqlTransaction transaction,
        long barberId, long clientId, DateTime startsAt, int durationMinutes, long excludeId)
    {
        using var command = new NpgsqlCommand(@"
SELECT
    EXISTS (SELECT 1 FROM appointments
            WHERE barber_id = @barber AND status <> 'Отменена' AND id <> @exclude
              AND tsrange(starts_at, ends_at) && tsrange(@start, @end)) AS barber_busy,
    EXISTS (SELECT 1 FROM appointments
            WHERE client_id = @client AND status <> 'Отменена' AND id <> @exclude
              AND tsrange(starts_at, ends_at) && tsrange(@start, @end)) AS client_busy",
            connection, transaction);

        command.Parameters.Add(Db.BigInt("@barber", barberId));
        command.Parameters.Add(Db.BigInt("@client", clientId));
        command.Parameters.Add(Db.BigInt("@exclude", excludeId));
        command.Parameters.Add(Db.Timestamp("@start", startsAt));
        command.Parameters.Add(Db.Timestamp("@end", startsAt.AddMinutes(durationMinutes)));

        using var reader = command.ExecuteReader();
        reader.Read();

        if (reader.GetBoolean(0))
            throw new ValidationException("Это время у выбранного барбера уже занято. Выберите другой слот.");
        if (reader.GetBoolean(1))
            throw new ValidationException("У клиента уже есть запись на это время.");
    }

    private static string? NullIfEmpty(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value;
}
