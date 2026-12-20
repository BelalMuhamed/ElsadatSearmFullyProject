using Domain.Entities;
using Domain.Entities.Finance;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Configurations;

/// <summary>Customers (contract M5 §1.2).</summary>
public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> b)
    {
        b.ToTable("Customers", table => table.HasCheckConstraint("CK_Customers_Discounts",
            "[FirstDiscount] BETWEEN 0 AND 100 AND [SecondDiscount] BETWEEN 0 AND 100 AND [ThirdDiscount] BETWEEN 0 AND 100"));
        b.Property(c => c.Type).HasConversion<byte>();
        b.Property(c => c.FirstDiscount).HasColumnType("decimal(5,2)");
        b.Property(c => c.SecondDiscount).HasColumnType("decimal(5,2)");
        b.Property(c => c.ThirdDiscount).HasColumnType("decimal(5,2)");
        b.Property(c => c.CreatedBy).HasMaxLength(450);
        b.Property(c => c.UpdatedBy).HasMaxLength(450);

        b.HasOne(c => c.User).WithOne().HasForeignKey<Customer>(c => c.UserId).OnDelete(DeleteBehavior.NoAction);
        b.HasIndex(c => c.UserId).IsUnique();
        b.HasOne<ChartOfAccounts>().WithMany().HasForeignKey(c => c.AccountId).OnDelete(DeleteBehavior.NoAction);
        b.HasIndex(c => c.AccountId).IsUnique();
    }
}

/// <summary>Suppliers (contract M5 §1.3).</summary>
public sealed class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> b)
    {
        b.Property(s => s.Name).IsRequired().HasMaxLength(Supplier.NameMaxLength);
        b.Property(s => s.Phone).IsRequired().HasMaxLength(Supplier.PhoneMaxLength);
        b.Property(s => s.Address).HasMaxLength(Supplier.AddressMaxLength);
        b.Property(s => s.IsActive).HasDefaultValue(true);
        b.Property(s => s.CreatedBy).HasMaxLength(450);
        b.Property(s => s.UpdatedBy).HasMaxLength(450);

        b.HasIndex(s => s.Name);
        b.HasIndex(s => s.Phone).IsUnique();
        b.HasOne(s => s.City).WithMany().HasForeignKey(s => s.CityId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<ChartOfAccounts>().WithMany().HasForeignKey(s => s.AccountId).OnDelete(DeleteBehavior.NoAction);
        b.HasIndex(s => s.AccountId).IsUnique();
    }
}


/// <summary>Plumbers (contract M5 §1.4).</summary>
public sealed class PlumberConfiguration : IEntityTypeConfiguration<Plumber>
{
    public void Configure(EntityTypeBuilder<Plumber> b)
    {
        b.Property(p => p.Name).IsRequired().HasMaxLength(Plumber.NameMaxLength);
        b.Property(p => p.Phone).IsRequired().HasMaxLength(Plumber.PhoneMaxLength);
        b.Property(p => p.Address).HasMaxLength(Plumber.AddressMaxLength);
        b.Property(p => p.Specialty).HasMaxLength(Plumber.SpecialtyMaxLength);
        b.Property(p => p.LicenseNumber).HasMaxLength(Plumber.LicenseNumberMaxLength);
        b.Property(p => p.IsActive).HasDefaultValue(true);
        b.Property(p => p.CreatedBy).HasMaxLength(450);
        b.Property(p => p.UpdatedBy).HasMaxLength(450);

        b.HasIndex(p => p.Name);
        b.HasIndex(p => p.Phone).IsUnique();
        b.HasIndex(p => p.LicenseNumber).IsUnique().HasFilter("[LicenseNumber] IS NOT NULL");
        b.HasIndex(p => p.UserId).IsUnique().HasFilter("[UserId] IS NOT NULL");
        b.HasOne(p => p.City).WithMany().HasForeignKey(p => p.CityId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(p => p.User).WithOne().HasForeignKey<Plumber>(p => p.UserId).OnDelete(DeleteBehavior.NoAction);
    }
}
