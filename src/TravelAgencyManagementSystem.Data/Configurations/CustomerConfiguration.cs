using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TravelAgencyManagementSystem.Domain.Entities;

namespace TravelAgencyManagementSystem.Data.Configurations;

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers");

        builder.HasKey(customer => customer.Id);

        builder.Property(customer => customer.Email)
            .IsRequired()
            .HasMaxLength(256);

        builder.HasIndex(customer => customer.Email)
            .IsUnique();

        builder.Property(customer => customer.PasswordHash)
            .IsRequired();

        builder.Property(customer => customer.FirstName)
            .HasMaxLength(100);

        builder.Property(customer => customer.LastName)
            .HasMaxLength(100);

        builder.Property(customer => customer.MiddleName)
            .HasMaxLength(100);

        builder.Property(customer => customer.Phone)
            .HasMaxLength(30);

        builder.Property(customer => customer.PassportNumber)
            .HasMaxLength(50);
    }
}