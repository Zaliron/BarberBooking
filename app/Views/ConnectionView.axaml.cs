using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using BarberBooking.Configuration;
using BarberBooking.Data;
using BarberBooking.Infrastructure;

namespace BarberBooking.Views;

public partial class ConnectionView : UserControl
{
    private readonly AppSettings _settings;

    public event Action<DatabaseConfig>? Connected;
    public event Action? BackRequested;

    public ConnectionView(AppSettings settings, string? error, bool allowBack)
    {
        InitializeComponent();
        _settings = settings;

        var database = settings.Database;
        HostBox.Text = database.Host;
        PortBox.Text = database.Port.ToString();
        DatabaseBox.Text = database.Database;
        UsernameBox.Text = database.EffectiveUsername;
        PasswordBox.Text = database.Password;
        BackButton.IsVisible = allowBack;

        if (!string.IsNullOrWhiteSpace(error))
            ShowMessage(error, true);
    }

    private DatabaseConfig ReadConfig()
    {
        if (!int.TryParse((PortBox.Text ?? string.Empty).Trim(), out var port) || port is < 1 or > 65535)
            throw new ValidationException("Порт должен быть числом от 1 до 65535.");

        var host = (HostBox.Text ?? string.Empty).Trim();
        if (host.Length == 0) host = "localhost";

        var database = (DatabaseBox.Text ?? string.Empty).Trim();
        if (database.Length == 0)
            throw new ValidationException("Укажите имя базы данных.");

        return new DatabaseConfig
        {
            Host = host,
            Port = port,
            Database = database,
            Username = (UsernameBox.Text ?? string.Empty).Trim(),
            Password = PasswordBox.Text ?? string.Empty
        };
    }

    private async void OnConnectClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var config = ReadConfig();
            SetBusy(true, "Подключение к PostgreSQL…");

            await Task.Run(() => DatabaseBootstrapper.Prepare(config));

            _settings.Database = config;
            _settings.Save();

            ShowMessage("Подключение установлено. База данных и таблицы готовы.", false);
            Connected?.Invoke(config);
        }
        catch (Exception ex)
        {
            Logger.Error("Ошибка подключения к базе данных", ex);
            ShowMessage(ExceptionTranslator.Translate(ex), true);
        }
        finally
        {
            SetBusy(false, null);
        }
    }

    private async void OnTestClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var config = ReadConfig();
            SetBusy(true, "Проверка соединения…");

            var ok = await Db.TestConnectionAsync(config.BuildConnectionString("postgres"));
            ShowMessage(ok
                ? "Сервер PostgreSQL отвечает. Можно подключаться."
                : "Сервер не отвечает. Проверьте, что Postgres.app запущен и порт указан верно.", !ok);
        }
        catch (Exception ex)
        {
            ShowMessage(ExceptionTranslator.Translate(ex), true);
        }
        finally
        {
            SetBusy(false, null);
        }
    }

    private void OnBackClick(object? sender, RoutedEventArgs e) => BackRequested?.Invoke();

    private void SetBusy(bool busy, string? message)
    {
        ConnectButton.IsEnabled = !busy;
        TestButton.IsEnabled = !busy;
        ConnectButton.Content = busy ? "ПОДКЛЮЧЕНИЕ…" : "ПОДКЛЮЧИТЬСЯ";
        if (message is not null) ShowMessage(message, false);
    }

    private void ShowMessage(string message, bool isError)
    {
        MessagePanel.IsVisible = true;
        MessagePanel.Classes.Clear();
        MessagePanel.Classes.Add(isError ? "errorPanel" : "successPanel");
        MessageText.Text = message;
        MessageText.Foreground = new SolidColorBrush(Color.Parse(isError ? "#E58A8A" : "#7FD3A5"));
    }
}
