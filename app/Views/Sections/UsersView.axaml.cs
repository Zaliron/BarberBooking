using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using BarberBooking.Data;
using BarberBooking.Infrastructure;
using BarberBooking.Models;
using BarberBooking.Views.Dialogs;

namespace BarberBooking.Views.Sections;

public partial class UsersView : UserControl, IRefreshable
{
    private sealed class RoleOption
    {
        public string Label { get; }
        public short? Id { get; }

        public RoleOption(string label, short? id)
        {
            Label = label;
            Id = id;
        }

        public override string ToString() => Label;
    }

    private readonly ShellView _shell;
    private readonly DispatcherTimer _searchTimer;
    private List<UserAccount> _items = new();
    private bool _ready;

    public UsersView(ShellView shell)
    {
        _shell = shell;
        InitializeComponent();

        _searchTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        _searchTimer.Tick += (_, _) =>
        {
            _searchTimer.Stop();
            Reload();
        };

        RoleFilter.ItemsSource = new List<RoleOption>
        {
            new("Все роли", null),
            new("Администраторы", RoleIds.Admin),
            new("Менеджеры", RoleIds.Manager),
            new("Клиенты", RoleIds.Client)
        };
        RoleFilter.SelectedIndex = 0;

        SortBox.ItemsSource = new[] { "По роли", "По имени", "По логину", "По дате регистрации" };
        SortBox.SelectedIndex = 0;

        Grid.DoubleTapped += (_, _) => OpenEditor();
        _ready = true;
        Refresh();
    }

    public void Refresh() => Reload();

    private void Reload()
    {
        try
        {
            var role = (RoleFilter.SelectedItem as RoleOption)?.Id;
            var sort = SortBox.SelectedIndex switch
            {
                1 => "name",
                2 => "login",
                3 => "created",
                _ => "role"
            };
            _items = UserRepository.Search(SearchBox.Text, role, sort);
            Grid.ItemsSource = _items;
            Grid.SelectedIndex = -1;
            SummaryText.Text = $"Пользователей: {_items.Count}";
        }
        catch (Exception ex)
        {
            _shell.ShowToast(ExceptionTranslator.Translate(ex), true);
        }
    }

    private Window? Owner => TopLevel.GetTopLevel(this) as Window;

    private async void OpenEditor()
    {
        if (Owner is null) return;

        var selected = Grid.SelectedItem as UserAccount;
        var dialog = new UserEditorWindow(_shell.CurrentUser, selected);
        if (await dialog.ShowDialog<bool>(Owner))
        {
            _shell.ShowToast(selected is null ? "Пользователь создан." : "Данные пользователя обновлены.");
            Reload();
        }
    }

    private void OnCreateClick(object? sender, RoutedEventArgs e)
    {
        Grid.SelectedIndex = -1;
        OpenEditor();
    }

    private void OnEditClick(object? sender, RoutedEventArgs e)
    {
        if (Grid.SelectedItem is null)
        {
            _shell.ShowToast("Выберите пользователя в таблице.", true);
            return;
        }
        OpenEditor();
    }

    private async void OnResetPasswordClick(object? sender, RoutedEventArgs e)
    {
        var selected = Grid.SelectedItem as UserAccount;
        if (selected is null || Owner is null)
        {
            _shell.ShowToast("Выберите пользователя в таблице.", true);
            return;
        }

        var dialog = new PasswordResetWindow(_shell.CurrentUser, selected);
        if (await dialog.ShowDialog<bool>(Owner))
        {
            _shell.ShowToast($"Пароль пользователя {selected.Login} изменён.");
        }
    }

    private async void OnDeleteClick(object? sender, RoutedEventArgs e)
    {
        var selected = Grid.SelectedItem as UserAccount;
        if (selected is null || Owner is null)
        {
            _shell.ShowToast("Выберите пользователя в таблице.", true);
            return;
        }

        var confirmed = await ConfirmWindow.Ask(Owner, "Удаление пользователя",
            $"Удалить учётную запись «{selected.Login}» ({selected.FullName})? " +
            "Если у клиента есть записи, удаление будет заблокировано.", "Удалить");

        if (!confirmed) return;

        try
        {
            UserRepository.Delete(_shell.CurrentUser, selected.Id);
            _shell.ShowToast("Пользователь удалён.");
            Reload();
        }
        catch (Exception ex)
        {
            _shell.ShowToast(ExceptionTranslator.Translate(ex), true);
        }
    }

    private void OnSearchChanged(object? sender, TextChangedEventArgs e)
    {
        if (!_ready) return;
        _searchTimer.Stop();
        _searchTimer.Start();
    }

    private void OnRoleFilterChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_ready) Reload();
    }

    private void OnSortChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_ready) Reload();
    }

    private void OnRefreshClick(object? sender, RoutedEventArgs e) => Reload();
}
