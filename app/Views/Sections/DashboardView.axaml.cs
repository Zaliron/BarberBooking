using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using BarberBooking.Data;
using BarberBooking.Infrastructure;
using BarberBooking.Models;
using BarberBooking.Views;

namespace BarberBooking.Views.Sections;

public partial class DashboardView : UserControl, IRefreshable
{
    private readonly ShellView _shell;

    public DashboardView(ShellView shell)
    {
        _shell = shell;
        InitializeComponent();
        ConfigureForRole();
        Refresh();
    }

    private void ConfigureForRole()
    {
        if (_shell.CurrentUser.IsClient)
        {
            Label1.Text = "ЗАПИСЕЙ СЕГОДНЯ";
            Label2.Text = "ПОТРАЧЕНО ВСЕГО";
            Label3.Text = "ПРЕДСТОИТ";
            Label4.Text = "ВИЗИТОВ ЗАВЕРШЕНО";
        }
        else
        {
            Label1.Text = "ЗАПИСИ СЕГОДНЯ";
            Label2.Text = "ВЫРУЧКА СЕГОДНЯ";
            Label3.Text = "ОЖИДАЮТ ПОДТВЕРЖДЕНИЯ";
            Label4.Text = "КЛИЕНТОВ В БАЗЕ";
        }
    }

    public void Refresh()
    {
        try
        {
            var stats = StatsRepository.Get(_shell.CurrentUser);
            var upcoming = AppointmentRepository.Upcoming(_shell.CurrentUser, 10);
            UpcomingGrid.ItemsSource = upcoming;

            if (_shell.CurrentUser.IsClient)
            {
                Value1.Text = stats.TodayTotal.ToString();
                Hint1.Text = stats.TodayConfirmed > 0 ? $"подтверждено: {stats.TodayConfirmed}" : "на сегодня";

                Value2.Text = stats.MySpent.ToString("N0") + " ₽";
                Hint2.Text = $"завершено визитов: {stats.MyCompleted}";

                Value3.Text = stats.Upcoming.ToString();
                Hint3.Text = "записей впереди";

                Value4.Text = stats.MyCompleted.ToString();
                Hint4.Text = "всего визитов";

                SummaryText.Text =
                    $"Ближайшая запись: {(upcoming.Count > 0 ? upcoming[0].StartsText + " · " + upcoming[0].BarberName : "нет")}\n" +
                    $"Потрачено за всё время: {stats.MySpent:N0} ₽\n" +
                    $"Записей впереди: {stats.Upcoming}";
            }
            else
            {
                Value1.Text = stats.TodayTotal.ToString();
                Hint1.Text = $"выполнено: {stats.TodayDone} · подтверждено: {stats.TodayConfirmed}";

                Value2.Text = stats.TodayRevenue.ToString("N0") + " ₽";
                Hint2.Text = $"за неделю: {stats.WeekRevenue:N0} ₽";

                Value3.Text = stats.Pending.ToString();
                Hint3.Text = "ожидают решения менеджера";

                Value4.Text = stats.ClientsTotal.ToString();
                Hint4.Text = $"барберов: {stats.BarbersActive} · услуг: {stats.ServicesActive}";

                SummaryText.Text =
                    $"Выручка за неделю: {stats.WeekRevenue:N0} ₽\n" +
                    $"Выручка за месяц: {stats.MonthRevenue:N0} ₽\n" +
                    $"Записей впереди: {stats.Upcoming}\n" +
                    $"Активных услуг: {stats.ServicesActive}";
            }
        }
        catch (Exception ex)
        {
            _shell.ShowToast(ExceptionTranslator.Translate(ex), true);
        }
    }

    private void OnAllAppointmentsClick(object? sender, RoutedEventArgs e)
        => _shell.Navigate("appointments");

    private void OnNewAppointmentClick(object? sender, RoutedEventArgs e)
        => _shell.OpenNewAppointment();

    private void OnRefreshClick(object? sender, RoutedEventArgs e) => Refresh();
}
