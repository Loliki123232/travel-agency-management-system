
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using TravelAgencyManagementSystem.Data.Context;
using TravelAgencyManagementSystem.Data.DependencyInjection;
using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Services.Interfaces.Repositories;

namespace TravelAgencyManagementSystem.IntegrationTests.Repositories;

public sealed class ClientRepositoryIntegrationTests
{
    [Fact]
    public async Task AddAsync_ShouldPersistCustomer_AndGetByEmailAsyncShouldReturnIt()
    {
        // Arrange: запускаем отдельную временную PostgreSQL.
        await using var postgres = new PostgreSqlBuilder("postgres:17-bookworm")
            .WithDatabase("TravelAgencyIntegrationTests")
            .WithUsername("integration_user")
            .WithPassword("integration_test_password")
            .Build();

        await postgres.StartAsync();

        // Регистрируем контекст и репозитории тем же способом,
        // которым они регистрируются в WPF-приложении.
        var services = new ServiceCollection();

        services.AddDataServices(postgres.GetConnectionString());

        await using var serviceProvider = services.BuildServiceProvider();
        using var scope = serviceProvider.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<TourDbContext>();

        var clientRepository = scope.ServiceProvider
            .GetRequiredService<IClientRepository>();

        // Создаём таблицы в тестовой базе по существующим миграциям.
        await dbContext.Database.MigrateAsync();

        var customer = new Customer
        {
            Email = "integration-test@example.com",
            PasswordHash = "test-password-hash",
            FirstName = "Иван",
            LastName = "Иванов",
            MiddleName = "Иванович",
            Phone = "+79990000000",
            PassportNumber = "1234567890",
            IsAdmin = false
        };

        // Act: сохраняем клиента через репозиторий.
        await clientRepository.AddAsync(customer);

        // Читаем его обратно из PostgreSQL.
        var savedCustomer = await clientRepository.GetByEmailAsync(
            customer.Email);

        // Assert: проверяем, что данные действительно сохранились.
        Assert.NotNull(savedCustomer);
        Assert.Equal(customer.Id, savedCustomer.Id);
        Assert.Equal(customer.Email, savedCustomer.Email);
        Assert.Equal(customer.FirstName, savedCustomer.FirstName);
        Assert.Equal(customer.LastName, savedCustomer.LastName);
        Assert.False(savedCustomer.IsAdmin);
        // Проверяем, что PostgreSQL запрещает повторный Email.
        var duplicateCustomer = new Customer
        {
            Email = customer.Email,
            PasswordHash = "another-test-password-hash",
            FirstName = "Пётр",
            LastName = "Петров"
        };

        await Assert.ThrowsAsync<DbUpdateException>(
            () => clientRepository.AddAsync(duplicateCustomer));
    }
}
