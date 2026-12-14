using System.Globalization;
using Microsoft.Extensions.Logging;
using System.Net.Mail;
using System.Security.Cryptography;
using TravelAgencyManagementSystem.Contracts.DTOs;
using TravelAgencyManagementSystem.Services.Interfaces;
using TravelAgencyManagementSystem.Services.Interfaces.Repositories;

namespace TravelAgencyManagementSystem.Services.Services;

public sealed class PasswordResetService(IClientRepository clients, IPasswordResetEmail email,
    ILogger<PasswordResetService>? logger = null)
{
    public async Task<OperationResult> RequestAsync(string address, CancellationToken cancellationToken = default)
    {
        if (!email.IsConfigured)
            return new(false, "EMAIL_UNAVAILABLE");
        address = AuthService.NormalizeEmail(address);
        if (!AuthService.IsValidEmail(address))
            return new(false, "INVALID_EMAIL");

        var customer = await clients.GetByEmailAsync(address, cancellationToken);
        var now = DateTime.UtcNow;
        if (customer?.PasswordResetRequestedUtc > now.AddMinutes(-1))
            return new(true, null);

        var code = RandomNumberGenerator.GetInt32(100_000_000).ToString("D8", CultureInfo.InvariantCulture);
        var hash = BCrypt.Net.BCrypt.HashPassword(code);
        if (customer is null ||
            !await clients.TryStartPasswordResetAsync(customer.Id, hash, now, now.AddMinutes(10), cancellationToken))
            return new(true, null);

        try
        {
            await email.SendCodeAsync(customer.Email, code, cancellationToken);
        }
        catch (SmtpException exception)
        {
            logger?.LogWarning("Password recovery SMTP delivery failed: {SmtpStatus}", exception.StatusCode);
        }
        return new(true, null);
    }

    public async Task<OperationResult> ResetAsync(string address, string code, string password, string confirmation,
        CancellationToken cancellationToken = default)
    {
        if (password != confirmation)
            return new(false, "PASSWORD_MISMATCH");
        if (!AuthService.IsValidPassword(password))
            return new(false, "INVALID_PASSWORD");

        address = AuthService.NormalizeEmail(address);
        var customer = await clients.GetByEmailAsync(address, cancellationToken);
        if (customer?.PasswordResetHash is not { } hash ||
            !await clients.TryUsePasswordResetAttemptAsync(customer.Id, hash, DateTime.UtcNow, cancellationToken) ||
            code.Length != 8 || !code.All(char.IsAsciiDigit) || !BCrypt.Net.BCrypt.Verify(code, hash))
            return new(false, "INVALID_RESET_CODE");

        var passwordHash = BCrypt.Net.BCrypt.HashPassword(password);
        var changed = await clients.TryCompletePasswordResetAsync(customer.Id, hash, passwordHash,
            DateTime.UtcNow, cancellationToken);
        return new(changed, changed ? null : "INVALID_RESET_CODE");
    }
}
