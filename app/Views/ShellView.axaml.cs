using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using BarberBooking.Models;
using BarberBooking.Views.Sections;

namespace BarberBooking.Views;

/// <summary>Главное окно после входа: боковая навигация и разделы по ролям.</summary>
public partial class ShellView : UserControl
{
    private sealed record Section(string Title, string Subtitle, Func<UserControl> Factory);

    private readonly Dictionary<string, Section> _sections = new();
    private readonly Dictionary<string, Button> _navButtons = new();
    private readonly Dictionary<string, UserControl> _cache = new();
    private DispatcherTimer? _toastTimer;

    public UserAccount CurrentUser { get; }
    public event Action? LoggedOut;

    public ShellView(UserAccount user)
    {
        CurrentUser = user;
        InitializeComponent();

        UserNameText.Text = user.FullName;
        UserRoleText.Text = user.RoleName;
        AvatarText.Text = user.Initials;
        HeaderAvatarText.Text = user.Initials;
        DateText.Text = DateTime.Now.ToString("dddd, d MMMM", new CultureInfo("ru-RU"));

        BuildSections();
        BuildNavigation();
        Navigate(user.IsClient ? "appointments" : "dashboard");
    }

    private void BuildSections()
    {
        _sections["dashboard"] = new Section(
            CurrentUser.IsClient ? "Главная" : "Панель управления",
            CurrentUser.IsClient
                ? "Ваши визиты и ближайшая запись"
                : "Ключевые показатели барбершопа на сегодня",
            () => new DashboardView(this));

        _sections["appointments"] = new Section(
            CurrentUser.IsClient ? "Мои записи" : "Записи на приём",
            CurrentUser.IsClient
                ? "Ваши визиты в барбершоп"
                : "Расписание, поиск и управление записями",
            () => new AppointmentsView(this));

        if (CurrentUser.IsStaff)
        {
            _sections["barbers"] = new Section(
                "Барберы", "Мастера барбершопа и их загрузка",
                () => new BarbersView(this));

            _sections["services"] = new Section(
                "Услуги", "Прайс-лист и длительность процедур",
                () => new ServicesView(this));
        }

        if (CurrentUser.IsAdmin)
        {
            _sections["users"] = new Section(
                "Пользователи", "Учётные записи и права доступа",
                () => new UsersView(this));

            _sections["import"] = new Section(
                "Импорт клиентов", "Загрузка данных из Excel или CSV",
                () => new ImportView(this));

            _sections["macros"] = new Section(
                "Макросы", "Автоматизированные операции с базой данных",
                () => new MacrosView(this));

            _sections["monitoring"] = new Section(
                "Мониторинг", "Состояние PostgreSQL и активные сессии",
                () => new MonitoringView(this));
        }

        _sections["profile"] = new Section(
            "Профиль", "Личные данные и безопасность",
            () => new ProfileView(this));
    }

    private void BuildNavigation()
    {
        var items = new List<(string Key, string Label)>
        {
            ("dashboard", CurrentUser.IsClient ? "Главная" : "Панель управления"),
            ("appointments", CurrentUser.IsClient ? "Мои записи" : "Записи")
        };

        if (CurrentUser.IsStaff)
        {
            items.Add(("barbers", "Барберы"));
            items.Add(("services", "Услуги"));
        }

        if (CurrentUser.IsAdmin)
            items.Add(("users", "Пользователи"));

        if (CurrentUser.IsAdmin)
        {
            items.Add(("import", "Импорт клиентов"));
            items.Add(("macros", "Макросы"));
            items.Add(("monitoring", "Мониторинг"));
        }

        items.Add(("profile", "Профиль"));

        foreach (var (key, label) in items)
        {
            var button = new Button
            {
                Content = label,
                Tag = key,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch
            };
            button.Classes.Add("nav");
            button.Click += (_, _) => Navigate(key);

            _navButtons[key] = button;
            NavPanel.Children.Add(button);
        }
    }

    public void OpenNewAppointment()
    {
        Navigate("appointments");
        if (_cache.TryGetValue("appointments", out var view) && view is AppointmentsView appointments)
            appointments.OpenCreate();
    }

    public void RefreshUserHeader()
    {
        UserNameText.Text = CurrentUser.FullName;
        UserRoleText.Text = CurrentUser.RoleName;
        AvatarText.Text = CurrentUser.Initials;
        HeaderAvatarText.Text = CurrentUser.Initials;
    }

    public void Navigate(string key)
    {
        if (!_sections.TryGetValue(key, out var section)) return;

        foreach (var (navKey, button) in _navButtons)
            SetClass(button, "active", navKey == key);

        TitleText.Text = section.Title;
        SubtitleText.Text = section.Subtitle;

        if (!_cache.TryGetValue(key, out var view))
        {
            view = section.Factory();
            _cache[key] = view;
        }

        if (view is IRefreshable refreshable)
            refreshable.Refresh();

        SectionHost.Content = view;
    }

    public void ShowToast(string message, bool error = false)
    {
        Toast.IsVisible = true;
        ToastText.Text = message;
        Toast.Classes.Clear();
        Toast.Classes.Add(error ? "errorPanel" : "successPanel");
        ToastText.Foreground = new SolidColorBrush(Color.Parse(error ? "#E58A8A" : "#7FD3A5"));

        _toastTimer?.Stop();
        _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };
        _toastTimer.Tick += (_, _) =>
        {
            Toast.IsVisible = false;
            _toastTimer?.Stop();
        };
        _toastTimer.Start();
    }

    private void OnLogoutClick(object? sender, RoutedEventArgs e) => LoggedOut?.Invoke();

    private static void SetClass(Control control, string name, bool enabled)
    {
        if (enabled)
        {
            if (!control.Classes.Contains(name)) control.Classes.Add(name);
        }
        else
        {
            control.Classes.Remove(name);
        }
    }
}

/// <summary>Раздел, который умеет обновлять данные при повторном открытии.</summary>
public interface IRefreshable
{
    void Refresh();
}
