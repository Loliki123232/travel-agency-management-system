using System.Windows;
using TravelAgencyManagementSystem.Wpf.ViewModels;

namespace TravelAgencyManagementSystem.Wpf;

public partial class ChangePasswordWindow : Window
{
    private readonly MainViewModel _viewModel;

    public ChangePasswordWindow(MainViewModel viewModel)
    {
        _viewModel = viewModel;
        InitializeComponent();
    }

    private void CurrentPassword_OnLoaded(object sender, RoutedEventArgs e) => CurrentPassword.FocusInput();

    private async void Save_OnClick(object sender, RoutedEventArgs e)
    {
        SaveButton.IsEnabled = false;
        try
        {
            var result = await _viewModel.ChangePasswordAsync(
                CurrentPassword.Password, NewPassword.Password, Confirmation.Password);
            if (!IsLoaded)
                return;
            if (result.Success)
            {
                DialogResult = true;
                return;
            }

            ErrorMessage.Text = result.ErrorCode switch
            {
                "PASSWORD_MISMATCH" => "Пароли не совпадают.",
                "INVALID_PASSWORD" => "Введите пароль длиной от 8 символов и не более 72 байт.",
                "INVALID_CREDENTIALS" => "Текущий пароль введён неверно.",
                "PASSWORD_CHANGED_CONCURRENTLY" => "Пароль уже изменился. Введите актуальный пароль.",
                _ => "Не удалось изменить пароль."
            };
        }
        finally
        {
            SaveButton.IsEnabled = true;
        }
    }
}
