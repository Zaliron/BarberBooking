using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using BarberBooking.Data;
using BarberBooking.Infrastructure;

namespace BarberBooking.Views.Sections;

/// <summary>Мониторинг PostgreSQL: соединения, кэш, сессии, размеры таблиц.</summary>
public partial class MonitoringView : UserControl, IRefreshable
{
    private readonly ShellView _shell;
    private readonly DispatcherTimer _timer;

    public MonitoringView(ShellView shell)
    {
        _shell = shell;
        InitializeComponent();

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        _timer.Tick += (_, _) => Refresh();

        Refresh();
    }

    public void Refresh()
    {
        try
        {
            var info = MonitoringRepository.GetServerInfo();
            VersionText.Text = info.VersionShort;
            DatabaseText.Text = $"{info.Database} · {info.SizeText}";
            ConnectionsText.Text = info.ConnectionsText;
            ConnectionsSubText.Text = $"активных: {info.ActiveConnections} · idle: {info.IdleConnections}";
            CacheText.Text = info.CacheHitText;
            CacheSubText.Text = "буферный кэш PostgreSQL";
            UptimeText.Text = info.UptimeText;
            UptimeSubText.Text = $"запущен {info.StartedText}";

            SessionsGrid.ItemsSource = MonitoringRepository.GetSessions();
            TablesGrid.ItemsSource = MonitoringRepository.GetTableStats();

            FooterText.Text =
                $"Транзакций: {info.TransactionsCommitted:N0} подтверждено, "
                + $"{info.TransactionsRolledBack:N0} отменено · взаимоблокировок: {info.Deadlocks} · "
                + $"временных файлов: {info.TempBytesText} · обновлено {DateTime.Now:HH:mm:ss}";
        }
        catch (Exception ex)
        {
            _shell.ShowToast(ExceptionTranslator.Translate(ex), true);
        }
    }

    private void OnRefreshClick(object? sender, RoutedEventArgs e) => Refresh();

    private void OnAutoRefreshClick(object? sender, RoutedEventArgs e)
    {
        if (AutoRefreshCheck.IsChecked == true)
        {
            _timer.Start();
            Refresh();
        }
        else
        {
            _timer.Stop();
        }
    }
}
