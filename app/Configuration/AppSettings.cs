using System;
using System.IO;
using System.Text.Json;
using Npgsql;
using BarberBooking.Infrastructure;

namespace BarberBooking.Configuration;

/// <summary>Параметры подключения к PostgreSQL.</summary>
public sealed class DatabaseConfig
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5432;
    public string Database { get; set; } = "barberbooking";
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";

    /// <summary>
    /// Если имя не задано: macOS — учётная запись пользователя,
    /// Windows — стандартная роль postgres (её создаёт установщик PostgreSQL).
    /// </summary>
    public string EffectiveUsername =>
        string.IsNullOrWhiteSpace(Username)
            ? (OperatingSystem.IsWindows() ? "postgres" : Environment.UserName)
            : Username.Trim();

    public string BuildConnectionString(string? database = null)
    {
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = string.IsNullOrWhiteSpace(Host) ? "localhost" : Host.Trim(),
            Port = Port is > 0 and < 65536 ? Port : 5432,
            Database = string.IsNullOrWhiteSpace(database) ? Database : database,
            Username = EffectiveUsername,
            Password = Password ?? string.Empty,
            ApplicationName = "BarberBooking",
            SearchPath = "public",
            Timeout = 5,
            CommandTimeout = 30,
            Pooling = true,
            MaxPoolSize = 20,
            SslMode = SslMode.Prefer
        };
        return builder.ConnectionString;
    }

    public DatabaseConfig Clone() => new()
    {
        Host = Host,
        Port = Port,
        Database = Database,
        Username = Username,
        Password = Password
    };

    public string Describe() => $"{Host}:{Port}/{Database} ({EffectiveUsername})";
}

/// <summary>Настройки приложения (macOS: ~/Library/Application Support, Windows: %APPDATA%).</summary>
public sealed class AppSettings
{
    public DatabaseConfig Database { get; set; } = new();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public static AppSettings Load()
    {
        foreach (var path in new[] { AppPaths.SettingsFile, AppPaths.BundledSettingsFile })
        {
            try
            {
                if (!File.Exists(path)) continue;
                var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), JsonOptions);
                if (settings?.Database is not null)
                {
                    Logger.Info($"Настройки загружены: {path}");
                    return settings;
                }
            }
            catch (Exception ex)
            {
                Logger.Warn($"Не удалось прочитать настройки {path}: {ex.Message}");
            }
        }

        return new AppSettings();
    }

    public void Save()
    {
        AppPaths.EnsureDataDirectory();
        File.WriteAllText(AppPaths.SettingsFile, JsonSerializer.Serialize(this, JsonOptions));
        Logger.Info($"Настройки сохранены: {AppPaths.SettingsFile}");
    }
}
