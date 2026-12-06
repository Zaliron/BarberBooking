using System;
using System.IO;
using System.Runtime.InteropServices;

namespace BarberBooking.Configuration;

/// <summary>Пути к пользовательским данным приложения (macOS и Windows).</summary>
public static class AppPaths
{
    private static bool IsWindows =>
        RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

    private static bool IsMac =>
        RuntimeInformation.IsOSPlatform(OSPlatform.OSX);

    public static string DataDirectory { get; } = IsWindows
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BarberBooking")
        : IsMac
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Library", "Application Support", "BarberBooking")
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BarberBooking");

    public static string LogFile => Path.Combine(DataDirectory, "logs", "app.log");

    public static string SettingsFile => Path.Combine(DataDirectory, "appsettings.json");

    public static string BundledSettingsFile => Path.Combine(AppContext.BaseDirectory, "appsettings.json");

    public static string ExportsDirectory { get; } = IsWindows
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "BarberBooking")
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Documents", "BarberBooking");

    public static void EnsureDataDirectory() => Directory.CreateDirectory(DataDirectory);
}
