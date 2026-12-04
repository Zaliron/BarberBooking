using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using BarberBooking.Data;
using BarberBooking.Infrastructure;
using BarberBooking.Models;
using BarberBooking.Services;
using BarberBooking.Views.Dialogs;

namespace BarberBooking.Views.Sections;

public partial class AppointmentsView : UserControl, IRefreshable
{
    private sealed class FilterOption
    {
        public string Label { get; }
        public long? Id { get; }

        public FilterOption(string label, long? id)
        {
            Label = label;
            Id = id;
        }

        public override string ToString() => Label;
    }

    private static readonly string[] SortKeys =
    {
        "date_asc", "date_desc", "barber", "client", "price_desc", "status"
    };

    private readonly ShellView _shell;
    private readonly DispatcherTimer _searchTimer;
    private List<Appointment> _items = new();
    private bool _ready;

    public AppointmentsView(ShellView shell)
    {
        _shell = shell;
        InitializeComponent();

        _searchTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        _searchTimer.Tick += (_, _) =>
        {
            _searchTimer.Stop();
            Reload();
        };

        Grid.DoubleTapped += OnGridDoubleTapped;
        Grid.SelectionChanged += (_, _) => UpdateButtons();
        DateFilter.PropertyChanged += (_, args) =>
        {
            if (args.Property == DatePicker.SelectedDateProperty && _ready && DateCheck.IsChecked == true)
                Reload();
        };

        if (_shell.CurrentUser.IsClient)
            CreateButton.Content = "Записаться";

        DeleteButton.IsVisible = _shell.CurrentUser.IsAdmin;

        LoadFilters();
        _ready = true;
        Refresh();
    }

    private void LoadFilters()
    {
        StatusFilter.ItemsSource = new[] { "Все" }
            .Concat(AppointmentStatus.All)
            .ToArray();
        StatusFilter.SelectedIndex = 0;

        var options = new List<FilterOption> { new("Все барберы", null) };
        options.AddRange(BarberRepository.GetActive().Select(b => new FilterOption(b.FullName, b.Id)));
        BarberFilter.ItemsSource = options;
        BarberFilter.SelectedIndex = 0;

        SortBox.ItemsSource = new[]
        {
            "Сначала ближайшие", "Сначала поздние", "По барберу",
            "По клиенту", "По стоимости", "По статусу"
        };
        SortBox.SelectedIndex = 0;
    }

    public void Refresh() => Reload();

    private AppointmentFilter BuildFilter() => new()
    {
        Search = SearchBox.Text,
        Status = StatusFilter.SelectedItem as string,
        Date = DateCheck.IsChecked == true ? DateFilter.SelectedDate?.Date : null,
        BarberId = (BarberFilter.SelectedItem as FilterOption)?.Id,
        IncludePast = PastCheck.IsChecked == true,
        Sort = SortKeys[Math.Clamp(SortBox.SelectedIndex, 0, SortKeys.Length - 1)]
    };

    private void Reload()
    {
        try
        {
            _items = AppointmentRepository.Search(_shell.CurrentUser, BuildFilter());
            Grid.ItemsSource = _items;
            Grid.SelectedIndex = -1;

            var sum = _items.Where(a => !a.IsCancelled).Sum(a => a.Price);
            SummaryText.Text = $"Показано записей: {_items.Count} · сумма: {sum:N0} ₽";
            UpdateButtons();
        }
        catch (Exception ex)
        {
            _shell.ShowToast(ExceptionTranslator.Translate(ex), true);
        }
    }

    private void UpdateButtons()
    {
        var selected = Grid.SelectedItem as Appointment;
        EditButton.IsEnabled = selected is not null && BookingRules.CanEdit(selected, _shell.CurrentUser);
        CancelButton.IsEnabled = selected is not null && BookingRules.CanCancel(selected, _shell.CurrentUser);
        DeleteButton.IsEnabled = selected is not null && _shell.CurrentUser.IsAdmin;
    }

    private Window? Owner => TopLevel.GetTopLevel(this) as Window;

    public async void OpenCreate()
    {
        if (Owner is null) return;

        var dialog = new AppointmentEditorWindow(_shell.CurrentUser, null);
        if (await dialog.ShowDialog<bool>(Owner))
        {
            _shell.ShowToast("Запись создана.");
            Reload();
        }
    }

    private void OnCreateClick(object? sender, RoutedEventArgs e) => OpenCreate();

    private async void OnEditClick(object? sender, RoutedEventArgs e) => await EditSelected();

    private async Task EditSelected()
    {
        var item = Grid.SelectedItem as Appointment;
        if (item is null)
        {
            _shell.ShowToast("Выберите запись в таблице.", true);
            return;
        }

        if (!BookingRules.CanEdit(item, _shell.CurrentUser))
        {
            _shell.ShowToast("Эту запись нельзя изменить: проверьте статус и права доступа.", true);
            return;
        }

        if (Owner is null) return;

        var dialog = new AppointmentEditorWindow(_shell.CurrentUser, item.Id);
        if (await dialog.ShowDialog<bool>(Owner))
        {
            _shell.ShowToast("Изменения сохранены.");
            Reload();
        }
    }

    private async void OnGridDoubleTapped(object? sender, TappedEventArgs e) => await EditSelected();

