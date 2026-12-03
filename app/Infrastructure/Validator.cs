using System;
using System.Globalization;
using System.Text.RegularExpressions;
using BarberBooking.Models;

namespace BarberBooking.Infrastructure;

/// <summary>Ошибка валидации, текст которой можно показывать пользователю.</summary>
public sealed class ValidationException : Exception
{
    public ValidationException(string message) : base(message) { }
}

/// <summary>Проверка вводимых данных. Все сообщения — на русском языке.</summary>
public static class Validator
{
    private static readonly Regex LoginRegex = new(@"^[A-Za-z0-9_.-]+$", RegexOptions.Compiled);
    private static readonly Regex LetterRegex = new(@"[A-Za-zА-Яа-яЁё]", RegexOptions.Compiled);
    private static readonly Regex DigitRegex = new(@"\d", RegexOptions.Compiled);
    private static readonly Regex PhoneRegex = new(@"^\+?[0-9\s\-()]{7,25}$", RegexOptions.Compiled);
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[A-Za-zА-Яа-я]{2,}$", RegexOptions.Compiled);

    public static string Login(string? value)
    {
        var v = (value ?? string.Empty).Trim();
        if (v.Length is < 3 or > 80)
            throw new ValidationException("Логин должен содержать от 3 до 80 символов.");
        if (!LoginRegex.IsMatch(v))
            throw new ValidationException("Логин может содержать только латинские буквы, цифры, точку, дефис и подчёркивание.");
        return v;
    }

    public static string FullName(string? value)
    {
        var v = (value ?? string.Empty).Trim();
        if (v.Length is < 2 or > 120)
            throw new ValidationException("ФИО должно содержать от 2 до 120 символов.");
        if (!LetterRegex.IsMatch(v))
            throw new ValidationException("ФИО должно содержать буквы.");
        return v;
    }

    public static string Password(string? value)
    {
        var v = value ?? string.Empty;
        if (v.Length < 8)
            throw new ValidationException("Пароль должен содержать не менее 8 символов.");
        if (v.Length > 100)
            throw new ValidationException("Пароль слишком длинный (максимум 100 символов).");
        if (!LetterRegex.IsMatch(v) || !DigitRegex.IsMatch(v))
            throw new ValidationException("Пароль должен содержать и буквы, и цифры.");
        return v;
    }

    public static string PasswordConfirmation(string password, string? confirmation)
    {
        if (!string.Equals(password, confirmation ?? string.Empty, StringComparison.Ordinal))
            throw new ValidationException("Пароли не совпадают.");
        return password;
    }

    public static string? Phone(string? value)
    {
        var v = (value ?? string.Empty).Trim();
        if (v.Length == 0) return null;
        if (!PhoneRegex.IsMatch(v))
            throw new ValidationException("Телефон указан неверно. Пример: +7 900 123-45-67.");
        return v;
    }

    public static string? Email(string? value)
    {
        var v = (value ?? string.Empty).Trim();
        if (v.Length == 0) return null;
        if (v.Length > 120 || !EmailRegex.IsMatch(v))
            throw new ValidationException("Адрес электронной почты указан неверно.");
        return v;
    }

    public static string OptionalText(string? value, int maxLength, string fieldName)
    {
        var v = (value ?? string.Empty).Trim();
        if (v.Length > maxLength)
            throw new ValidationException($"{fieldName}: не более {maxLength} символов.");
        return v;
    }

    public static decimal Price(string? value)
    {
        var raw = (value ?? string.Empty)
            .Replace(" ", "").Replace("\u00A0", "").Replace("₽", "").Replace(",", ".").Trim();
        if (!decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var price))
            throw new ValidationException("Цена должна быть числом. Пример: 1500 или 1500.50.");
        if (price <= 0 || price > 1_000_000)
            throw new ValidationException("Цена должна быть больше нуля и не более 1 000 000 ₽.");
        return decimal.Round(price, 2);
    }

    public static short Duration(string? value)
    {
        var raw = (value ?? string.Empty).Replace("мин", "").Trim();
        if (!short.TryParse(raw, out var minutes) || minutes is < 15 or > 180)
            throw new ValidationException("Длительность услуги должна быть от 15 до 180 минут.");
        return minutes;
    }

    public static short Experience(string? value)
    {
        var raw = (value ?? string.Empty).Replace("лет", "").Trim();
        if (!short.TryParse(raw, out var years) || years is < 0 or > 70)
            throw new ValidationException("Стаж должен быть числом от 0 до 70 лет.");
        return years;
    }

    public static DateTime AppointmentTime(DateTime startsAt, int durationMinutes, bool requireFuture)
    {
        if (startsAt.Minute is not (0 or 30) || startsAt.Second != 0)
            throw new ValidationException("Время записи выбирается с шагом 30 минут (например, 10:00 или 10:30).");
        if (startsAt.Hour is < 9 or > 19)
            throw new ValidationException("Запись возможна только в рабочие часы: с 09:00 до 20:00.");
        if (startsAt.AddMinutes(durationMinutes) > startsAt.Date.AddHours(20))
            throw new ValidationException("Услуга не помещается в рабочий день: барбершоп закрывается в 20:00.");
        if (requireFuture && startsAt <= DateTime.Now)
            throw new ValidationException("Нельзя записать клиента на прошедшее время.");
        return startsAt;
    }
}
