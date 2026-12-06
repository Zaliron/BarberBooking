using System;
using System.Collections.Generic;
using System.Globalization;
using BarberBooking.Infrastructure;
using BarberBooking.Models;

namespace BarberBooking.Data;

/// <summary>Вызов серверных макросов и чтение журнала их выполнения.</summary>
public static class MacroRepository
{
    public static readonly IReadOnlyList<MacroInfo> Macros = new[]
    {
        new MacroInfo
        {
            Code = "confirm_pending",
            Title = "Подтвердить ожидающие записи",
            Description = "Одним вызовом переводит все будущие записи со статусом «Ожидает» "
                          + "в «Подтверждена». Удобно после обзвона клиентов.",
            SqlHint = "SELECT bb_macro_confirm_pending();"
        },
        new MacroInfo
        {
            Code = "close_past",
            Title = "Закрыть прошедшие визиты",
            Description = "Проставляет «Выполнена» всем подтверждённым записям, время которых "
                          + "уже закончилось. Закрывает день без ручного редактирования.",
            SqlHint = "SELECT bb_macro_close_past();"
        },
        new MacroInfo
        {
            Code = "index_prices",
            Title = "Индексировать цены услуг",
            Description = "Увеличивает цены всех активных услуг на заданный процент. "
                          + "Исторические записи сохраняют прежнюю стоимость.",
            HasParameter = true,
            ParameterLabel = "Процент, %",
            DefaultParameter = "5",
            SqlHint = "SELECT bb_macro_index_prices(5);"
        }
    };

    public static int Run(UserAccount actor, string code, string? parameter)
    {
        if (!actor.IsAdmin)
            throw new ValidationException("Недостаточно прав: макросы выполняет только администратор.");

        int affected = code switch
        {
            "confirm_pending" => Db.Scalar<int>("SELECT bb_macro_confirm_pending()"),
            "close_past" => Db.Scalar<int>("SELECT bb_macro_close_past()"),
            "index_prices" => RunIndexPrices(parameter),
            _ => throw new ValidationException("Неизвестный макрос.")
        };

        Logger.Info($"Макрос {code} выполнен администратором {actor.Login}; изменено записей: {affected}");
        return affected;
    }

    private static int RunIndexPrices(string? parameter)
    {
        var raw = (parameter ?? string.Empty).Replace(',', '.').Trim();
        if (!decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var percent))
            throw new ValidationException("Процент индексации должен быть числом. Пример: 5 или 7.5.");

        return Db.Scalar<int>("SELECT bb_macro_index_prices(@percent)",
            Db.Numeric("@percent", percent));
    }

    public static List<MacroLogEntry> GetLog(int limit = 20)
    {
        return Db.Query(@"
SELECT id, macro_code, title, coalesce(params, '—'), affected, actor, executed_at
FROM macro_log
ORDER BY executed_at DESC, id DESC
LIMIT @limit",
            reader => new MacroLogEntry
            {
                Id = reader.GetInt64(0),
                Code = reader.GetString(1),
                Title = reader.GetString(2),
                Params = reader.GetString(3),
                Affected = reader.GetInt32(4),
                Actor = reader.GetString(5),
                ExecutedAt = reader.GetDateTime(6)
            },
            Db.Int("@limit", limit));
    }

    public static (int Pending, int PastConfirmed, int ActiveServices) GetSummary()
    {
        var pending = Db.Scalar<int>(
            "SELECT count(*)::int FROM appointments WHERE status = 'Ожидает' AND starts_at >= localtimestamp(0)");
        var pastConfirmed = Db.Scalar<int>(
            "SELECT count(*)::int FROM appointments WHERE status = 'Подтверждена' AND ends_at < localtimestamp(0)");
        var activeServices = Db.Scalar<int>(
            "SELECT count(*)::int FROM services WHERE is_active");
        return (pending, pastConfirmed, activeServices);
    }
}
