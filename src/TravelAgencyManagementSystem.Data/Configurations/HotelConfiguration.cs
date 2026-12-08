using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TravelAgencyManagementSystem.Domain.Entities;

namespace TravelAgencyManagementSystem.Data.Configurations;

public class HotelConfiguration : IEntityTypeConfiguration<Hotel>
{
    public void Configure(EntityTypeBuilder<Hotel> builder)
    {
        builder.ToTable("Hotels");

        builder.HasKey(hotel => hotel.Id);

        builder.Property(hotel => hotel.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(hotel => hotel.City).HasMaxLength(100);
        builder.Property(hotel => hotel.Address).HasMaxLength(250);
        builder.Property(hotel => hotel.Description).HasMaxLength(2000);

        builder.Property(hotel => hotel.Category)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(hotel => hotel.BasePricePerNight)
            .HasPrecision(10, 2);

        builder.HasMany(hotel => hotel.Services)
            .WithOne()
            .HasForeignKey(service => service.HotelId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}