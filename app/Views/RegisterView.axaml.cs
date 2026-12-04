using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using BarberBooking.Infrastructure;
using BarberBooking.Models;
using BarberBooking.Services;

namespace BarberBooking.Views;

public partial class RegisterView : UserControl
{
    public event Action<UserAccount>? Registered;
    public event Action? BackRequested;

    public RegisterView()
    {
        InitializeComponent();
        FullNameBox.Focus();
    }

    private void OnRegisterClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var user = AuthService.Register(
                LoginBox.Text ?? string.Empty,
                FullNameBox.Text ?? string.Empty,
                PhoneBox.Text,
                EmailBox.Text,
                PasswordBox.Text ?? string.Empty,
                ConfirmBox.Text ?? string.Empty);

            Registered?.Invoke(user);
        }
        catch (Exception ex)
        {
            ShowError(ExceptionTranslator.Translate(ex));
        }
    }

    private void OnBackClick(object? sender, RoutedEventArgs e) => BackRequested?.Invoke();

    private void OnTogglePassword(object? sender, RoutedEventArgs e)
    {
        var mask = ShowPasswordCheck.IsChecked == true ? '\0' : '●';
        PasswordBox.PasswordChar = mask;
        ConfirmBox.PasswordChar = mask;
    }

    private void ShowError(string message)
    {
        MessagePanel.IsVisible = true;
        MessageText.Text = message;
        MessageText.Foreground = new SolidColorBrush(Color.Parse("#E58A8A"));
    }
}
