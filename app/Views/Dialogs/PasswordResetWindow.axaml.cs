using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using BarberBooking.Data;
using BarberBooking.Infrastructure;
using BarberBooking.Models;

namespace BarberBooking.Views.Dialogs;

public partial class PasswordResetWindow : Window
{
    private readonly UserAccount _actor;
    private readonly UserAccount _user;

    public PasswordResetWindow(UserAccount actor, UserAccount user)
    {
        _actor = actor;
        _user = user;
        InitializeComponent();
        SubtitleText.Text = $"Пользователь: {user.FullName} ({user.Login})";
        PasswordBox.Focus();
    }

    private void OnSaveClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var password = PasswordBox.Text ?? string.Empty;
            Validator.PasswordConfirmation(password, ConfirmBox.Text);
            UserRepository.ResetPassword(_actor, _user.Id, password);
            Close(true);
        }
        catch (Exception ex)
        {
            MessagePanel.IsVisible = true;
            MessageText.Text = ExceptionTranslator.Translate(ex);
            MessageText.Foreground = new SolidColorBrush(Color.Parse("#E58A8A"));
        }
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e) => Close(false);
}
