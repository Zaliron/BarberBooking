using System;
using System.Collections.Generic;
using System.Linq;
using BarberBooking.Infrastructure;
using BarberBooking.Models;
using Npgsql;

namespace BarberBooking.Data;

/// <summary>Пользователи, аутентификация и управление учётными записями.</summary>
public static class UserRepository
{
    private const string SelectSql = @"
SELECT u.id, u.login, u.full_name, u.phone, u.email, u.role_id, r.code, r.name,
       u.is_active, u.created_at,
       (SELECT count(*) FROM appointments a WHERE a.client_id = u.id) AS appointment_count
FROM users u
JOIN roles r ON r.id = u.role_id";

    private static UserAccount Map(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetInt64(0),
        Login = reader.GetString(1),
        FullName = reader.GetString(2),
        Phone = reader.IsDBNull(3) ? null : reader.GetString(3),
        Email = reader.IsDBNull(4) ? null : reader.GetString(4),
        RoleId = reader.GetInt16(5),
        RoleCode = reader.GetString(6),
        RoleName = reader.GetString(7),
        IsActive = reader.GetBoolean(8),
        CreatedAt = reader.GetDateTime(9),
        AppointmentCount = reader.GetInt32(10)
    };

    private sealed class AuthRecord
    {
        public UserAccount Account { get; init; } = null!;
        public byte[] Salt { get; init; } = Array.Empty<byte>();
        public byte[] Hash { get; init; } = Array.Empty<byte>();
    }

    private sealed class SecretRecord
    {
        public byte[] Salt { get; init; } = Array.Empty<byte>();
        public byte[] Hash { get; init; } = Array.Empty<byte>();
    }

    private const string AuthSql = @"
SELECT u.id, u.login, u.full_name, u.phone, u.email, u.role_id, r.code, r.name,
       u.is_active, u.created_at,
       (SELECT count(*) FROM appointments a WHERE a.client_id = u.id) AS appointment_count,
       u.password_salt, u.password_hash
FROM users u
JOIN roles r ON r.id = u.role_id
WHERE lower(u.login) = lower(@login)";

    public static UserAccount? Authenticate(string login, string password, out string? error)
    {
        error = null;
        var record = Db.QueryFirst(AuthSql,
            reader => new AuthRecord
            {
                Account = Map(reader),
                Salt = reader.GetFieldValue<byte[]>(11),
                Hash = reader.GetFieldValue<byte[]>(12)
            },
            Db.Text("@login", login.Trim()));

        if (record is null || !PasswordHasher.Verify(password, record.Salt, record.Hash))
        {
            error = "Неверный логин или пароль.";
            return null;
        }

        if (!record.Account.IsActive)
        {
            error = "Учётная запись заблокирована. Обратитесь к администратору.";
            return null;
        }

        return record.Account;
    }

    public static UserAccount? GetById(long id)
        => Db.QueryFirst(SelectSql + " WHERE u.id = @id", Map, Db.BigInt("@id", id));

    public static bool IsActiveClient(long id)
        => Db.Scalar<bool>(@"SELECT EXISTS (SELECT 1 FROM users WHERE id = @id AND role_id = 3 AND is_active)",
            Db.BigInt("@id", id));

    public static bool LoginExists(string login)
        => Db.Scalar<bool>("SELECT EXISTS (SELECT 1 FROM users WHERE lower(login) = lower(@l))",
            Db.Text("@l", login));

    public static List<UserAccount> Search(string? search, short? roleId, string sort = "role")
    {
        var where = new List<string> { "1 = 1" };
        var parameters = new List<NpgsqlParameter> { Db.Text("@q", Db.LikePattern(search)) };

        where.Add("(u.full_name ILIKE @q ESCAPE '\\' OR u.login ILIKE @q ESCAPE '\\' " +
                  "OR coalesce(u.phone, '') ILIKE @q ESCAPE '\\' OR coalesce(u.email, '') ILIKE @q ESCAPE '\\')");

        if (roleId.HasValue)
        {
            where.Add("u.role_id = @role");
            parameters.Add(Db.Int("@role", roleId.Value));
        }

        var order = sort switch
        {
            "name" => "u.full_name",
            "login" => "u.login",
            "created" => "u.created_at DESC",
            _ => "r.id, u.full_name"
        };

        var sql = SelectSql + "\nWHERE " + string.Join(" AND ", where) + "\nORDER BY " + order;
        return Db.Query(sql, Map, parameters.ToArray());
    }

    /// <summary>Активные клиенты для выбора при создании записи.</summary>
    public static List<UserAccount> GetClients()
        => Db.Query(SelectSql + " WHERE u.role_id = 3 AND u.is_active ORDER BY u.full_name", Map);

    /// <summary>Регистрация нового клиента (самостоятельная, роль фиксирована).</summary>
    public static UserAccount RegisterClient(string login, string fullName, string? phone, string? email, string password)
    {
        login = Validator.Login(login);
        fullName = Validator.FullName(fullName);
        phone = Validator.Phone(phone);
        email = Validator.Email(email);
        password = Validator.Password(password);

        if (LoginExists(login))
            throw new ValidationException("Пользователь с таким логином уже существует.");

        var (salt, hash) = PasswordHasher.Create(password);

        var id = Convert.ToInt64(Db.Scalar(@"
INSERT INTO users (login, full_name, phone, email, password_hash, password_salt, role_id, is_active)
VALUES (@login, @name, @phone, @email, @hash, @salt, 3, true)
RETURNING id",
            Db.Text("@login", login),
            Db.Text("@name", fullName),
            Db.Text("@phone", phone),
            Db.Text("@email", email),
            Db.Bytes("@hash", hash),
            Db.Bytes("@salt", salt)));

        Logger.Info($"Зарегистрирован клиент: {login} (id={id})");
        return GetById(id)!;
    }

