using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using BarberBooking.Data;

namespace BarberBooking.Views;

/// <summary>
/// Публичная витрина клуба: услуги и мастера видны гостю,
/// а запись начинается только после входа в личный кабинет.
/// </summary>
public partial class LandingView : UserControl
{
    public event Action? LoginRequested;
    public event Action? RegisterRequested;
    public event Action? BookRequested;
    public event Action? SettingsRequested;

    public LandingView()
    {
        InitializeComponent();
        LoadShowcase();
    }

    private void LoadShowcase()
    {
        try
        {
            var active = ServiceRepository.GetActive();
            var featured = new[]
            {
                "Мужская стрижка",
                "Комплекс: стрижка и борода",
                "Королевское бритьё",
                "Оформление бороды"
            };
            var shown = featured
                .Select(name => active.FirstOrDefault(s => s.Name == name))
                .Where(s => s is not null)
                .Select(s => s!)
                .ToList();

            foreach (var service in active)
            {
                if (shown.Count >= 4) break;
                if (shown.All(s => s.Id != service.Id)) shown.Add(service);
            }

            ServicesList.ItemsSource = shown.Take(4).ToList();
            MastersList.ItemsSource = BarberRepository.GetActive().Take(3).ToList();
        }
        catch
        {
            // Витрина не должна блокировать вход, если база временно недоступна.
        }
    }

    private void OnServicesClick(object? sender, RoutedEventArgs e) => ScrollTo(ServicesSection);

    private void OnMastersClick(object? sender, RoutedEventArgs e) => ScrollTo(MastersSection);

    private void OnPhilosophyClick(object? sender, RoutedEventArgs e) => ScrollTo(PhilosophySection);

    private void ScrollTo(Control target)
    {
        if (PageScroll.Content is not Visual content) return;

        var point = target.TranslatePoint(new Point(0, 0), content);
        if (point is null) return;

        PageScroll.Offset = new Vector(0, Math.Max(0, point.Value.Y - 24));
    }

    private void OnLoginClick(object? sender, RoutedEventArgs e) => LoginRequested?.Invoke();

    private void OnRegisterClick(object? sender, RoutedEventArgs e) => RegisterRequested?.Invoke();

    private void OnBookClick(object? sender, RoutedEventArgs e) => BookRequested?.Invoke();

    private void OnSettingsClick(object? sender, RoutedEventArgs e) => SettingsRequested?.Invoke();
}
