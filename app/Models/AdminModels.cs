using System;
using System.Collections.Generic;

namespace BarberBooking.Models;

/// <summary>Показатели сервера PostgreSQL для раздела «Мониторинг».</summary>
public sealed class ServerInfo
{
    public string Version { get; set; } = "";
    public string Database { get; set; } = "";
    public string SizeText { get; set; } = "";
    public DateTime StartedAt { get; set; }
    public TimeSpan Uptime { get; set; }
    public int MaxConnections { get; set; }
    public int Connections { get; set; }
    public int ActiveConnections { get; set; }
    public int IdleConnections { get; set; }
    public decimal CacheHitRatio { get; set; }
    public long TransactionsCommitted { get; set; }
    public long TransactionsRolledBack { get; set; }
    public long Deadlocks { get; set; }
    public string TempBytesText { get; set; } = "";

    public string VersionShort
    {
        get
        {
            var parts = Version.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length >= 2 ? $"{parts[0]} {parts[1]}" : Version;
        }
    }

    public string UptimeText
    {
        get
        {
            if (Uptime.TotalDays >= 1)
                return $"{(int)Uptime.TotalDays} д {Uptime.Hours} ч {Uptime.Minutes} мин";
            if (Uptime.TotalHours >= 1)
                return $"{(int)Uptime.TotalHours} ч {Uptime.Minutes} мин";
            return $"{Math.Max(0, Uptime.Minutes)} мин";
        }
    }

    public string StartedText => StartedAt.ToString("dd.MM.yyyy HH:mm");
    public string ConnectionsText => $"{Connections} / {MaxConnections}";
    public string CacheHitText => CacheHitRatio.ToString("0.00") + " %";
}

/// <summary>Активное соединение с базой (pg_stat_activity).</summary>
public sealed class ServerSession
{
    public int Pid { get; set; }
    public string UserName { get; set; } = "";
    public string Application { get; set; } = "";
    public string Client { get; set; } = "";
    public string State { get; set; } = "";
    public double DurationSeconds { get; set; }
    public string Query { get; set; } = "";

    public string DurationText => DurationSeconds switch
    {
        < 60 => $"{DurationSeconds:0} с",
        < 3600 => $"{DurationSeconds / 60:0} мин",
        _ => $"{DurationSeconds / 3600:0.0} ч"
    };
}

/// <summary>Размер таблицы и число строк (pg_stat_user_tables).</summary>
public sealed class TableStat
{
    public string TableName { get; set; } = "";
    public long Rows { get; set; }
    public string TotalSize { get; set; } = "";
    public string IndexSize { get; set; } = "";
}

/// <summary>Описание макроса, доступного администратору.</summary>
public sealed class MacroInfo
{
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public bool HasParameter { get; set; }
    public string ParameterLabel { get; set; } = "";
    public string DefaultParameter { get; set; } = "";
    public string SqlHint { get; set; } = "";
}

/// <summary>Запись журнала выполнения макросов.</summary>
public sealed class MacroLogEntry
{
    public long Id { get; set; }
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public string Params { get; set; } = "";
    public int Affected { get; set; }
    public string Actor { get; set; } = "";
    public DateTime ExecutedAt { get; set; }

    public string ExecutedText => ExecutedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss");
}

/// <summary>Строка предпросмотра импорта клиентов.</summary>
public sealed class ImportRow
{
    public int RowNumber { get; set; }
    public string FullName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string Login { get; set; } = "";
    public string Password { get; set; } = "";
    public bool IsValid { get; set; }
    public string ErrorText { get; set; } = "";

    public string StatusText => IsValid ? "Готово" : "Ошибка";
    public bool HasError => !IsValid;
}

/// <summary>Итог импорта: сколько строк прочитано, вставлено и пропущено.</summary>
public sealed class ImportResult
{
    public int Total { get; set; }
    public int Imported { get; set; }
    public int Skipped { get; set; }
    public List<string> Errors { get; } = new();

    public string Summary =>
        $"Прочитано строк: {Total}; импортировано: {Imported}; пропущено: {Skipped}.";
}

/// <summary>Результат разбора файла импорта до записи в базу.</summary>
public sealed class ImportPreview
{
    public string FileName { get; set; } = "";
    public List<ImportRow> Rows { get; } = new();

    public int Total => Rows.Count;
    public int Valid => Rows.FindAll(r => r.IsValid).Count;
    public int Invalid => Total - Valid;
    public bool HasRows => Rows.Count > 0;

    public string Summary =>
        $"Строк: {Total}; готово к импорту: {Valid}; с ошибками: {Invalid}.";
}
