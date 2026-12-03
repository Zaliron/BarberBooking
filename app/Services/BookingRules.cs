using BarberBooking.Models;

namespace BarberBooking.Services;

/// <summary>Правила доступа и переходов статусов записи (единая точка истины).</summary>
public static class BookingRules
{
    public static bool CanTransition(string from, string to, UserAccount actor)
    {
        if (from == to) return true;
        if (actor.IsClient) return false;

        return (from, to) switch
        {
            (AppointmentStatus.Pending, AppointmentStatus.Confirmed) => true,
            (AppointmentStatus.Pending, AppointmentStatus.Cancelled) => true,
            (AppointmentStatus.Pending, AppointmentStatus.Completed) => actor.IsAdmin,
            (AppointmentStatus.Confirmed, AppointmentStatus.Completed) => true,
            (AppointmentStatus.Confirmed, AppointmentStatus.Cancelled) => true,
            _ => false
        };
    }

    public static IReadOnlyList<string> AllowedStatuses(string current, UserAccount actor)
    {
        var result = new List<string> { current };
        if (actor.IsClient) return result;

        foreach (var status in AppointmentStatus.All)
        {
            if (status != current && CanTransition(current, status, actor))
                result.Add(status);
        }
        return result;
    }

    public static bool CanEdit(Appointment appointment, UserAccount actor)
    {
        if (appointment.Status is AppointmentStatus.Completed or AppointmentStatus.Cancelled)
            return false;

        if (actor.IsStaff) return true;

        return appointment.ClientId == actor.Id && appointment.Status == AppointmentStatus.Pending;
    }

    public static bool CanCancel(Appointment appointment, UserAccount actor)
    {
        if (appointment.Status is not (AppointmentStatus.Pending or AppointmentStatus.Confirmed))
            return false;

        return actor.IsStaff || appointment.ClientId == actor.Id;
    }

    public static bool CanDelete(UserAccount actor) => actor.IsAdmin;
}
