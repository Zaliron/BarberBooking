using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Npgsql;
using NpgsqlTypes;

namespace BarberBooking.Data;

/// <summary>Тонкая обёртка над Npgsql: параметризованные запросы и единая строка подключения.</summary>
public static class Db
{
    public static string ConnectionString { get; set; } = string.Empty;

    public static NpgsqlConnection Open()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            throw new InvalidOperationException("Не заданы параметры подключения к базе данных.");

        var connection = new NpgsqlConnection(ConnectionString);
        connection.Open();
        return connection;
    }

    public static int Execute(string sql, params NpgsqlParameter[] parameters)
    {
        using var connection = Open();
        using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        return command.ExecuteNonQuery();
    }

    public static object? Scalar(string sql, params NpgsqlParameter[] parameters)
    {
        using var connection = Open();
        using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        return command.ExecuteScalar();
    }

    public static T? Scalar<T>(string sql, params NpgsqlParameter[] parameters)
    {
        var value = Scalar(sql, parameters);
        if (value is null || value is DBNull) return default;
        return (T)Convert.ChangeType(value, typeof(T));
    }

    public static List<T> Query<T>(string sql, Func<NpgsqlDataReader, T> map, params NpgsqlParameter[] parameters)
    {
        using var connection = Open();
        using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        using var reader = command.ExecuteReader();
        var result = new List<T>();
        while (reader.Read())
        {
            result.Add(map(reader));
        }
        return result;
    }

    public static T? QueryFirst<T>(string sql, Func<NpgsqlDataReader, T> map, params NpgsqlParameter[] parameters)
        where T : class
    {
        using var connection = Open();
        using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        using var reader = command.ExecuteReader();
        return reader.Read() ? map(reader) : null;
    }

    public static DataTable QueryTable(string sql, params NpgsqlParameter[] parameters)
    {
        using var connection = Open();
        using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        using var adapter = new NpgsqlDataAdapter(command);
        var table = new DataTable();
        adapter.Fill(table);
        return table;
    }

    public static async Task<bool> TestConnectionAsync(string connectionString)
    {
        try
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand("SELECT 1", connection);
            await command.ExecuteScalarAsync();
            return true;
        }
        catch
        {
            return false;
        }
    }

    // --- Помощники для параметров -------------------------------------------------

    public static NpgsqlParameter P(string name, object? value)
        => new(name, value ?? DBNull.Value);

    public static NpgsqlParameter P(string name, NpgsqlDbType type, object? value)
        => new(name, type) { Value = value ?? DBNull.Value };

    public static NpgsqlParameter Text(string name, string? value)
        => new(name, NpgsqlDbType.Text) { Value = value is null ? DBNull.Value : value };

    public static NpgsqlParameter BigInt(string name, long? value)
        => new(name, NpgsqlDbType.Bigint) { Value = value is null ? DBNull.Value : value.Value };

    public static NpgsqlParameter Int(string name, int? value)
        => new(name, NpgsqlDbType.Integer) { Value = value is null ? DBNull.Value : value.Value };

    public static NpgsqlParameter Date(string name, DateTime? value)
        => new(name, NpgsqlDbType.Date) { Value = value is null ? DBNull.Value : value.Value.Date };

    public static NpgsqlParameter Timestamp(string name, DateTime value)
        => new(name, NpgsqlDbType.Timestamp) { Value = value };

    public static NpgsqlParameter Numeric(string name, decimal value)
        => new(name, NpgsqlDbType.Numeric) { Value = value };

    public static NpgsqlParameter SmallInt(string name, short value)
        => new(name, NpgsqlDbType.Smallint) { Value = value };

    public static NpgsqlParameter Bool(string name, bool value)
        => new(name, NpgsqlDbType.Boolean) { Value = value };

    public static NpgsqlParameter Bytes(string name, byte[] value)
        => new(name, NpgsqlDbType.Bytea) { Value = value };

    /// <summary>Экранирование спецсимволов LIKE для безопасного поиска.</summary>
    public static string LikePattern(string? search)
    {
        var text = (search ?? string.Empty).Trim();
        if (text.Length == 0) return "%";
        return "%" + text
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_") + "%";
    }
}
