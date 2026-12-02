using System;
using System.IO;

namespace BarberBooking.Configuration;

/// <summary>Пути к пользовательским данным приложения.</summary>
public static class AppPaths
{
    public static string DataDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        "Library", "Application Support", "BarberBooking");

    public static string LogFile => Path.Combine(DataDirectory, "logs", "app.log");

    public static string SettingsFile => Path.Combine(DataDirectory, "appsettings.json");

    public static string BundledSettingsFile => Path.Combine(AppContext.BaseDirectory, "appsettings.json");

    public static string ExportsDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Documents", "BarberBooking");

    public static void EnsureDataDirectory() => Directory.CreateDirectory(DataDirectory);
}
