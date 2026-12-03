using BarberBooking.Data;
using BarberBooking.Infrastructure;
using BarberBooking.Models;

namespace BarberBooking.Services;

/// <summary>Вход и регистрация пользователей.</summary>
public static class AuthService
{
    public static UserAccount Login(string login, string password)
    {
        if (string.IsNullOrWhiteSpace(login))
            throw new ValidationException("Введите логин.");
        if (string.IsNullOrWhiteSpace(password))
            throw new ValidationException("Введите пароль.");

        var user = UserRepository.Authenticate(login.Trim(), password, out var error);
        if (user is null)
            throw new ValidationException(error ?? "Неверный логин или пароль.");

        Session.Start(user);
        Logger.Info($"Вход в систему: {user.Login} ({user.RoleName})");
        return user;
    }

    public static UserAccount Register(string login, string fullName, string? phone, string? email,
        string password, string confirmation)
    {
        Validator.PasswordConfirmation(password, confirmation);

        var user = UserRepository.RegisterClient(login, fullName, phone, email, password);
        Session.Start(user);
        Logger.Info($"Регистрация и вход: {user.Login}");
        return user;
    }

    public static void Logout()
    {
        if (Session.Current is { } user)
            Logger.Info($"Выход из системы: {user.Login}");

        Session.End();
    }
}
