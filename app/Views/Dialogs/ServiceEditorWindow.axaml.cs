using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using BarberBooking.Data;
using BarberBooking.Infrastructure;
using BarberBooking.Models;

namespace BarberBooking.Views.Dialogs;

public partial class ServiceEditorWindow : Window
{
    private readonly UserAccount _actor;
    private readonly long? _serviceId;

    public ServiceEditorWindow(UserAccount actor, long? serviceId)
    {
        _actor = actor;
        _serviceId = serviceId;
        InitializeComponent();

        if (serviceId is null) return;

        var service = ServiceRepository.GetById(serviceId.Value)
            ?? throw new ValidationException("Услуга не найдена.");

        HeaderText.Text = "Данные услуги";
        SaveButton.Content = "Сохранить изменения";
        NameBox.Text = service.Name;
        DescriptionBox.Text = service.Description;
        PriceBox.Text = service.Price.ToString("0.##");
        DurationBox.Text = service.DurationMinutes.ToString();
        ActiveCheck.IsChecked = service.IsActive;
    }

    private void OnSaveClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var price = Validator.Price(PriceBox.Text);
            var duration = Validator.Duration(DurationBox.Text);

            if (_serviceId is null)
            {
                ServiceRepository.Create(_actor, NameBox.Text ?? string.Empty, DescriptionBox.Text,
                    price, duration);
            }
            else
            {
                ServiceRepository.Update(_actor, _serviceId.Value, NameBox.Text ?? string.Empty,
                    DescriptionBox.Text, price, duration, ActiveCheck.IsChecked == true);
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
