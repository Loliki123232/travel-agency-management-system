using TravelAgencyManagementSystem.Contracts.DTOs;

namespace TravelAgencyManagementSystem.Services.Interfaces;

public interface IAuthService
{
    Task<LoginResult> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default);

    Task<OperationResult> ChangePasswordAsync(int clientId, string currentPassword,
        string newPassword, string confirmation, CancellationToken cancellationToken = default);

    Task<RegisterResult> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default);
}