    private async void OnCancelClick(object? sender, RoutedEventArgs e)
    {
        var item = Grid.SelectedItem as Appointment;
        if (item is null || Owner is null)
        {
            _shell.ShowToast("Выберите запись в таблице.", true);
            return;
        }

        if (!BookingRules.CanCancel(item, _shell.CurrentUser))
        {
            _shell.ShowToast("Эту запись нельзя отменить.", true);
            return;
        }

        var confirmed = await ConfirmWindow.Ask(Owner, "Отмена записи",
            $"Отменить запись №{item.Id} — {item.ClientName}, {item.StartsText}, {item.BarberName}?",
            "Отменить запись");

        if (!confirmed) return;

        try
        {
            AppointmentRepository.Cancel(_shell.CurrentUser, item.Id);
            _shell.ShowToast("Запись отменена.");
            Reload();
        }
        catch (Exception ex)
        {
            _shell.ShowToast(ExceptionTranslator.Translate(ex), true);
        }
    }

    private async void OnDeleteClick(object? sender, RoutedEventArgs e)
    {
        var item = Grid.SelectedItem as Appointment;
        if (item is null || Owner is null)
        {
            _shell.ShowToast("Выберите запись в таблице.", true);
            return;
        }

        var confirmed = await ConfirmWindow.Ask(Owner, "Удаление записи",
            $"Удалить запись №{item.Id} без возможности восстановления?",
            "Удалить");

        if (!confirmed) return;

        try
        {
            AppointmentRepository.Delete(_shell.CurrentUser, item.Id);
            _shell.ShowToast("Запись удалена.");
            Reload();
        }
        catch (Exception ex)
        {
            _shell.ShowToast(ExceptionTranslator.Translate(ex), true);
        }
    }

    private async void OnExportClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var topLevel = TopLevel.GetTopLevel(this);
            if (topLevel is null) return;

            if (_items.Count == 0)
            {
                _shell.ShowToast("Нет данных для экспорта.", true);
                return;
            }

            var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Экспорт записей в Excel",
                SuggestedFileName = $"BarberBooking_записи_{DateTime.Now:yyyy-MM-dd}.xlsx",
                DefaultExtension = "xlsx",
                ShowOverwritePrompt = true,
                FileTypeChoices = new[]
                {
                    new FilePickerFileType("Книга Excel (*.xlsx)")
                    {
                        Patterns = new[] { "*.xlsx" }
                    }
                }
            });

            if (file is null) return;

            var path = file.TryGetLocalPath();
            if (string.IsNullOrWhiteSpace(path))
            {
                _shell.ShowToast("Не удалось определить путь для сохранения файла.", true);
                return;
            }

            var subtitle = _shell.CurrentUser.IsClient
                ? $"Клиент: {_shell.CurrentUser.FullName}"
                : $"Все записи, {DateTime.Now:dd.MM.yyyy}";

            ExcelExportService.ExportAppointments(_items, path, subtitle);
            Logger.Info($"Экспорт Excel: {path} ({_items.Count} записей)");
            _shell.ShowToast($"Файл сохранён: {path}");
        }
        catch (Exception ex)
        {
            Logger.Error("Ошибка экспорта в Excel", ex);
            _shell.ShowToast(ExceptionTranslator.Translate(ex), true);
        }
    }

    private async void OnExportPdfClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var topLevel = TopLevel.GetTopLevel(this);
            if (topLevel is null) return;

            if (_items.Count == 0)
            {
                _shell.ShowToast("Нет данных для экспорта.", true);
                return;
            }

            var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Экспорт записей в PDF",
                SuggestedFileName = $"BarberBooking_записи_{DateTime.Now:yyyy-MM-dd}.pdf",
                DefaultExtension = "pdf",
                ShowOverwritePrompt = true,
                FileTypeChoices = new[]
                {
                    new FilePickerFileType("PDF (*.pdf)")
                    {
                        Patterns = new[] { "*.pdf" }
                    }
                }
            });

            if (file is null) return;

            var path = file.TryGetLocalPath();
            if (string.IsNullOrWhiteSpace(path))
            {
                _shell.ShowToast("Не удалось определить путь для сохранения файла.", true);
                return;
            }

            var subtitle = _shell.CurrentUser.IsClient
                ? $"Клиент: {_shell.CurrentUser.FullName}"
                : $"Все записи, {DateTime.Now:dd.MM.yyyy}";

            PdfExportService.ExportAppointments(_items, path, subtitle);
            Logger.Info($"Экспорт PDF: {path} ({_items.Count} записей)");
            _shell.ShowToast($"PDF сохранён: {path}");
        }
        catch (Exception ex)
        {
            Logger.Error("Ошибка экспорта в PDF", ex);
            _shell.ShowToast(ExceptionTranslator.Translate(ex), true);
        }
    }

    private void OnSearchChanged(object? sender, TextChangedEventArgs e)
    {
        if (!_ready) return;
        _searchTimer.Stop();
        _searchTimer.Start();
    }

    private void OnCheckboxFilterChanged(object? sender, RoutedEventArgs e)
    {
        if (_ready) Reload();
    }

    private void OnSelectionFilterChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_ready) Reload();
    }

    private void OnDateCheckClick(object? sender, RoutedEventArgs e)
    {
        DateFilter.IsEnabled = DateCheck.IsChecked == true;
        if (DateFilter.SelectedDate is null && DateCheck.IsChecked == true)
            DateFilter.SelectedDate = DateTimeOffset.Now.Date;
        if (_ready) Reload();
    }

    private void OnResetClick(object? sender, RoutedEventArgs e)
    {
        SearchBox.Text = string.Empty;
        StatusFilter.SelectedIndex = 0;
        BarberFilter.SelectedIndex = 0;
        SortBox.SelectedIndex = 0;
        DateCheck.IsChecked = false;
        DateFilter.SelectedDate = null;
        DateFilter.IsEnabled = false;
        PastCheck.IsChecked = false;
        Reload();
    }

    private void OnRefreshClick(object? sender, RoutedEventArgs e) => Reload();
}
