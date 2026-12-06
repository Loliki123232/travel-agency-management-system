
using Microsoft.EntityFrameworkCore;
using TravelAgencyManagementSystem.Domain.Entities;

namespace TravelAgencyManagementSystem.Data.Context;

public class TourDbContext : DbContext
{
    public TourDbContext(DbContextOptions<TourDbContext> options)
        : base(options)
    {
    }

    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();

    public DbSet<Transport> Transports => Set<Transport>();

    public DbSet<Hotel> Hotels => Set<Hotel>();

    public DbSet<HotelService> HotelServices => Set<HotelService>();

    public DbSet<Trip> Trips => Set<Trip>();

    public DbSet<TripHotelService> TripHotelServices =>
        Set<TripHotelService>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(TourDbContext).Assembly);
    }
}
