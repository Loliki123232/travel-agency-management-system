using System.Net.Mail;
using System.Text;
using BCrypt.Net;
using TravelAgencyManagementSystem.Contracts.DTOs;
using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Services.Interfaces;
using TravelAgencyManagementSystem.Services.Interfaces.Repositories;

namespace TravelAgencyManagementSystem.Services.Services;

public class AuthService : IAuthService
{
    private const int MinimumPasswordLength = 8;
    private const int MaximumPasswordBytes = 72;

    private readonly IClientRepository _clientRepository;

    public AuthService(IClientRepository clientRepository)
    {
        _clientRepository = clientRepository;
    }

    public async Task<RegisterResult> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        string email = NormalizeEmail(request.Email);

        if (!IsValidEmail(email))
        {
            return new RegisterResult(
                Success: false,
                ClientId: null,
                ErrorCode: "INVALID_EMAIL");
        }

        if (!IsValidPassword(request.Password))
        {
            return new RegisterResult(
                Success: false,
                ClientId: null,
                ErrorCode: "INVALID_PASSWORD");
        }

        Customer? existingCustomer =
            await _clientRepository.GetByEmailAsync(
                email,
                cancellationToken);

        if (existingCustomer is not null)
        {
            return new RegisterResult(
                Success: false,
                ClientId: null,
                ErrorCode: "EMAIL_ALREADY_EXISTS");
        }

        string passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

        var customer = new Customer
        {
            Email = email,
            PasswordHash = passwordHash,
            FirstName = string.Empty,
            LastName = string.Empty,
            MiddleName = string.Empty,
            Phone = string.Empty,
            PassportNumber = string.Empty,
            IsAdmin = false
        };

        await _clientRepository.AddAsync(
            customer,
            cancellationToken);

        return new RegisterResult(
            Success: true,
            ClientId: customer.Id,
            ErrorCode: null);
    }

    public async Task<LoginResult> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        string email = NormalizeEmail(request.Email);

        if (!IsValidEmail(email) ||
            string.IsNullOrEmpty(request.Password))
        {
            return new LoginResult(
                Success: false,
                Client: null,
                ErrorCode: "INVALID_CREDENTIALS");
        }

        Customer? customer =
            await _clientRepository.GetByEmailAsync(
                email,
                cancellationToken);

        if (customer is null ||
            !BCrypt.Net.BCrypt.Verify(request.Password, customer.PasswordHash))
        {
            return new LoginResult(
                Success: false,
                Client: null,
                ErrorCode: "INVALID_CREDENTIALS");
        }

        var clientDto = new ClientDto(
            Id: customer.Id,
            Email: customer.Email,
            FirstName: customer.FirstName,
            LastName: customer.LastName,
            MiddleName: customer.MiddleName,
            Phone: customer.Phone,
            PassportNumber: customer.PassportNumber,
            IsAdmin: customer.IsAdmin);

        return new LoginResult(
            Success: true,
            Client: clientDto,
            ErrorCode: null);
    }

    private static string NormalizeEmail(string? email)
    {
        return email?.Trim().ToLowerInvariant() ?? string.Empty;
    }

    private static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Length > 256)
        {
            return false;
        }

        try
        {
            var mailAddress = new MailAddress(email);

            return string.Equals(
                mailAddress.Address,
                email,
                StringComparison.OrdinalIgnoreCase);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static bool IsValidPassword(string? password)
    {
        if (string.IsNullOrWhiteSpace(password) ||
            password.Length < MinimumPasswordLength)
        {
            return false;
        }

        return Encoding.UTF8.GetByteCount(password) <= MaximumPasswordBytes;
    }
}