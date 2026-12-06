using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TravelAgencyManagementSystem.Domain.Entities;

namespace TravelAgencyManagementSystem.Data.Configurations;

public class PaymentMethodConfiguration : IEntityTypeConfiguration<PaymentMethod>
{
    public void Configure(EntityTypeBuilder<PaymentMethod> builder)
    {
        builder.ToTable("PaymentMethods");

        builder.HasKey(payment => payment.Id);

        builder.Property(payment => payment.CardHolder)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(payment => payment.MaskedCardNumber)
            .IsRequired()
            .HasMaxLength(25);

        builder.Property(payment => payment.ExpiryDate)
            .IsRequired()
            .HasMaxLength(10);

        builder.HasOne<Customer>()
            .WithMany()
            .HasForeignKey(payment => payment.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}