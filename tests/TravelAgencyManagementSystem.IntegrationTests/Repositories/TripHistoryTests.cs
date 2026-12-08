using Microsoft.EntityFrameworkCore;
using TravelAgencyManagementSystem.Data.Context;
using TravelAgencyManagementSystem.Data.Repositories;
using TravelAgencyManagementSystem.Domain.Entities;
using TravelAgencyManagementSystem.Domain.Enums;

namespace TravelAgencyManagementSystem.IntegrationTests.Repositories;

public sealed class TripHistoryTests
{
    [Theory]
    [InlineData(TripStatus.Draft, TripStatus.Rejected, "Нет мест")]
    [InlineData(TripStatus.Confirmed, TripStatus.PaymentPending, "Клиент отправил оплату")]
    [InlineData(TripStatus.PaymentPending, TripStatus.Paid, "Администратор подтвердил оплату")]
    [InlineData(TripStatus.Paid, TripStatus.Confirmed, "Отмена отметки об оплате администратором.")]
    public Task TransitionPersistsOnceAndIsVisibleToBothReaders(TripStatus before, TripStatus after, string reason) =>
        PostgresTestDatabase.RunAsync(async connectionString =>
        {
            var options = new DbContextOptionsBuilder<TourDbContext>().UseNpgsql(connectionString).Options;
            await using var writer = new TourDbContext(options);
            await writer.Database.MigrateAsync();
            var customer = new Customer { Email = "client@example.test", PasswordHash = "test" };
            var actor = new Customer { Email = "admin@example.test", PasswordHash = "test", IsAdmin = true };
            writer.AddRange(customer, actor);
            await writer.SaveChangesAsync();
            var trip = new Trip
            {
                Id = Guid.NewGuid(), CustomerId = customer.Id, Hotel = new Hotel { Name = "Test" },
                Transport = new Transport { DepartureDate = DateTime.UtcNow, ArrivalDate = DateTime.UtcNow.AddHours(2) },
                DepartureDate = DateTime.UtcNow, Status = before
            };
            var repository = new TripRepository(writer);
            await repository.AddAsync(trip);
            Assert.True(await repository.TryChangeStatusAsync(trip.Id, before, after, actor.Id, reason));
            Assert.False(await repository.TryChangeStatusAsync(trip.Id, before, after, actor.Id, reason));

            await using var reader = new TourDbContext(options);
            var reads = new TripRepository(reader);
            var personal = Assert.Single(await reads.GetByCustomerIdAsync(customer.Id));
            var administrative = Assert.Single(await reads.GetAllAsync());
            foreach (var saved in new[] { personal, administrative })
            {
                Assert.Equal(after, saved.Status);
                var change = Assert.Single(saved.History);
                Assert.Equal(actor.Id, change.ActorId);
                Assert.Equal(reason, change.Reason);
                Assert.Equal(before, change.PreviousStatus);
                Assert.Equal(saved.Status, change.Status);
            }
        });
}