    public static long Create(UserAccount actor, string login, string fullName, string? phone, string? email,
        string password, short roleId, bool isActive)
    {
        RequireAdmin(actor);
        login = Validator.Login(login);
        fullName = Validator.FullName(fullName);
        phone = Validator.Phone(phone);
        email = Validator.Email(email);
        password = Validator.Password(password);

        if (!RoleIds.All.Contains(roleId))
            throw new ValidationException("Неизвестная роль пользователя.");

        if (LoginExists(login))
            throw new ValidationException("Пользователь с таким логином уже существует.");

        var (salt, hash) = PasswordHasher.Create(password);

        var id = Convert.ToInt64(Db.Scalar(@"
INSERT INTO users (login, full_name, phone, email, password_hash, password_salt, role_id, is_active)
VALUES (@login, @name, @phone, @email, @hash, @salt, @role, @active)
RETURNING id",
            Db.Text("@login", login),
            Db.Text("@name", fullName),
            Db.Text("@phone", phone),
            Db.Text("@email", email),
            Db.Bytes("@hash", hash),
            Db.Bytes("@salt", salt),
            Db.Int("@role", roleId),
            Db.Bool("@active", isActive)));

        Logger.Info($"{actor.Login} создал пользователя {login} (роль {roleId})");
        return id;
    }

    public static void Update(UserAccount actor, long id, string fullName, string? phone, string? email,
        short roleId, bool isActive)
    {
        RequireAdmin(actor);
        fullName = Validator.FullName(fullName);
        phone = Validator.Phone(phone);
        email = Validator.Email(email);

        if (!RoleIds.All.Contains(roleId))
            throw new ValidationException("Неизвестная роль пользователя.");

        if (id == actor.Id && (!isActive || roleId != actor.RoleId))
            throw new ValidationException("Нельзя заблокировать или изменить роль собственной учётной записи.");

        Db.Execute(@"
UPDATE users SET full_name = @name, phone = @phone, email = @email, role_id = @role, is_active = @active
WHERE id = @id",
            Db.Text("@name", fullName),
            Db.Text("@phone", phone),
            Db.Text("@email", email),
            Db.Int("@role", roleId),
            Db.Bool("@active", isActive),
            Db.BigInt("@id", id));
    }

    public static void UpdateProfile(long userId, string fullName, string? phone, string? email)
    {
        fullName = Validator.FullName(fullName);
        phone = Validator.Phone(phone);
        email = Validator.Email(email);

        Db.Execute("UPDATE users SET full_name = @name, phone = @phone, email = @email WHERE id = @id",
            Db.Text("@name", fullName),
            Db.Text("@phone", phone),
            Db.Text("@email", email),
            Db.BigInt("@id", userId));
    }

    public static void ResetPassword(UserAccount actor, long id, string newPassword)
    {
        RequireAdmin(actor);
        newPassword = Validator.Password(newPassword);
        var (salt, hash) = PasswordHasher.Create(newPassword);

        Db.Execute("UPDATE users SET password_salt = @salt, password_hash = @hash WHERE id = @id",
            Db.Bytes("@salt", salt),
            Db.Bytes("@hash", hash),
            Db.BigInt("@id", id));

        Logger.Info($"{actor.Login} сбросил пароль пользователя id={id}");
    }

    public static void ChangeOwnPassword(long userId, string currentPassword, string newPassword)
    {
        var record = Db.QueryFirst(@"SELECT password_salt, password_hash FROM users WHERE id = @id",
            reader => new SecretRecord
            {
                Salt = reader.GetFieldValue<byte[]>(0),
                Hash = reader.GetFieldValue<byte[]>(1)
            },
            Db.BigInt("@id", userId));

        if (record is null)
            throw new ValidationException("Пользователь не найден.");

        if (!PasswordHasher.Verify(currentPassword, record.Salt, record.Hash))
            throw new ValidationException("Текущий пароль указан неверно.");

        newPassword = Validator.Password(newPassword);
        var (salt, hash) = PasswordHasher.Create(newPassword);

        Db.Execute("UPDATE users SET password_salt = @salt, password_hash = @hash WHERE id = @id",
            Db.Bytes("@salt", salt),
            Db.Bytes("@hash", hash),
            Db.BigInt("@id", userId));

        Logger.Info($"Пользователь id={userId} сменил пароль");
    }

    public static void Delete(UserAccount actor, long id)
    {
        RequireAdmin(actor);
        if (id == actor.Id)
            throw new ValidationException("Нельзя удалить собственную учётную запись.");

        var appointments = Convert.ToInt64(Db.Scalar(
            "SELECT count(*) FROM appointments WHERE client_id = @id", Db.BigInt("@id", id)));

        if (appointments > 0)
            throw new ValidationException(
                "У пользователя есть записи на приём. Удаление невозможно — заблокируйте учётную запись вместо удаления.");

        Db.Execute("DELETE FROM users WHERE id = @id", Db.BigInt("@id", id));
        Logger.Info($"{actor.Login} удалил пользователя id={id}");
    }

    private static void RequireAdmin(UserAccount actor)
    {
        if (!actor.IsAdmin)
            throw new ValidationException("Недостаточно прав: действие доступно только администратору.");
    }
}
