
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TravelAgencyManagementSystem.Domain.Entities;

namespace TravelAgencyManagementSystem.Data.Configurations;

public class TripConfiguration : IEntityTypeConfiguration<Trip>
{
    public void Configure(EntityTypeBuilder<Trip> builder)
    {
        builder.ToTable("Trips");

        builder.HasKey(trip => trip.Id);

        builder.Property(trip => trip.TransportType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(trip => trip.FromCity)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(trip => trip.ToCity)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(trip => trip.TransportPrice)
            .HasPrecision(10, 2);

        builder.Property(trip => trip.HotelPrice)
            .HasPrecision(10, 2);

        builder.Property(trip => trip.TotalPrice)
            .HasPrecision(10, 2);

        builder.Property(trip => trip.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.HasOne<Customer>()
            .WithMany()
            .HasForeignKey(trip => trip.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(trip => trip.Hotel)
            .WithMany()
            .HasForeignKey(trip => trip.HotelId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(trip => trip.Transport)
            .WithMany()
            .HasForeignKey(trip => trip.TransportId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
