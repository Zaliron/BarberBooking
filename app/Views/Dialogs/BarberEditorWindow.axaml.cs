using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using BarberBooking.Data;
using BarberBooking.Infrastructure;
using BarberBooking.Models;

namespace BarberBooking.Views.Dialogs;

public partial class BarberEditorWindow : Window
{
    private readonly UserAccount _actor;
    private readonly long? _barberId;

    public BarberEditorWindow(UserAccount actor, long? barberId)
    {
        _actor = actor;
        _barberId = barberId;
        InitializeComponent();

        if (barberId is null) return;

        var barber = BarberRepository.GetById(barberId.Value)
            ?? throw new ValidationException("Барбер не найден.");

        HeaderText.Text = "Данные барбера";
        SaveButton.Content = "Сохранить изменения";
        FullNameBox.Text = barber.FullName;
        PhoneBox.Text = barber.Phone;
        SpecializationBox.Text = barber.Specialization;
        ExperienceBox.Text = barber.ExperienceYears.ToString();
        ActiveCheck.IsChecked = barber.IsActive;
    }

    private void OnSaveClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var experience = Validator.Experience(ExperienceBox.Text);

            if (_barberId is null)
            {
                BarberRepository.Create(_actor, FullNameBox.Text ?? string.Empty, PhoneBox.Text,
                    SpecializationBox.Text, experience);
            }
            else
            {
                BarberRepository.Update(_actor, _barberId.Value, FullNameBox.Text ?? string.Empty,
                    PhoneBox.Text, SpecializationBox.Text, experience, ActiveCheck.IsChecked == true);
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
