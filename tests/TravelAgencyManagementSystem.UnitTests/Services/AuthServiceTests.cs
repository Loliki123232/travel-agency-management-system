
using Moq;
using TravelAgencyManagementSystem.Contracts.DTOs;
using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Services.Interfaces.Repositories;
using TravelAgencyManagementSystem.Services.Services;

namespace TravelAgencyManagementSystem.UnitTests.Services;

public class AuthServiceTests
{
    private readonly Mock<IClientRepository> _clientRepositoryMock;
    private readonly AuthService _authService;

    public AuthServiceTests()
    {
        _clientRepositoryMock = new Mock<IClientRepository>();

        _authService = new AuthService(
            _clientRepositoryMock.Object);
    }

    [Fact]
    public async Task RegisterAsync_ValidRequest_CreatesCustomer()
    {
        // Arrange
        const string email = "user@example.com";
        const string password = "SecurePassword123";

        _clientRepositoryMock
            .Setup(repository => repository.GetByEmailAsync(
                email,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Customer?)null);

        _clientRepositoryMock
            .Setup(repository => repository.AddAsync(
                It.IsAny<Customer>(),
                It.IsAny<CancellationToken>()))
            .Callback<Customer, CancellationToken>(
                (customer, _) => customer.Id = 42)
            .Returns(Task.CompletedTask);

        var request = new RegisterRequest(email, password);

        // Act
        RegisterResult result =
            await _authService.RegisterAsync(request);

        // Assert
        Assert.True(result.Success);
        Assert.Equal(42, result.ClientId);
        Assert.Null(result.ErrorCode);

        _clientRepositoryMock.Verify(
            repository => repository.AddAsync(
                It.Is<Customer>(customer =>
                    customer.Email == email &&
                    customer.PasswordHash != password &&
                    BCrypt.Net.BCrypt.Verify(
                        password,
                        customer.PasswordHash) &&
                    !customer.IsAdmin),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_ExistingEmail_ReturnsError()
    {
        // Arrange
        const string email = "user@example.com";

        var existingCustomer = new Customer
        {
            Id = 10,
            Email = email
        };

        _clientRepositoryMock
            .Setup(repository => repository.GetByEmailAsync(
                email,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingCustomer);

        // Act
        RegisterResult result =
            await _authService.RegisterAsync(
                new RegisterRequest(email, "SecurePassword123"));

        // Assert
        Assert.False(result.Success);
        Assert.Null(result.ClientId);
        Assert.Equal("EMAIL_ALREADY_EXISTS", result.ErrorCode);

        _clientRepositoryMock.Verify(
            repository => repository.AddAsync(
                It.IsAny<Customer>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RegisterAsync_InvalidEmail_ReturnsError()
    {
        // Arrange
        var request = new RegisterRequest(
            "invalid-email",
            "SecurePassword123");

        // Act
        RegisterResult result =
            await _authService.RegisterAsync(request);

        // Assert
        Assert.False(result.Success);
        Assert.Null(result.ClientId);
        Assert.Equal("INVALID_EMAIL", result.ErrorCode);
    }

    [Fact]
    public async Task RegisterAsync_ShortPassword_ReturnsError()
    {
        // Arrange
        var request = new RegisterRequest(
            "user@example.com",
            "123");

        // Act
        RegisterResult result =
            await _authService.RegisterAsync(request);

        // Assert
        Assert.False(result.Success);
        Assert.Null(result.ClientId);
        Assert.Equal("INVALID_PASSWORD", result.ErrorCode);
    }

    [Fact]
    public async Task LoginAsync_ValidCredentials_ReturnsClient()
    {
        // Arrange
        const string email = "user@example.com";
        const string password = "SecurePassword123";

        var customer = new Customer
        {
            Id = 42,
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            FirstName = "Ivan",
            LastName = "Ivanov",
            MiddleName = "Ivanovich",
            Phone = "+123456789",
            IsAdmin = false
        };

        _clientRepositoryMock
            .Setup(repository => repository.GetByEmailAsync(
                email,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(customer);

        // Act
        LoginResult result =
            await _authService.LoginAsync(
                new LoginRequest(email, password));

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Client);
        Assert.Equal(customer.Id, result.Client.Id);
        Assert.Equal(customer.Email, result.Client.Email);
        Assert.Equal(customer.FirstName, result.Client.FirstName);
        Assert.Equal(customer.LastName, result.Client.LastName);
        Assert.Equal(customer.IsAdmin, result.Client.IsAdmin);
        Assert.Null(result.ErrorCode);
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_ReturnsInvalidCredentials()
    {
        // Arrange
        const string email = "user@example.com";

        var customer = new Customer
        {
            Id = 42,
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(
                "CorrectPassword123")
        };

        _clientRepositoryMock
            .Setup(repository => repository.GetByEmailAsync(
                email,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(customer);

        // Act
        LoginResult result =
            await _authService.LoginAsync(
                new LoginRequest(email, "WrongPassword123"));

        // Assert
        Assert.False(result.Success);
        Assert.Null(result.Client);
        Assert.Equal("INVALID_CREDENTIALS", result.ErrorCode);
    }

    [Fact]
    public async Task LoginAsync_UnknownEmail_ReturnsInvalidCredentials()
    {
        // Arrange
        const string email = "unknown@example.com";

        _clientRepositoryMock
            .Setup(repository => repository.GetByEmailAsync(
                email,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Customer?)null);

        // Act
        LoginResult result =
            await _authService.LoginAsync(
                new LoginRequest(email, "SecurePassword123"));

        // Assert
        Assert.False(result.Success);
        Assert.Null(result.Client);
        Assert.Equal("INVALID_CREDENTIALS", result.ErrorCode);
    }
}
