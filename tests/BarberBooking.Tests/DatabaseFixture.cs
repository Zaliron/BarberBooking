using BarberBooking.Configuration;
using BarberBooking.Data;
using Npgsql;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace BarberBooking.Tests;

/// <summary>
/// Готовит отдельную тестовую базу barberbooking_test: удаляет её,
/// создаёт заново через DatabaseBootstrapper (та же схема и демо-данные).
/// Рабочая база barberbooking не затрагивается.
/// </summary>
public sealed class DatabaseFixture : IDisposable
{
    public const string TestDatabase = "barberbooking_test";

    public DatabaseFixture()
    {
        if (!TestDatabase.StartsWith("barberbooking_test", StringComparison.Ordinal))
            throw new InvalidOperationException("Защита: тестовая база должна называться barberbooking_test.");

        DropTestDatabase();

        var config = new DatabaseConfig
        {
            Host = Environment.GetEnvironmentVariable("BARBER_DB_HOST") ?? "localhost",
            Port = int.TryParse(Environment.GetEnvironmentVariable("BARBER_DB_PORT"), out var port) ? port : 5432,
            Database = TestDatabase,
            Username = Environment.GetEnvironmentVariable("BARBER_DB_USER") ?? string.Empty,
            Password = Environment.GetEnvironmentVariable("BARBER_DB_PASSWORD")
                       ?? Environment.GetEnvironmentVariable("PGPASSWORD") ?? string.Empty
        };

        DatabaseBootstrapper.Prepare(config);

        var users = Convert.ToInt64(Db.Scalar("SELECT count(*) FROM users"));
        if (users < 3)
            throw new InvalidOperationException("Тестовая база подготовлена некорректно.");
    }

    private static void DropTestDatabase()
    {
        NpgsqlConnection.ClearAllPools();

        var config = new DatabaseConfig
        {
            Host = Environment.GetEnvironmentVariable("BARBER_DB_HOST") ?? "localhost",
            Port = int.TryParse(Environment.GetEnvironmentVariable("BARBER_DB_PORT"), out var port) ? port : 5432,
            Database = "postgres",
            Username = Environment.GetEnvironmentVariable("BARBER_DB_USER") ?? string.Empty,
            Password = Environment.GetEnvironmentVariable("BARBER_DB_PASSWORD")
                       ?? Environment.GetEnvironmentVariable("PGPASSWORD") ?? string.Empty
        };

        using var connection = new NpgsqlConnection(config.BuildConnectionString("postgres"));
        connection.Open();

        using (var terminate = new NpgsqlCommand(
                   "SELECT pg_terminate_backend(pid) FROM pg_stat_activity " +
                   "WHERE datname = @name AND pid <> pg_backend_pid()", connection))
        {
            terminate.Parameters.AddWithValue("name", TestDatabase);
            terminate.ExecuteNonQuery();
        }

        using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{TestDatabase}\"", connection);
        drop.ExecuteNonQuery();
    }

    public void Dispose() => NpgsqlConnection.ClearAllPools();
}

[CollectionDefinition("Database")]
public sealed class DatabaseCollection : ICollectionFixture<DatabaseFixture>
{
}
