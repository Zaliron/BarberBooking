using System;
using BarberBooking.Models;
using Npgsql;

namespace BarberBooking.Data;

/// <summary>Агрегированная статистика для панели управления.</summary>
public static class StatsRepository
{
    public static DashboardStats Get(UserAccount actor)
    {
        var stats = Db.QueryFirst(@"
SELECT
    count(*) FILTER (WHERE a.starts_at::date = current_date AND a.status <> 'Отменена')::int          AS today_total,
    count(*) FILTER (WHERE a.starts_at::date = current_date AND a.status = 'Подтверждена')::int     AS today_confirmed,
    count(*) FILTER (WHERE a.starts_at::date = current_date AND a.status = 'Выполнена')::int        AS today_done,
    count(*) FILTER (WHERE a.status = 'Ожидает' AND a.starts_at >= localtimestamp(0))::int          AS pending,
    count(*) FILTER (WHERE a.starts_at >= localtimestamp(0)
                      AND a.status IN ('Ожидает', 'Подтверждена'))::int                             AS upcoming,
    coalesce(sum(a.price) FILTER (WHERE a.starts_at::date = current_date
                                  AND a.status <> 'Отменена'), 0)::numeric                         AS today_revenue,
    coalesce(sum(a.price) FILTER (WHERE a.status = 'Выполнена'
                                  AND a.starts_at >= date_trunc('week', localtimestamp(0))), 0)     AS week_revenue,
    coalesce(sum(a.price) FILTER (WHERE a.status = 'Выполнена'
                                  AND a.starts_at >= date_trunc('month', localtimestamp(0))), 0)    AS month_revenue,
    count(*) FILTER (WHERE a.status = 'Выполнена')::int                                             AS completed,
    coalesce(sum(a.price) FILTER (WHERE a.status = 'Выполнена'), 0)::numeric                        AS spent
FROM appointments a
WHERE (@role <> 3 OR a.client_id = @uid)",
            reader => new DashboardStats
            {
                TodayTotal = reader.GetInt32(0),
                TodayConfirmed = reader.GetInt32(1),
                TodayDone = reader.GetInt32(2),
                Pending = reader.GetInt32(3),
                Upcoming = reader.GetInt32(4),
                TodayRevenue = reader.GetDecimal(5),
                WeekRevenue = reader.GetDecimal(6),
                MonthRevenue = reader.GetDecimal(7),
                MyCompleted = reader.GetInt32(8),
                MySpent = reader.GetDecimal(9)
            },
            Db.Int("@role", actor.RoleId),
            Db.BigInt("@uid", actor.Id)) ?? new DashboardStats();

        if (actor.IsStaff)
        {
            stats.ClientsTotal = Db.Scalar<int>(
                "SELECT count(*)::int FROM users WHERE role_id = 3 AND is_active");
            stats.BarbersActive = Db.Scalar<int>(
                "SELECT count(*)::int FROM barbers WHERE is_active");
            stats.ServicesActive = Db.Scalar<int>(
                "SELECT count(*)::int FROM services WHERE is_active");
        }

        return stats;
    }
}
