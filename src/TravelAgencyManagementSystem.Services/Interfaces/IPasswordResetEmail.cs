namespace TravelAgencyManagementSystem.Services.Interfaces;

public interface IPasswordResetEmail
{
    bool IsConfigured { get; }
    Task SendCodeAsync(string email, string code, CancellationToken cancellationToken);
}
