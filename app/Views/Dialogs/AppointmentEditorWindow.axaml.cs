using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using BarberBooking.Data;
using BarberBooking.Infrastructure;
using BarberBooking.Models;
using BarberBooking.Services;

namespace BarberBooking.Views.Dialogs;

public partial class AppointmentEditorWindow : Window
{
    private readonly UserAccount _actor;
    private readonly long? _appointmentId;
    private readonly List<UserAccount> _clients = new();
    private readonly List<Barber> _barbers = new();
    private readonly List<Service> _services = new();
    private List<DateTime> _slots = new();
    private Appointment? _appointment;
    private bool _loading = true;

    public AppointmentEditorWindow(UserAccount actor, long? appointmentId)
    {
        _actor = actor;
        _appointmentId = appointmentId;
        InitializeComponent();

        LoadCatalogs();

        if (appointmentId.HasValue)
        {
            _appointment = AppointmentRepository.GetById(appointmentId.Value)
                ?? throw new ValidationException("Запись не найдена.");
            HeaderText.Text = $"Запись №{_appointment.Id}";
            SubtitleText.Text = $"{_appointment.ClientName} · создана {_appointment.CreatedAt.ToLocalTime():dd.MM.yyyy HH:mm}";
            SaveButton.Content = "Сохранить изменения";
        }

        ConfigureForRole();
        PopulateFields();
        _loading = false;
        RecalculateSlots();
    }

