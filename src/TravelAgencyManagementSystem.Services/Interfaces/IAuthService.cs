using TravelAgencyManagementSystem.Contracts.DTOs;

namespace TravelAgencyManagementSystem.Services.Interfaces;

public interface IAuthService
{
    Task<LoginResult> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default);

    Task<RegisterResult> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default);
}