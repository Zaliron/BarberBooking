using System;
using System.IO;
using System.Text;
using BarberBooking.Configuration;

namespace BarberBooking.Infrastructure;

/// <summary>Простое журналирование в файл (без сторонних библиотек).</summary>
public static class Logger
{
    private static readonly object Gate = new();

    public static void Info(string message) => Write("INFO", message, null);
    public static void Warn(string message) => Write("WARN", message, null);
    public static void Error(string message, Exception? ex = null) => Write("ERROR", message, ex);

    private static void Write(string level, string message, Exception? ex)
    {
        try
        {
            AppPaths.EnsureDataDirectory();
            var dir = Path.GetDirectoryName(AppPaths.LogFile)!;
            Directory.CreateDirectory(dir);

            var sb = new StringBuilder()
                .Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))
                .Append(" [").Append(level).Append("] ")
                .AppendLine(message);

            if (ex is not null)
            {
                sb.AppendLine(ex.ToString());
            }

            lock (Gate)
            {
                var file = new FileInfo(AppPaths.LogFile);
                if (file.Exists && file.Length > 2 * 1024 * 1024)
                {
                    File.Delete(AppPaths.LogFile);
                }
                File.AppendAllText(AppPaths.LogFile, sb.ToString(), Encoding.UTF8);
            }
        }
        catch
        {
            // Журнал не должен ронять приложение.
        }
    }
}
