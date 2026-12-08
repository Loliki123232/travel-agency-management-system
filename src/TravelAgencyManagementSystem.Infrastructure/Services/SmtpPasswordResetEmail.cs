using System.Net;
using System.Net.Mail;
using TravelAgencyManagementSystem.Services.Interfaces;

namespace TravelAgencyManagementSystem.Infrastructure.Services;

public sealed class SmtpPasswordResetEmail : IPasswordResetEmail
{
    private readonly string? _host = Environment.GetEnvironmentVariable("TRAVEL_SMTP_HOST");
    private readonly string? _username = Environment.GetEnvironmentVariable("TRAVEL_SMTP_USERNAME");
    private readonly string? _password = Environment.GetEnvironmentVariable("TRAVEL_SMTP_PASSWORD");
    private readonly string? _from = Environment.GetEnvironmentVariable("TRAVEL_SMTP_FROM");
    private readonly int _port = int.TryParse(Environment.GetEnvironmentVariable("TRAVEL_SMTP_PORT"), out var port)
        ? port : 587;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_host) && _port is > 0 and <= 65535 &&
        MailAddress.TryCreate(_from, out _) &&
        string.IsNullOrEmpty(_username) == string.IsNullOrEmpty(_password);

    public async Task SendCodeAsync(string email, string code, CancellationToken cancellationToken)
    {
        using var client = new SmtpClient(_host!, _port) { EnableSsl = true };
        if (!string.IsNullOrEmpty(_username))
            client.Credentials = new NetworkCredential(_username, _password);

        using var message = new MailMessage(_from!, email, "Восстановление пароля",
            $"Код для смены пароля: {code}. Он действует 10 минут. Если вы не запрашивали код, проигнорируйте письмо.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        try
        {
            await client.SendMailAsync(message, timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new SmtpException("SMTP delivery timed out.");
        }
    }
}
