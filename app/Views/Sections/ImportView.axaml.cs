using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using BarberBooking.Infrastructure;
using BarberBooking.Models;
using BarberBooking.Services;
using BarberBooking.Views.Dialogs;

namespace BarberBooking.Views.Sections;

/// <summary>Импорт клиентов из Excel/CSV с предпросмотром и проверкой данных.</summary>
public partial class ImportView : UserControl, IRefreshable
{
    private readonly ShellView _shell;
    private ImportPreview? _preview;

    public ImportView(ShellView shell)
    {
        _shell = shell;
        InitializeComponent();
    }

    public void Refresh()
    {
        // Предпросмотр сохраняется между переключениями разделов.
    }

    private Window? Owner => TopLevel.GetTopLevel(this) as Window;

    private async void OnChooseFileClick(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Файл импорта клиентов",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Excel или CSV")
                {
                    Patterns = new[] { "*.xlsx", "*.csv" }
                }
            }
        });

        var file = files.FirstOrDefault();
        if (file is null) return;

        var path = file.TryGetLocalPath();
        if (string.IsNullOrWhiteSpace(path))
        {
            _shell.ShowToast("Не удалось определить путь к файлу.", true);
            return;
        }

        FileBox.Text = path;
        LoadPreview(path);
    }

    private void LoadPreview(string path)
    {
        try
        {
            _preview = ImportService.Preview(path);
            PreviewGrid.ItemsSource = _preview.Rows;
            ImportButton.IsEnabled = _preview.Valid > 0;
            ResultText.Text = "";
            SummaryText.Text = $"{_preview.FileName} · {_preview.Summary}";
        }
        catch (Exception ex)
        {
            _preview = null;
            PreviewGrid.ItemsSource = null;
            ImportButton.IsEnabled = false;
            SummaryText.Text = "Предпросмотр не сформирован.";
            _shell.ShowToast(ExceptionTranslator.Translate(ex), true);
        }
    }

    private async void OnTemplateClick(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Сохранить шаблон импорта",
            SuggestedFileName = "Шаблон_импорта_клиентов.xlsx",
            DefaultExtension = "xlsx",
            ShowOverwritePrompt = true,
            FileTypeChoices = new[]
            {
                new FilePickerFileType("Книга Excel (*.xlsx)") { Patterns = new[] { "*.xlsx" } }
            }
        });

        if (file is null) return;
        var path = file.TryGetLocalPath();
        if (string.IsNullOrWhiteSpace(path)) return;

        try
        {
            ImportService.CreateTemplate(path);
            _shell.ShowToast($"Шаблон сохранён: {path}");
        }
        catch (Exception ex)
        {
            _shell.ShowToast(ExceptionTranslator.Translate(ex), true);
        }
    }

    private async void OnImportClick(object? sender, RoutedEventArgs e)
    {
        if (_preview is null || Owner is null)
        {
            _shell.ShowToast("Сначала выберите файл с данными.", true);
            return;
        }

        var confirmed = await ConfirmWindow.Ask(Owner, "Импорт клиентов",
            $"Добавить в базу {_preview.Valid} клиентов из файла «{_preview.FileName}»? "
            + $"Строк с ошибками будет пропущено: {_preview.Invalid}.", "Импортировать");

        if (!confirmed) return;

        try
        {
            var result = ImportService.Import(_preview, _shell.CurrentUser);
            ResultText.Text = result.Summary;
            ImportButton.IsEnabled = false;
            PreviewGrid.ItemsSource = null;
            PreviewGrid.ItemsSource = _preview.Rows;
            SummaryText.Text = $"{_preview.FileName} · {result.Summary}";
            _shell.ShowToast($"Импорт завершён: добавлено {result.Imported} клиентов.");
        }
        catch (Exception ex)
        {
            _shell.ShowToast(ExceptionTranslator.Translate(ex), true);
        }
    }
}
