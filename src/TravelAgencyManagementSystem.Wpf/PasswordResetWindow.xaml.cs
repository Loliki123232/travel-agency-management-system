using System.Windows;
using TravelAgencyManagementSystem.Services.Services;

namespace TravelAgencyManagementSystem.Wpf;

public partial class PasswordResetWindow : Window
{
    private readonly PasswordResetService _service;
    private readonly CancellationTokenSource _lifetime = new();
    private DateTime _nextRequestAllowedUtc;

    public PasswordResetWindow(PasswordResetService service, string email)
    {
        _service = service;
        InitializeComponent();
        EmailInput.Text = email;
        Closed += (_, _) => _lifetime.Cancel();
    }

    private async void RequestCode_OnClick(object sender, RoutedEventArgs e)
    {
        if (DateTime.UtcNow < _nextRequestAllowedUtc)
        {
            StatusMessage.Text = "Повторный запрос доступен через минуту после предыдущего.";
            return;
        }

        RequestCode.IsEnabled = false;
        ResetForm.IsEnabled = false;
        try
        {
            var result = await _service.RequestAsync(EmailInput.Text, _lifetime.Token);
            if (result.Success)
            {
                _nextRequestAllowedUtc = DateTime.UtcNow.AddMinutes(1);
                ResetForm.Visibility = Visibility.Visible;
                EmailInput.IsReadOnly = true;
                CodeInput.Clear();
                CodeInput.Focus();
                StatusMessage.Text = "Если адрес зарегистрирован, письмо с кодом было запрошено. Код действует 10 минут.";
                return;
            }

            StatusMessage.Text = result.ErrorCode == "EMAIL_UNAVAILABLE"
                ? "Отправка почты не настроена. Обратитесь к администратору приложения."
                : "Проверьте адрес электронной почты.";
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { }
        catch (Exception)
        {
            StatusMessage.Text = "Не удалось выполнить запрос. Попробуйте позже.";
        }
        finally
        {
            RequestCode.IsEnabled = true;
            ResetForm.IsEnabled = true;
        }
    }

    private async void Reset_OnClick(object sender, RoutedEventArgs e)
    {
        RequestCode.IsEnabled = false;
        ResetForm.IsEnabled = false;
        try
        {
            var result = await _service.ResetAsync(EmailInput.Text, CodeInput.Text.Trim(),
                NewPassword.Password, Confirmation.Password, _lifetime.Token);
            if (result.Success)
            {
                ResetForm.Visibility = Visibility.Collapsed;
                RequestCode.Visibility = Visibility.Collapsed;
                StatusMessage.Text = "Пароль изменён. Войдите с новым паролем.";
                NewPassword.Clear();
                Confirmation.Clear();
                CodeInput.Clear();
                return;
            }

            StatusMessage.Text = result.ErrorCode switch
            {
                "PASSWORD_MISMATCH" => "Пароли не совпадают.",
                "INVALID_PASSWORD" => "Введите пароль длиной от 8 символов и не более 72 байт.",
                _ => "Код неверный, просрочен или исчерпаны попытки. Можно запросить новый код."
            };
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { }
        catch (Exception)
        {
            StatusMessage.Text = "Не удалось изменить пароль. Попробуйте позже.";
        }
        finally
        {
            RequestCode.IsEnabled = true;
            ResetForm.IsEnabled = true;
        }
    }
}
