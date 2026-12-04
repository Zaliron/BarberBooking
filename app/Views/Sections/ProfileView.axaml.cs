using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using BarberBooking.Data;
using BarberBooking.Infrastructure;
using BarberBooking.Models;

namespace BarberBooking.Views.Sections;

public partial class ProfileView : UserControl, IRefreshable
{
    private static readonly IBrush SuccessForeground = new SolidColorBrush(Color.Parse("#7FD3A5"));
    private static readonly IBrush ErrorForeground = new SolidColorBrush(Color.Parse("#E58A8A"));

    private readonly ShellView _shell;

    public ProfileView(ShellView shell)
    {
        _shell = shell;
        InitializeComponent();
        Populate();
    }

    public void Refresh() => Populate();

    private void Populate()
    {
        var user = _shell.CurrentUser;
        AvatarText.Text = user.Initials;
        NameText.Text = user.FullName;
        RoleText.Text = user.RoleName;
        LoginText.Text = $"Логин: {user.Login} · в системе с {user.CreatedText}";
        StatusText.Text = user.ActiveText;
        FullNameBox.Text = user.FullName;
        PhoneBox.Text = user.Phone;
        EmailBox.Text = user.Email;
    }

    private void OnSaveProfileClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            UserRepository.UpdateProfile(_shell.CurrentUser.Id, FullNameBox.Text ?? string.Empty,
                PhoneBox.Text, EmailBox.Text);

            var refreshed = UserRepository.GetById(_shell.CurrentUser.Id);
            if (refreshed is not null)
            {
                _shell.CurrentUser.FullName = refreshed.FullName;
                _shell.CurrentUser.Phone = refreshed.Phone;
                _shell.CurrentUser.Email = refreshed.Email;
            }

            _shell.RefreshUserHeader();
            Populate();
            ShowMessage("Личные данные сохранены.", false);
        }
        catch (Exception ex)
        {
            ShowMessage(ExceptionTranslator.Translate(ex), true);
        }
    }

    private void OnChangePasswordClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var newPassword = NewPasswordBox.Text ?? string.Empty;
            Validator.PasswordConfirmation(newPassword, ConfirmPasswordBox.Text);

            UserRepository.ChangeOwnPassword(_shell.CurrentUser.Id,
                CurrentPasswordBox.Text ?? string.Empty, newPassword);

            CurrentPasswordBox.Text = string.Empty;
            NewPasswordBox.Text = string.Empty;
            ConfirmPasswordBox.Text = string.Empty;
            ShowMessage("Пароль изменён. Используйте новый пароль при следующем входе.", false);
        }
        catch (Exception ex)
        {
            ShowMessage(ExceptionTranslator.Translate(ex), true);
        }
    }

    private void ShowMessage(string message, bool error)
    {
        MessagePanel.IsVisible = true;
        MessagePanel.Classes.Clear();
        MessagePanel.Classes.Add(error ? "errorPanel" : "successPanel");
        MessageText.Text = message;
        MessageText.Foreground = error ? ErrorForeground : SuccessForeground;
    }
}
