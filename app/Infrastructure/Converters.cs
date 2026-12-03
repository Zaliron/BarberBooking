using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using BarberBooking.Models;

namespace BarberBooking.Infrastructure;

/// <summary>Цвет текста статуса записи.</summary>
public sealed class StatusToBrushConverter : IValueConverter
{
    private static readonly IBrush Pending = new SolidColorBrush(Color.Parse("#E5C07B"));
    private static readonly IBrush Confirmed = new SolidColorBrush(Color.Parse("#7FB6E8"));
    private static readonly IBrush Completed = new SolidColorBrush(Color.Parse("#6FCF97"));
    private static readonly IBrush Cancelled = new SolidColorBrush(Color.Parse("#E06C75"));
    private static readonly IBrush Unknown = new SolidColorBrush(Color.Parse("#9A9489"));

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        (value as string) switch
        {
            AppointmentStatus.Pending => Pending,
            AppointmentStatus.Confirmed => Confirmed,
            AppointmentStatus.Completed => Completed,
            AppointmentStatus.Cancelled => Cancelled,
            _ => Unknown
        };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Фон «бейджа» статуса записи.</summary>
public sealed class StatusToBackgroundConverter : IValueConverter
{
    private static readonly IBrush Pending = new SolidColorBrush(Color.Parse("#3A2F16"));
    private static readonly IBrush Confirmed = new SolidColorBrush(Color.Parse("#152634"));
    private static readonly IBrush Completed = new SolidColorBrush(Color.Parse("#12281C"));
    private static readonly IBrush Cancelled = new SolidColorBrush(Color.Parse("#2E1518"));
    private static readonly IBrush Unknown = new SolidColorBrush(Color.Parse("#22222A"));

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        (value as string) switch
        {
            AppointmentStatus.Pending => Pending,
            AppointmentStatus.Confirmed => Confirmed,
            AppointmentStatus.Completed => Completed,
            AppointmentStatus.Cancelled => Cancelled,
            _ => Unknown
        };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Цвет индикатора активности (true — зелёный, false — красный).</summary>
public sealed class ActiveToBrushConverter : IValueConverter
{
    private static readonly IBrush Active = new SolidColorBrush(Color.Parse("#6FCF97"));
    private static readonly IBrush Inactive = new SolidColorBrush(Color.Parse("#E06C75"));

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? Active : Inactive;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
