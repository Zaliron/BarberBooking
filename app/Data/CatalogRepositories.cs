using System;
using System.Collections.Generic;
using System.Linq;
using BarberBooking.Infrastructure;
using BarberBooking.Models;
using Npgsql;

namespace BarberBooking.Data;

/// <summary>Барберы (мастера).</summary>
public static class BarberRepository
{
    private const string SelectSql = @"
SELECT b.id, b.full_name, b.phone, b.specialization, b.experience_years, b.is_active,
       (SELECT count(*) FROM appointments a WHERE a.barber_id = b.id) AS appointment_count
FROM barbers b";

    private static Barber Map(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetInt64(0),
        FullName = reader.GetString(1),
        Phone = reader.IsDBNull(2) ? null : reader.GetString(2),
        Specialization = reader.IsDBNull(3) ? null : reader.GetString(3),
        ExperienceYears = reader.GetInt16(4),
        IsActive = reader.GetBoolean(5),
        AppointmentCount = reader.GetInt32(6)
    };

    public static List<Barber> Search(string? search, bool includeInactive, string sort = "name")
    {
        var order = sort switch
        {
            "experience" => "b.experience_years DESC, b.full_name",
            "appointments" => "appointment_count DESC, b.full_name",
            _ => "b.full_name"
        };

        var sql = SelectSql + @"
WHERE (b.full_name ILIKE @q ESCAPE '\'
       OR coalesce(b.phone, '') ILIKE @q ESCAPE '\'
       OR coalesce(b.specialization, '') ILIKE @q ESCAPE '\')
  AND (@include_inactive OR b.is_active)
ORDER BY " + order;

        return Db.Query(sql, Map,
            Db.Text("@q", Db.LikePattern(search)),
            Db.Bool("@include_inactive", includeInactive));
    }

    public static List<Barber> GetActive() => Db.Query(SelectSql + " WHERE b.is_active ORDER BY b.full_name", Map);

    public static List<Barber> GetAll() => Db.Query(SelectSql + " ORDER BY b.is_active DESC, b.full_name", Map);

    public static Barber? GetById(long id)
        => Db.QueryFirst(SelectSql + " WHERE b.id = @id", Map, Db.BigInt("@id", id));

    public static long Create(UserAccount actor, string fullName, string? phone, string? specialization, short experienceYears)
    {
        RequireStaff(actor);
        fullName = Validator.FullName(fullName);
        phone = Validator.Phone(phone);
        specialization = Validator.OptionalText(specialization, 120, "Специализация");
        if (experienceYears is < 0 or > 70)
            throw new ValidationException("Стаж должен быть от 0 до 70 лет.");

        var id = Convert.ToInt64(Db.Scalar(@"
INSERT INTO barbers (full_name, phone, specialization, experience_years, is_active)
VALUES (@name, @phone, @spec, @exp, true)
RETURNING id",
            Db.Text("@name", fullName),
            Db.Text("@phone", phone),
            Db.Text("@spec", string.IsNullOrWhiteSpace(specialization) ? null : specialization),
            Db.SmallInt("@exp", experienceYears)));

        Logger.Info($"{actor.Login} добавил барбера {fullName} (id={id})");
        return id;
    }

    public static void Update(UserAccount actor, long id, string fullName, string? phone, string? specialization,
        short experienceYears, bool isActive)
    {
        RequireStaff(actor);
        fullName = Validator.FullName(fullName);
        phone = Validator.Phone(phone);
        specialization = Validator.OptionalText(specialization, 120, "Специализация");
        if (experienceYears is < 0 or > 70)
            throw new ValidationException("Стаж должен быть от 0 до 70 лет.");

        var affected = Db.Execute(@"
UPDATE barbers SET full_name = @name, phone = @phone, specialization = @spec,
                   experience_years = @exp, is_active = @active
WHERE id = @id",
            Db.Text("@name", fullName),
            Db.Text("@phone", phone),
            Db.Text("@spec", string.IsNullOrWhiteSpace(specialization) ? null : specialization),
            Db.SmallInt("@exp", experienceYears),
            Db.Bool("@active", isActive),
            Db.BigInt("@id", id));

        if (affected == 0) throw new ValidationException("Барбер не найден.");
    }

    public static void Delete(UserAccount actor, long id)
    {
        if (!actor.IsAdmin)
            throw new ValidationException("Удалять барберов может только администратор.");

        var future = Convert.ToInt64(Db.Scalar(@"
SELECT count(*) FROM appointments
WHERE barber_id = @id AND status IN ('Ожидает', 'Подтверждена')",
            Db.BigInt("@id", id)));

        if (future > 0)
            throw new ValidationException("У барбера есть активные записи. Отмените их или деактивируйте барбера.");

        Db.Execute("DELETE FROM barbers WHERE id = @id", Db.BigInt("@id", id));
        Logger.Info($"{actor.Login} удалил барбера id={id}");
    }

    private static void RequireStaff(UserAccount actor)
    {
        if (!actor.IsStaff)
            throw new ValidationException("Недостаточно прав: управление барберами доступно администратору и менеджеру.");
    }
}

/// <summary>Услуги барбершопа.</summary>
public static class ServiceRepository
{
    private const string SelectSql = @"
SELECT s.id, s.name, s.description, s.price, s.duration_minutes, s.is_active,
       (SELECT count(*) FROM appointments a WHERE a.service_id = s.id) AS appointment_count
FROM services s";

