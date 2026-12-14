using System.Windows;

namespace TravelAgencyManagementSystem.Wpf;

public partial class TripStatusReasonWindow : Window
{
    private TripStatusReasonWindow(string title, string prompt)
    {
        InitializeComponent();
        Title = title;
        Prompt.Text = prompt;
        ReasonInput.TextChanged += (_, _) => ConfirmButton.IsEnabled = !string.IsNullOrWhiteSpace(ReasonInput.Text);
    }

    internal static string? ReadReason(string title, string prompt)
    {
        var dialog = new TripStatusReasonWindow(title, prompt) { Owner = Application.Current.MainWindow };
        return dialog.ShowDialog() == true ? dialog.ReasonInput.Text.Trim() : null;
    }

    private void Confirm_OnClick(object sender, RoutedEventArgs e) => DialogResult = true;
}
