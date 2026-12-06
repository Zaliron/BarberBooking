using System;
using System.Collections.Generic;
using BarberBooking.Models;
using Npgsql;

namespace BarberBooking.Data;

/// <summary>Мониторинг PostgreSQL: версия, размер, соединения, кэш, таблицы.</summary>
public static class MonitoringRepository
{
    public static ServerInfo GetServerInfo()
    {
        return Db.QueryFirst(@"
SELECT version(),
       current_database(),
       pg_size_pretty(pg_database_size(current_database())),
       pg_postmaster_start_time(),
       now() - pg_postmaster_start_time(),
       current_setting('max_connections')::int,
       (SELECT count(*) FROM pg_stat_activity WHERE datname = current_database())::int,
       (SELECT count(*) FROM pg_stat_activity WHERE datname = current_database() AND state = 'active')::int,
       (SELECT count(*) FROM pg_stat_activity WHERE datname = current_database() AND state = 'idle')::int,
       coalesce(round(100.0 * blks_hit / nullif(blks_hit + blks_read, 0), 2), 0),
       xact_commit,
       xact_rollback,
       deadlocks,
       pg_size_pretty(temp_bytes)
FROM pg_stat_database
WHERE datname = current_database()",
            reader => new ServerInfo
            {
                Version = reader.GetString(0),
                Database = reader.GetString(1),
                SizeText = reader.GetString(2),
                StartedAt = reader.GetDateTime(3).ToLocalTime(),
                Uptime = reader.GetTimeSpan(4),
                MaxConnections = reader.GetInt32(5),
                Connections = reader.GetInt32(6),
                ActiveConnections = reader.GetInt32(7),
                IdleConnections = reader.GetInt32(8),
                CacheHitRatio = reader.GetDecimal(9),
                TransactionsCommitted = reader.GetInt64(10),
                TransactionsRolledBack = reader.GetInt64(11),
                Deadlocks = reader.GetInt64(12),
                TempBytesText = reader.GetString(13)
            }) ?? new ServerInfo();
    }

    public static List<ServerSession> GetSessions()
    {
        return Db.Query(@"
SELECT pid,
       coalesce(usename, '—'),
       coalesce(nullif(application_name, ''), '—'),
       coalesce(client_addr::text, 'локально'),
       coalesce(state, '—'),
       coalesce(extract(epoch FROM (now() - coalesce(query_start, backend_start)))::int, 0),
       left(regexp_replace(coalesce(query, ''), '\s+', ' ', 'g'), 110)
FROM pg_stat_activity
WHERE datname = current_database()
ORDER BY query_start NULLS LAST
LIMIT 25",
            reader => new ServerSession
            {
                Pid = reader.GetInt32(0),
                UserName = reader.GetString(1),
                Application = reader.GetString(2),
                Client = reader.GetString(3),
                State = reader.GetString(4),
                DurationSeconds = reader.GetInt32(5),
                Query = reader.GetString(6)
            });
    }

    public static List<TableStat> GetTableStats()
    {
        return Db.Query(@"
SELECT relname,
       n_live_tup,
       pg_size_pretty(pg_total_relation_size(relid)),
       pg_size_pretty(pg_indexes_size(relid))
FROM pg_stat_user_tables
ORDER BY pg_total_relation_size(relid) DESC
LIMIT 12",
            reader => new TableStat
            {
                TableName = reader.GetString(0),
                Rows = reader.GetInt64(1),
                TotalSize = reader.GetString(2),
                IndexSize = reader.GetString(3)
            });
    }
}
