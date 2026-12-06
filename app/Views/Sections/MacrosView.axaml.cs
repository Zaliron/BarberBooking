using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using BarberBooking.Data;
using BarberBooking.Infrastructure;
using BarberBooking.Models;
using BarberBooking.Views.Dialogs;

namespace BarberBooking.Views.Sections;

/// <summary>Запуск серверных макросов и журнал их выполнения.</summary>
public partial class MacrosView : UserControl, IRefreshable
{
    private readonly ShellView _shell;

    public MacrosView(ShellView shell)
    {
        _shell = shell;
        InitializeComponent();
        Refresh();
    }

    public void Refresh()
    {
        try
        {
            var summary = MacroRepository.GetSummary();
            PendingText.Text = $"Ожидают: {summary.Pending}";
            PastText.Text = $"К закрытию: {summary.PastConfirmed}";
            PercentBox.Watermark = $"Активных услуг: {summary.ActiveServices}";

            var log = MacroRepository.GetLog();
            LogGrid.ItemsSource = log;
            LogCountText.Text = $"последние {log.Count}";
            UpdatedText.Text = "Обновлено " + DateTime.Now.ToString("HH:mm:ss");
        }
        catch (Exception ex)
        {
            _shell.ShowToast(ExceptionTranslator.Translate(ex), true);
        }
    }

    private Window? Owner => TopLevel.GetTopLevel(this) as Window;

    private async void OnRunClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string code } || Owner is null) return;

        var macro = MacroRepository.Macros.FirstOrDefault(m => m.Code == code);
        if (macro is null) return;

        var parameter = macro.HasParameter ? PercentBox.Text : null;
        var confirmed = await ConfirmWindow.Ask(Owner, "Выполнение макроса",
            $"Выполнить «{macro.Title}»?{Environment.NewLine}{macro.Description}", "Выполнить");

        if (!confirmed) return;

        try
        {
            var affected = MacroRepository.Run(_shell.CurrentUser, code, parameter);
            _shell.ShowToast($"Макрос «{macro.Title}» выполнен. Изменено записей: {affected}.");
            Refresh();
        }
        catch (Exception ex)
        {
            _shell.ShowToast(ExceptionTranslator.Translate(ex), true);
        }
    }

    private void OnRefreshClick(object? sender, RoutedEventArgs e) => Refresh();
}
