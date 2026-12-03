using BarberBooking.Models;

namespace BarberBooking.Services;

/// <summary>Текущая сессия пользователя.</summary>
public static class Session
{
    public static UserAccount? Current { get; private set; }

    public static bool IsAuthenticated => Current is not null;

    public static void Start(UserAccount user) => Current = user;

    public static void End() => Current = null;

    public static UserAccount Require() =>
        Current ?? throw new System.InvalidOperationException("Нет активной сессии пользователя.");
}
