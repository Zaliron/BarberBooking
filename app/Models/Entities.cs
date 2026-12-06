using System;
using System.Collections.Generic;

namespace BarberBooking.Models;

public static class RoleIds
{
    public const short Admin = 1;
    public const short Manager = 2;
    public const short Client = 3;

    public static string Name(short id) => id switch
    {
        Admin => "Администратор",
        Manager => "Менеджер",
        Client => "Клиент",
        _ => "Неизвестная роль"
    };

    public static readonly IReadOnlyList<short> All = new short[] { Admin, Manager, Client };
}

public static class AppointmentStatus
{
    public const string Pending = "Ожидает";
    public const string Confirmed = "Подтверждена";
    public const string Completed = "Выполнена";
    public const string Cancelled = "Отменена";

    public static readonly IReadOnlyList<string> All = new[] { Pending, Confirmed, Completed, Cancelled };
}

/// <summary>Учётная запись пользователя (без хеша пароля).</summary>
public sealed class UserAccount
{
    public long Id { get; set; }
    public string Login { get; set; } = "";
    public string FullName { get; set; } = "";
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public short RoleId { get; set; }
    public string RoleCode { get; set; } = "";
    public string RoleName { get; set; } = "";
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public int AppointmentCount { get; set; }

    public bool IsAdmin => RoleId == RoleIds.Admin;
    public bool IsManager => RoleId == RoleIds.Manager;
    public bool IsClient => RoleId == RoleIds.Client;
    public bool IsStaff => IsAdmin || IsManager;

    public string Initials
    {
        get
        {
            var parts = FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "?";
            return parts.Length == 1
                ? parts[0][..1].ToUpperInvariant()
                : (parts[0][..1] + parts[1][..1]).ToUpperInvariant();
        }
    }

    public string CreatedText => CreatedAt.ToLocalTime().ToString("dd.MM.yyyy");
    public string ActiveText => IsActive ? "Активен" : "Заблокирован";
    public string PhoneText => string.IsNullOrWhiteSpace(Phone) ? "—" : Phone!;
    public string EmailText => string.IsNullOrWhiteSpace(Email) ? "—" : Email!;

    public override string ToString() => $"{FullName} ({Login})";
}

public sealed class Barber
{
    public long Id { get; set; }
    public string FullName { get; set; } = "";
    public string? Phone { get; set; }
    public string? Specialization { get; set; }
    public short ExperienceYears { get; set; }
    public bool IsActive { get; set; }
    public int AppointmentCount { get; set; }

    public string PhoneText => string.IsNullOrWhiteSpace(Phone) ? "—" : Phone!;
    public string SpecializationText => string.IsNullOrWhiteSpace(Specialization) ? "—" : Specialization!;
    public string ExperienceText => ExperienceYears + " лет";
    public string ActiveText => IsActive ? "Работает" : "Не активен";

    public string Initials
    {
        get
        {
            var parts = FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "?";
            return parts.Length == 1
                ? parts[0][..1].ToUpperInvariant()
                : (parts[0][..1] + parts[1][..1]).ToUpperInvariant();
        }
    }

    public override string ToString() => FullName;
}

public sealed class Service
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public short DurationMinutes { get; set; }
    public bool IsActive { get; set; }
    public int AppointmentCount { get; set; }

    public string PriceText => Price.ToString("N0") + " ₽";
    public string DurationText => DurationMinutes + " мин";
    public string DescriptionText => string.IsNullOrWhiteSpace(Description) ? "—" : Description!;
    public string ActiveText => IsActive ? "Доступна" : "Скрыта";

    public override string ToString() => $"{Name} · {PriceText}";
}

public sealed class Appointment
{
    public long Id { get; set; }
    public long ClientId { get; set; }
    public string ClientName { get; set; } = "";
    public string? ClientPhone { get; set; }
    public long BarberId { get; set; }
    public string BarberName { get; set; } = "";
    public long ServiceId { get; set; }
    public string ServiceName { get; set; } = "";
    public decimal Price { get; set; }
    public short DurationMinutes { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public string Status { get; set; } = AppointmentStatus.Pending;
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }

    public string DateText => StartsAt.ToString("dd.MM.yyyy");
    public string WeekdayText => StartsAt.ToString("ddd", new System.Globalization.CultureInfo("ru-RU"));
    public string TimeText => StartsAt.ToString("HH:mm") + "–" + EndsAt.ToString("HH:mm");
    public string StartsText => StartsAt.ToString("dd.MM.yyyy HH:mm");
    public string PriceText => Price.ToString("N0") + " ₽";
    public string DurationText => DurationMinutes + " мин";
    public string ClientPhoneText => string.IsNullOrWhiteSpace(ClientPhone) ? "—" : ClientPhone!;
    public string CommentText => string.IsNullOrWhiteSpace(Comment) ? "—" : Comment!;
    public bool IsCancelled => Status == AppointmentStatus.Cancelled;
    public bool IsPast => EndsAt < DateTime.Now;
}

public sealed class AppointmentFilter
{
    public string? Search { get; set; }
    public string? Status { get; set; }
    public DateTime? Date { get; set; }
    public long? BarberId { get; set; }
    public long? ClientId { get; set; }
    public bool IncludePast { get; set; }
    public string Sort { get; set; } = "date_asc";
    public int Limit { get; set; } = 1000;
}

public sealed class DashboardStats
{
    public int TodayTotal { get; set; }
    public int TodayConfirmed { get; set; }
    public int TodayDone { get; set; }
    public int Pending { get; set; }
    public int Upcoming { get; set; }
    public int ClientsTotal { get; set; }
    public int BarbersActive { get; set; }
    public int ServicesActive { get; set; }
    public decimal TodayRevenue { get; set; }
    public decimal WeekRevenue { get; set; }
    public decimal MonthRevenue { get; set; }

    // Для клиента
    public int MyCompleted { get; set; }
    public decimal MySpent { get; set; }
}
