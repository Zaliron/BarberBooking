using System;
using System.IO;
using System.Text.RegularExpressions;
using BarberBooking.Configuration;
using BarberBooking.Infrastructure;
using Npgsql;

namespace BarberBooking.Data;

/// <summary>Проверка соединения и автоматическая подготовка базы данных.</summary>
public static class DatabaseBootstrapper
{
    private static readonly Regex SafeDatabaseName = new(@"^[A-Za-z0-9_]+$", RegexOptions.Compiled);

    public sealed record Result(bool DatabaseCreated, bool SchemaCreated, bool SeedLoaded);

    public static Result Prepare(DatabaseConfig config)
    {
        Db.ConnectionString = config.BuildConnectionString();

        // Первое подключение нового .app может занять время: Postgres.app
        // запрашивает разрешение для нового клиента. Поэтому — до трёх попыток.
        Exception? lastError = null;
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                return PrepareCore(config);
            }
            catch (PostgresException)
            {
                throw;
            }
            catch (Exception ex) when (attempt < 3 && (ex is NpgsqlException or TimeoutException))
            {
                lastError = ex;
                Logger.Warn($"Попытка подключения {attempt} не удалась: {ex.Message}. Повторяем…");
                Thread.Sleep(1200);
            }
        }

        throw lastError ?? new InvalidOperationException("Не удалось подключиться к базе данных.");
    }

    private static Result PrepareCore(DatabaseConfig config)
    {
        try
        {
            return EnsureSchema(config);
        }
        catch (PostgresException ex) when (ex.SqlState == "3D000")
        {
            Logger.Warn($"База данных «{config.Database}» не найдена — создаём.");
            CreateDatabase(config);
            Db.ConnectionString = config.BuildConnectionString();
            return EnsureSchema(config) with { DatabaseCreated = true };
        }
    }

    private static Result EnsureSchema(DatabaseConfig config)
    {
        using (var connection = Db.Open())
        using (var command = new NpgsqlCommand("SELECT to_regclass('public.users') IS NOT NULL", connection))
        {
            var exists = (bool)command.ExecuteScalar()!;
            if (exists)
            {
                var users = Convert.ToInt64(Db.Scalar("SELECT count(*) FROM users"));
                if (users == 0)
                {
                    Logger.Info("Таблицы найдены, но данных нет — загружаем демонстрационные данные.");
                    RunScript("BarberBooking.Sql.02_seed.sql");
                    EnsureMacros();
                    return new Result(false, false, true);
                }

                EnsureMacros();
                return new Result(false, false, false);
            }
        }

        Logger.Info("Схема не найдена — создаём таблицы и загружаем демонстрационные данные.");
        RunScript("BarberBooking.Sql.01_create.sql");
        RunScript("BarberBooking.Sql.02_seed.sql");
        EnsureMacros();
        return new Result(false, true, true);
    }

    /// <summary>Серверные макросы создаются идемпотентно при каждом запуске.</summary>
    private static void EnsureMacros()
    {
        RunScript("BarberBooking.Sql.07_macros.sql");
    }

    private static void CreateDatabase(DatabaseConfig config)
    {
        var database = (config.Database ?? string.Empty).Trim();
        if (!SafeDatabaseName.IsMatch(database))
            throw new ValidationException("Недопустимое имя базы данных. Разрешены латинские буквы, цифры и подчёркивание.");

        using var connection = new NpgsqlConnection(config.BuildConnectionString("postgres"));
        connection.Open();

        using (var check = new NpgsqlCommand("SELECT 1 FROM pg_database WHERE datname = @name", connection))
        {
            check.Parameters.Add(Db.Text("@name", database));
            if (check.ExecuteScalar() is not null) return;
        }

        using var create = new NpgsqlCommand($"CREATE DATABASE \"{database}\" ENCODING 'UTF8'", connection);
        create.ExecuteNonQuery();
    }

    private static void RunScript(string resourceName)
    {
        using var stream = typeof(DatabaseBootstrapper).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Встроенный SQL-скрипт {resourceName} не найден.");
        using var reader = new StreamReader(stream);
        var sql = reader.ReadToEnd();
        Db.Execute(sql);
    }
}
