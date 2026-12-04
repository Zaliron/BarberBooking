using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace BarberBooking.Views.Dialogs;

public partial class ConfirmWindow : Window
{
    public ConfirmWindow(string title, string message, string confirmText)
    {
        InitializeComponent();
        Title = title;
        HeaderText.Text = title;
        MessageText.Text = message;
        ConfirmButton.Content = confirmText;
    }

    public static Task<bool> Ask(Window owner, string title, string message,
        string confirmText = "Подтвердить")
        => new ConfirmWindow(title, message, confirmText).ShowDialog<bool>(owner);

    private void OnConfirmClick(object? sender, RoutedEventArgs e) => Close(true);

    private void OnCancelClick(object? sender, RoutedEventArgs e) => Close(false);
}
