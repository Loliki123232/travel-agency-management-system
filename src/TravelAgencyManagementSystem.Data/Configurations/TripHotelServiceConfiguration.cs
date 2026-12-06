
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TravelAgencyManagementSystem.Domain.Entities;

namespace TravelAgencyManagementSystem.Data.Configurations;

public class TripHotelServiceConfiguration
    : IEntityTypeConfiguration<TripHotelService>
{
    public void Configure(EntityTypeBuilder<TripHotelService> builder)
    {
        builder.ToTable("TripHotelServices");

        builder.HasKey(selection => new
        {
            selection.TripId,
            selection.HotelServiceId
        });

        builder.Property(selection => selection.PriceAtBooking)
            .HasPrecision(10, 2);

        builder.HasOne(selection => selection.Trip)
            .WithMany(trip => trip.SelectedServices)
            .HasForeignKey(selection => selection.TripId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(selection => selection.HotelService)
            .WithMany()
            .HasForeignKey(selection => selection.HotelServiceId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
