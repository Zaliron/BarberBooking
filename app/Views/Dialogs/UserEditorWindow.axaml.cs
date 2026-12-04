using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using BarberBooking.Data;
using BarberBooking.Infrastructure;
using BarberBooking.Models;

namespace BarberBooking.Views.Dialogs;

public partial class UserEditorWindow : Window
{
    private sealed class RoleOption
    {
        public short Id { get; }
        public string Name { get; }

        public RoleOption(short id, string name)
        {
            Id = id;
            Name = name;
        }

        public override string ToString() => Name;
    }

    private readonly UserAccount _actor;
    private readonly UserAccount? _user;

    public UserEditorWindow(UserAccount actor, UserAccount? user)
    {
        _actor = actor;
        _user = user;
        InitializeComponent();

        RoleBox.ItemsSource = RoleIds.All.Select(id => new RoleOption(id, RoleIds.Name(id))).ToList();

        if (user is null)
        {
            RoleBox.SelectedIndex = RoleIds.All.ToList().IndexOf(RoleIds.Client);
            return;
        }

        HeaderText.Text = "Данные пользователя";
        SaveButton.Content = "Сохранить изменения";
        PasswordPanel.IsVisible = false;
        LoginBox.Text = user.Login;
        LoginBox.IsEnabled = false;
        FullNameBox.Text = user.FullName;
        PhoneBox.Text = user.Phone;
        EmailBox.Text = user.Email;
        RoleBox.SelectedIndex = RoleIds.All.ToList().IndexOf(user.RoleId);
        ActiveCheck.IsChecked = user.IsActive;
    }

    private RoleOption? SelectedRole => RoleBox.SelectedItem as RoleOption;

    private void OnSaveClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var role = SelectedRole ?? throw new ValidationException("Выберите роль пользователя.");

            if (_user is null)
            {
                UserRepository.Create(_actor, LoginBox.Text ?? string.Empty, FullNameBox.Text ?? string.Empty,
                    PhoneBox.Text, EmailBox.Text, PasswordBox.Text ?? string.Empty, role.Id,
                    ActiveCheck.IsChecked == true);
            }
            else
            {
                UserRepository.Update(_actor, _user.Id, FullNameBox.Text ?? string.Empty, PhoneBox.Text,
                    EmailBox.Text, role.Id, ActiveCheck.IsChecked == true);
            }

            Close(true);
        }
        catch (Exception ex)
        {
            ShowError(ExceptionTranslator.Translate(ex));
        }
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e) => Close(false);

    private void ShowError(string message)
    {
        MessagePanel.IsVisible = true;
        MessageText.Text = message;
        MessageText.Foreground = new SolidColorBrush(Color.Parse("#E58A8A"));
    }
}