    private static Service Map(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetInt64(0),
        Name = reader.GetString(1),
        Description = reader.IsDBNull(2) ? null : reader.GetString(2),
        Price = reader.GetDecimal(3),
        DurationMinutes = reader.GetInt16(4),
        IsActive = reader.GetBoolean(5),
        AppointmentCount = reader.GetInt32(6)
    };

    public static List<Service> Search(string? search, bool includeInactive, string sort = "name")
    {
        var order = sort switch
        {
            "price" => "s.price ASC, s.name",
            "duration" => "s.duration_minutes DESC, s.name",
            "appointments" => "appointment_count DESC, s.name",
            _ => "s.name"
        };

        var sql = SelectSql + @"
WHERE (s.name ILIKE @q ESCAPE '\' OR coalesce(s.description, '') ILIKE @q ESCAPE '\')
  AND (@include_inactive OR s.is_active)
ORDER BY " + order;

        return Db.Query(sql, Map,
            Db.Text("@q", Db.LikePattern(search)),
            Db.Bool("@include_inactive", includeInactive));
    }

    public static List<Service> GetActive()
        => Db.Query(SelectSql + " WHERE s.is_active ORDER BY s.name", Map);

    public static List<Service> GetAll()
        => Db.Query(SelectSql + " ORDER BY s.is_active DESC, s.name", Map);

    public static Service? GetById(long id)
        => Db.QueryFirst(SelectSql + " WHERE s.id = @id", Map, Db.BigInt("@id", id));

    public static long Create(UserAccount actor, string name, string? description, decimal price, short durationMinutes)
    {
        RequireStaff(actor);
        name = Validator.OptionalText(name, 120, "Название услуги");
        if (name.Length < 2) throw new ValidationException("Название услуги должно содержать не менее 2 символов.");
        description = Validator.OptionalText(description, 300, "Описание");
        if (price <= 0) throw new ValidationException("Цена должна быть больше нуля.");
        if (durationMinutes is < 15 or > 180)
            throw new ValidationException("Длительность услуги должна быть от 15 до 180 минут.");

        var id = Convert.ToInt64(Db.Scalar(@"
INSERT INTO services (name, description, price, duration_minutes, is_active)
VALUES (@name, @desc, @price, @dur, true)
RETURNING id",
            Db.Text("@name", name),
            Db.Text("@desc", string.IsNullOrWhiteSpace(description) ? null : description),
            Db.Numeric("@price", price),
            Db.SmallInt("@dur", durationMinutes)));

        Logger.Info($"{actor.Login} добавил услугу {name} (id={id})");
        return id;
    }

    public static void Update(UserAccount actor, long id, string name, string? description, decimal price,
        short durationMinutes, bool isActive)
    {
        RequireStaff(actor);
        name = Validator.OptionalText(name, 120, "Название услуги");
        if (name.Length < 2) throw new ValidationException("Название услуги должно содержать не менее 2 символов.");
        description = Validator.OptionalText(description, 300, "Описание");
        if (price <= 0) throw new ValidationException("Цена должна быть больше нуля.");
        if (durationMinutes is < 15 or > 180)
            throw new ValidationException("Длительность услуги должна быть от 15 до 180 минут.");

        var affected = Db.Execute(@"
UPDATE services SET name = @name, description = @desc, price = @price,
                     duration_minutes = @dur, is_active = @active
WHERE id = @id",
            Db.Text("@name", name),
            Db.Text("@desc", string.IsNullOrWhiteSpace(description) ? null : description),
            Db.Numeric("@price", price),
            Db.SmallInt("@dur", durationMinutes),
            Db.Bool("@active", isActive),
            Db.BigInt("@id", id));

        if (affected == 0) throw new ValidationException("Услуга не найдена.");
    }

    public static void Delete(UserAccount actor, long id)
    {
        if (!actor.IsAdmin)
            throw new ValidationException("Удалять услуги может только администратор.");

        var used = Convert.ToInt64(Db.Scalar(
            "SELECT count(*) FROM appointments WHERE service_id = @id", Db.BigInt("@id", id)));

        if (used > 0)
            throw new ValidationException("Услуга используется в записях. Скрыйте её вместо удаления.");

        Db.Execute("DELETE FROM services WHERE id = @id", Db.BigInt("@id", id));
        Logger.Info($"{actor.Login} удалил услугу id={id}");
    }

    private static void RequireStaff(UserAccount actor)
    {
        if (!actor.IsStaff)
            throw new ValidationException("Недостаточно прав: управление услугами доступно администратору и менеджеру.");
    }
}