    private void LoadCatalogs()
    {
        _clients.AddRange(UserRepository.GetClients());
        _barbers.AddRange(BarberRepository.GetActive());
        _services.AddRange(ServiceRepository.GetActive());

        if (_appointment is not null)
        {
            if (_barbers.All(b => b.Id != _appointment.BarberId))
            {
                var barber = BarberRepository.GetById(_appointment.BarberId);
                if (barber is not null) _barbers.Add(barber);
            }
            if (_services.All(s => s.Id != _appointment.ServiceId))
            {
                var service = ServiceRepository.GetById(_appointment.ServiceId);
                if (service is not null) _services.Add(service);
            }
        }

        _barbers.Sort((a, b) => string.Compare(a.FullName, b.FullName, StringComparison.CurrentCulture));
        _services.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCulture));
    }

    private void ConfigureForRole()
    {
        ClientPanel.IsVisible = false;

        if (_actor.IsStaff)
        {
            ClientPanel.IsVisible = true;
            ClientBox.ItemsSource = _clients;
        }

        BarberBox.ItemsSource = _barbers;
        ServiceBox.ItemsSource = _services;

        if (_actor.IsStaff)
        {
            if (_appointment is null)
            {
                // При создании доступны только начальные статусы
                StatusBox.ItemsSource = new List<string>
                {
                    AppointmentStatus.Pending,
                    AppointmentStatus.Confirmed
                };
                StatusBox.SelectedIndex = 0;
            }
            else
            {
                StatusBox.ItemsSource = BookingRules.AllowedStatuses(_appointment.Status, _actor).ToList();
                StatusBox.SelectedItem = _appointment.Status;
            }
        }
        else
        {
            StatusPanel.IsVisible = false;
        }
    }

    private void PopulateFields()
    {
        if (_appointment is null)
        {
            if (_actor.IsStaff)
                ClientBox.SelectedIndex = _clients.Count > 0 ? 0 : -1;
            BarberBox.SelectedIndex = _barbers.Count > 0 ? 0 : -1;
            ServiceBox.SelectedIndex = _services.Count > 0 ? 0 : -1;
            DateBox.SelectedDate = DateTimeOffset.Now.Date.AddDays(1);
        }
        else
        {
            if (_actor.IsStaff)
            {
                var index = _clients.FindIndex(c => c.Id == _appointment.ClientId);
                ClientBox.SelectedIndex = index >= 0 ? index : -1;
            }

            var barberIndex = _barbers.FindIndex(b => b.Id == _appointment.BarberId);
            BarberBox.SelectedIndex = barberIndex >= 0 ? barberIndex : -1;

            var serviceIndex = _services.FindIndex(s => s.Id == _appointment.ServiceId);
            ServiceBox.SelectedIndex = serviceIndex >= 0 ? serviceIndex : -1;

            DateBox.SelectedDate = new DateTimeOffset(_appointment.StartsAt.Date);
            CommentBox.Text = _appointment.Comment;
        }

        DateBox.PropertyChanged += (_, args) =>
        {
            if (args.Property == DatePicker.SelectedDateProperty && !_loading)
                RecalculateSlots();
        };
    }

    private Barber? SelectedBarber()
        => BarberBox.SelectedItem as Barber;

    private Service? SelectedService()
        => ServiceBox.SelectedItem as Service;

    private void OnBarberChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (!_loading) RecalculateSlots();
    }

    private void OnServiceChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (!_loading)
        {
            UpdateServiceInfo();
            RecalculateSlots();
        }
    }

    private void UpdateServiceInfo()
    {
        var service = SelectedService();
        ServiceInfoText.Text = service is null
            ? string.Empty
            : $"Стоимость: {service.PriceText} · длительность: {service.DurationText}";
    }

    private void RecalculateSlots()
    {
        UpdateServiceInfo();

        var barber = SelectedBarber();
        var service = SelectedService();
        var date = DateBox.SelectedDate?.Date ?? DateTime.Today.AddDays(1);

        if (barber is null || service is null)
        {
            TimeBox.ItemsSource = Array.Empty<string>();
            SlotsHint.IsVisible = true;
            return;
        }

        try
        {
            _slots = AppointmentRepository.GetFreeSlots(barber.Id, date, service.DurationMinutes,
                _appointment?.Id ?? 0);

            if (_appointment is not null && _appointment.StartsAt.Date == date.Date &&
                _slots.All(s => s != _appointment.StartsAt))
            {
                _slots.Add(_appointment.StartsAt);
            }

            _slots = _slots.OrderBy(s => s).ToList();

            TimeBox.ItemsSource = _slots.Select(s => s.ToString("HH:mm")).ToList();
            SlotsHint.IsVisible = _slots.Count == 0;

            var desired = _appointment is not null && _appointment.StartsAt.Date == date.Date
                ? _appointment.StartsAt
                : _slots.FirstOrDefault();

            var index = _slots.FindIndex(s => s == desired);
            TimeBox.SelectedIndex = index >= 0 ? index : (_slots.Count > 0 ? 0 : -1);
        }
        catch (Exception ex)
        {
            ShowError(ExceptionTranslator.Translate(ex));
        }
    }

    private void OnSaveClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var client = _actor.IsClient ? _actor : ClientBox.SelectedItem as UserAccount;
            if (client is null)
                throw new ValidationException("Выберите клиента.");

            var barber = SelectedBarber() ?? throw new ValidationException("Выберите барбера.");
            var service = SelectedService() ?? throw new ValidationException("Выберите услугу.");

            var date = DateBox.SelectedDate?.Date
                ?? throw new ValidationException("Выберите дату записи.");

            if (TimeBox.SelectedIndex < 0 || TimeBox.SelectedIndex >= _slots.Count)
                throw new ValidationException("Выберите свободное время.");

            var startsAt = DateTime.SpecifyKind(date.Date + _slots[TimeBox.SelectedIndex].TimeOfDay,
                DateTimeKind.Unspecified);

            var status = _actor.IsStaff && StatusBox.SelectedItem is string selectedStatus
                ? selectedStatus
                : _appointment?.Status ?? AppointmentStatus.Pending;

            if (_appointmentId is null)
            {
                AppointmentRepository.Create(_actor, client.Id, barber.Id, service.Id, startsAt, status,
                    CommentBox.Text);
            }
            else
            {
                AppointmentRepository.Update(_actor, _appointmentId.Value, client.Id, barber.Id,
                    service.Id, startsAt, status, CommentBox.Text);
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
