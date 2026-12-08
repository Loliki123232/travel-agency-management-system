using Microsoft.EntityFrameworkCore;
using TravelAgencyManagementSystem.Contracts.DTOs;
using TravelAgencyManagementSystem.Data.Context;
using TravelAgencyManagementSystem.Data.Repositories;
using TravelAgencyManagementSystem.Services.Interfaces;
using TravelAgencyManagementSystem.Services.Services;

namespace TravelAgencyManagementSystem.IntegrationTests.Repositories;

public sealed class PasswordRecoveryTests
{
    [Fact]
    public Task PasswordCanBeChangedAndRecoveredWithOneTimeCodes() =>
        PostgresTestDatabase.RunAsync(async connectionString =>
        {
            var options = new DbContextOptionsBuilder<TourDbContext>().UseNpgsql(connectionString).Options;
            await using var db = new TourDbContext(options);
            await db.Database.MigrateAsync();
            var clients = new ClientRepository(db);
            var auth = new AuthService(clients);
            var email = new CaptureEmail();
            var reset = new PasswordResetService(clients, email);
            const string address = "customer@example.test";
            const string firstPassword = "Initial-password-12";
            const string changedPassword = "Changed-password-23";
            const string recoveredPassword = "Recovered-password-34";
            var registration = await auth.RegisterAsync(new RegisterRequest(address, firstPassword));
            Assert.True(registration.Success);
            var clientId = registration.ClientId!.Value;

            Assert.False((await auth.ChangePasswordAsync(clientId, "wrong", changedPassword, changedPassword)).Success);
            Assert.True((await auth.ChangePasswordAsync(clientId, firstPassword, changedPassword, changedPassword)).Success);
            Assert.False((await auth.LoginAsync(new LoginRequest(address, firstPassword))).Success);
            Assert.True((await auth.LoginAsync(new LoginRequest(address, changedPassword))).Success);

            Assert.True((await reset.RequestAsync("absent@example.test")).Success);
            Assert.Empty(email.Codes);
            Assert.True((await reset.RequestAsync(address)).Success);
            Assert.True((await reset.RequestAsync(address)).Success);
            var code = Assert.Single(email.Codes);
            var incorrect = code == "12345678" ? "87654321" : "12345678";
            Assert.False((await reset.ResetAsync(address, incorrect, recoveredPassword, recoveredPassword)).Success);
            Assert.True((await reset.ResetAsync(address, code, recoveredPassword, recoveredPassword)).Success);
            Assert.False((await reset.ResetAsync(address, code, changedPassword, changedPassword)).Success);
            Assert.False((await auth.LoginAsync(new LoginRequest(address, changedPassword))).Success);
            Assert.True((await auth.LoginAsync(new LoginRequest(address, recoveredPassword))).Success);
        });

    private sealed class CaptureEmail : IPasswordResetEmail
    {
        public bool IsConfigured => true;
        public List<string> Codes { get; } = [];

        public Task SendCodeAsync(string email, string code, CancellationToken cancellationToken)
        {
            Codes.Add(code);
            return Task.CompletedTask;
        }
    }
}
