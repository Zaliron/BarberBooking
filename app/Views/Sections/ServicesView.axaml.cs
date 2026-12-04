using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using BarberBooking.Data;
using BarberBooking.Infrastructure;
using BarberBooking.Models;
using BarberBooking.Views.Dialogs;

namespace BarberBooking.Views.Sections;

public partial class ServicesView : UserControl, IRefreshable
{
    private readonly ShellView _shell;
    private readonly DispatcherTimer _searchTimer;
    private List<Service> _items = new();
    private bool _ready;

    public ServicesView(ShellView shell)
    {
        _shell = shell;
        InitializeComponent();

        _searchTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        _searchTimer.Tick += (_, _) =>
        {
            _searchTimer.Stop();
            Reload();
        };

        DeleteButton.IsVisible = shell.CurrentUser.IsAdmin;

        StatusFilter.ItemsSource = new[] { "Доступные", "Все", "Скрытые" };
        StatusFilter.SelectedIndex = 0;
        SortBox.ItemsSource = new[] { "По названию", "По цене", "По длительности", "По записям" };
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
            var status = Math.Max(0, StatusFilter.SelectedIndex);
            var sort = SortBox.SelectedIndex switch
            {
                1 => "price",
                2 => "duration",
                3 => "appointments",
                _ => "name"
            };

            _items = ServiceRepository.Search(SearchBox.Text, status != 0, sort);
            if (status == 2) _items = _items.Where(s => !s.IsActive).ToList();

            Grid.ItemsSource = _items;
            Grid.SelectedIndex = -1;
            SummaryText.Text = $"Услуг: {_items.Count} · средняя цена: " +
                               (_items.Count > 0 ? _items.Average(s => s.Price).ToString("N0") + " ₽" : "—");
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

        var selected = Grid.SelectedItem as Service;
        var dialog = new ServiceEditorWindow(_shell.CurrentUser, selected?.Id);
        if (await dialog.ShowDialog<bool>(Owner))
        {
            _shell.ShowToast(selected is null ? "Услуга добавлена." : "Услуга обновлена.");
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
            _shell.ShowToast("Выберите услугу в таблице.", true);
            return;
        }
        OpenEditor();
    }

    private async void OnDeleteClick(object? sender, RoutedEventArgs e)
    {
        var selected = Grid.SelectedItem as Service;
        if (selected is null || Owner is null)
        {
            _shell.ShowToast("Выберите услугу в таблице.", true);
            return;
        }

        var confirmed = await ConfirmWindow.Ask(Owner, "Удаление услуги",
            $"Удалить услугу «{selected.Name}»? Действие необратимо.", "Удалить");

        if (!confirmed) return;

        try
        {
            ServiceRepository.Delete(_shell.CurrentUser, selected.Id);
            _shell.ShowToast("Услуга удалена.");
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

    private void OnSelectionFilterChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_ready) Reload();
    }

    private void OnRefreshClick(object? sender, RoutedEventArgs e) => Reload();
}
