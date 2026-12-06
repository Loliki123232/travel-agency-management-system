using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TravelAgencyManagementSystem.Domain.Entities;

namespace TravelAgencyManagementSystem.Data.Configurations;

public class TransportConfiguration : IEntityTypeConfiguration<Transport>
{
    public void Configure(EntityTypeBuilder<Transport> builder)
    {
        builder.ToTable("Transports");

        builder.HasKey(transport => transport.Id);

        builder.Property(transport => transport.Type)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(transport => transport.DepartureCity)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(transport => transport.ArrivalCity)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(transport => transport.PricePerKilometer)
            .HasPrecision(10, 2);
    }
}