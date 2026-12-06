using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using BarberBooking.Configuration;
using BarberBooking.Data;
using BarberBooking.Infrastructure;
using BarberBooking.Models;
using BarberBooking.Services;
using BarberBooking.Views;

namespace BarberBooking;

public partial class MainWindow : Window
{
    private readonly AppSettings _settings;
    private bool _databaseReady;
    private bool _pendingBooking;

    public MainWindow()
    {
        InitializeComponent();
        _settings = AppSettings.Load();
        Opened += OnOpened;
    }

    private async void OnOpened(object? sender, EventArgs e)
    {
        Opened -= OnOpened;
        await ConnectAsync();
    }

    private async Task ConnectAsync()
    {
        ShowLoading("Подключение к PostgreSQL…");

        try
        {
            await Task.Run(() => DatabaseBootstrapper.Prepare(_settings.Database));
            _databaseReady = true;
            ShowLanding();
        }
        catch (Exception ex)
        {
            Logger.Error("Не удалось подключиться к базе данных", ex);
            ShowConnection(ExceptionTranslator.Translate(ex));
        }
    }

    private void ShowLoading(string text)
    {
        var panel = new StackPanel
        {
            Spacing = 16,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        panel.Children.Add(new TextBlock
        {
            Text = "BARBERBOOKING",
            FontFamily = new FontFamily("Georgia"),
            FontSize = 30,
            Foreground = (IBrush?)this.FindResource("GoldBrush") ?? Brushes.Gold,
            HorizontalAlignment = HorizontalAlignment.Center
        });

        panel.Children.Add(new TextBlock
        {
            Text = text,
            FontSize = 14,
            Foreground = (IBrush?)this.FindResource("MutedBrush") ?? Brushes.Gray,
            HorizontalAlignment = HorizontalAlignment.Center
        });

        var progress = new ProgressBar
        {
            IsIndeterminate = true,
            Width = 260,
            Height = 4,
            Foreground = (IBrush?)this.FindResource("GoldBrush") ?? Brushes.Gold,
            Background = (IBrush?)this.FindResource("SurfaceAltBrush") ?? Brushes.DimGray
        };
        panel.Children.Add(progress);

        RootHost.Content = panel;
    }

    /// <summary>Публичная витрина: гость видит клуб, но запись начинается после входа.</summary>
    private void ShowLanding()
    {
        _pendingBooking = false;
        var view = new LandingView();
        view.LoginRequested += () => ShowLogin();
        view.RegisterRequested += ShowRegister;
        view.BookRequested += () =>
        {
            _pendingBooking = true;
            ShowLogin(bookingIntent: true);
        };
        view.SettingsRequested += () => ShowConnection(null, allowBack: _databaseReady);
        RootHost.Content = view;
    }

    public void ShowLogin(string? message = null, bool error = false, bool bookingIntent = false)
    {
        var view = new LoginView(bookingIntent);
        view.LoggedIn += OnLoggedIn;
        view.RegisterRequested += ShowRegister;
        view.SettingsRequested += () => ShowConnection(null, allowBack: _databaseReady);
        view.BackRequested += ShowLanding;
        RootHost.Content = view;

        if (!string.IsNullOrWhiteSpace(message))
        {
            if (error) view.ShowError(message);
            else view.ShowInfo(message);
        }
    }

    private void ShowRegister()
    {
        var view = new RegisterView();
        view.Registered += OnLoggedIn;
        view.BackRequested += () =>
        {
            if (_databaseReady) ShowLanding();
            else ShowLogin();
        };
        RootHost.Content = view;
    }

    private void OnLoggedIn(UserAccount user)
    {
        var shell = new ShellView(user);
        shell.LoggedOut += () =>
        {
            AuthService.Logout();
            _pendingBooking = false;
            ShowLanding();
        };
        RootHost.Content = shell;

        if (_pendingBooking)
        {
            _pendingBooking = false;
            Dispatcher.UIThread.Post(shell.OpenNewAppointment);
        }
    }

    private void ShowConnection(string? error, bool allowBack = false)
    {
        var view = new ConnectionView(_settings, error, allowBack);
        view.Connected += async database =>
        {
            _settings.Database = database;
            _settings.Save();
            await ConnectAsync();
        };
        view.BackRequested += () =>
        {
            if (_databaseReady) ShowLanding();
            else ShowLogin();
        };
        RootHost.Content = view;
    }
}
