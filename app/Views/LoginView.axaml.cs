using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using BarberBooking.Infrastructure;
using BarberBooking.Models;
using BarberBooking.Services;

namespace BarberBooking.Views;

public partial class LoginView : UserControl
{
    private static readonly IBrush ErrorForeground = new SolidColorBrush(Color.Parse("#E58A8A"));
    private static readonly IBrush SuccessForeground = new SolidColorBrush(Color.Parse("#7FD3A5"));

    public event Action<UserAccount>? LoggedIn;
    public event Action? RegisterRequested;
    public event Action? SettingsRequested;
    public event Action? BackRequested;

    public LoginView(bool bookingIntent = false)
    {
        InitializeComponent();

        LoginBox.KeyDown += OnFieldKeyDown;
        PasswordBox.KeyDown += OnFieldKeyDown;

        if (bookingIntent)
        {
            BookingHint.IsVisible = true;
            BookingHintText.Text = "Войдите или создайте аккаунт, чтобы выбрать мастера и время. "
                                   + "Запись доступна только участникам клуба.";
        }

        LoginBox.Text = bookingIntent ? string.Empty : "admin";
        LoginBox.Focus();
    }

    private void OnFieldKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) TryLogin();
    }

    private void OnLoginClick(object? sender, RoutedEventArgs e) => TryLogin();

    private void TryLogin()
    {
        try
        {
            var user = AuthService.Login(LoginBox.Text ?? string.Empty, PasswordBox.Text ?? string.Empty);
            LoggedIn?.Invoke(user);
        }
        catch (Exception ex)
        {
            ShowError(ExceptionTranslator.Translate(ex));
        }
    }

    private void OnRegisterClick(object? sender, RoutedEventArgs e) => RegisterRequested?.Invoke();

    private void OnSettingsClick(object? sender, RoutedEventArgs e) => SettingsRequested?.Invoke();

    private void OnBackClick(object? sender, RoutedEventArgs e) => BackRequested?.Invoke();

    private void OnTogglePassword(object? sender, RoutedEventArgs e)
        => PasswordBox.PasswordChar = ShowPasswordCheck.IsChecked == true ? '\0' : '●';

    public void ShowError(string message) => ShowMessage(message, true);

    public void ShowInfo(string message) => ShowMessage(message, false);

    private void ShowMessage(string message, bool isError)
    {
        MessagePanel.IsVisible = true;
        MessagePanel.Classes.Clear();
        MessagePanel.Classes.Add(isError ? "errorPanel" : "successPanel");
        MessageText.Text = message;
        MessageText.Foreground = isError ? ErrorForeground : SuccessForeground;
    }
}
