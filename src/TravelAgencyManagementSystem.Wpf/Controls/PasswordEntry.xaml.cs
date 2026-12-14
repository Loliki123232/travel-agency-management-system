using System.Windows;
using System.Windows.Controls;

namespace TravelAgencyManagementSystem.Wpf.Controls;

public partial class PasswordEntry : UserControl
{
    public PasswordEntry()
    {
        InitializeComponent();
        IsVisibleChanged += (_, args) =>
        {
            if (args.NewValue is false)
                HidePassword();
        };
    }

    public string Password => MaskedInput.Password;

    public event RoutedEventHandler? PasswordChanged;

    public bool FocusInput() => MaskedInput.Focus();

    public void Clear()
    {
        HidePassword();
        MaskedInput.Clear();
    }

    private void MaskedInput_OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        PasswordChanged?.Invoke(this, e);
    }

    private void PlainInput_OnTextChanged(object sender, TextChangedEventArgs e)
    {
        if (PlainInput.Visibility == Visibility.Visible)
            MaskedInput.Password = PlainInput.Text;
    }

    private void RevealButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (RevealButton.IsChecked == true)
        {
            PlainInput.Text = MaskedInput.Password;
            MaskedInput.Visibility = Visibility.Collapsed;
            PlainInput.Visibility = Visibility.Visible;
            PlainInput.Focus();
            PlainInput.CaretIndex = PlainInput.Text.Length;
        }
        else
        {
            HidePassword();
            MaskedInput.Focus();
        }
    }

    private void HidePassword()
    {
        PlainInput.Visibility = Visibility.Collapsed;
        MaskedInput.Visibility = Visibility.Visible;
        PlainInput.Clear();
        RevealButton.IsChecked = false;
    }
}
