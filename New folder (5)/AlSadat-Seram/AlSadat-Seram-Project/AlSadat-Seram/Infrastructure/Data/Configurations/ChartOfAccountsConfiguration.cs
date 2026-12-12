using Domain.Common;
using Domain.Entities;
using Domain.Entities.Finance;
using Domain.Entities.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Configurations
{
    /// <summary>The chart of accounts (contract M3 §1.2).</summary>
    public sealed class ChartOfAccountsConfiguration : IEntityTypeConfiguration<ChartOfAccounts>
    {
        public void Configure(EntityTypeBuilder<ChartOfAccounts> b)
        {
            b.ToTable("Accounts");
            b.HasKey(x => x.Id);

            b.Property(x => x.AccountCode).IsRequired().HasMaxLength(ChartOfAccounts.CodeMaxLength);
            b.Property(x => x.CodeSortKey).IsRequired().HasMaxLength(ChartOfAccounts.SortKeyMaxLength).IsUnicode(false);
            b.Property(x => x.NameAr).IsRequired().HasMaxLength(ILocalizedName.MaxLength);
            b.Property(x => x.NameEn).HasMaxLength(ILocalizedName.MaxLength);
            b.Property(x => x.Kind).HasConversion<byte>().HasDefaultValue(Domain.Enums.AccountKind.Normal);
            b.Property(x => x.IsSystemAccount).HasDefaultValue(false);
            b.Property(x => x.SystemCode).HasConversion<int?>();
            b.Property(x => x.CreatedBy).HasMaxLength(450);
            b.Property(x => x.UpdatedBy).HasMaxLength(450);

            b.HasIndex(x => x.AccountCode).IsUnique();
            b.HasIndex(x => x.CodeSortKey).IsUnique();
            b.HasIndex(x => x.SystemCode).IsUnique().HasFilter("[SystemCode] IS NOT NULL");
            b.HasIndex(x => x.ParentAccountId);
            b.HasIndex(x => x.UserId);

            b.HasOne<ChartOfAccounts>().WithMany().HasForeignKey(x => x.ParentAccountId).OnDelete(DeleteBehavior.NoAction);
        }
    }

    /// <summary>Each party points at its own account (contract M3 §1.2): one account per party.</summary>
    internal static class PartyAccountLinks
    {
        /// <summary>The FKs from customers, suppliers and reps to <c>Accounts</c>.</summary>
        public static void Configure(ModelBuilder builder)
        {
            builder.Entity<Distributor_Merchant_Agent>(customer =>
            {
                customer.HasOne<ChartOfAccounts>().WithMany().HasForeignKey(c => c.AccountId).OnDelete(DeleteBehavior.NoAction);
                customer.HasIndex(c => c.AccountId).IsUnique().HasFilter("[AccountId] IS NOT NULL");
            });
            builder.Entity<Supplier>(supplier =>
            {
                supplier.HasOne<ChartOfAccounts>().WithMany().HasForeignKey(s => s.AccountId).OnDelete(DeleteBehavior.NoAction);
                supplier.HasIndex(s => s.AccountId).IsUnique().HasFilter("[AccountId] IS NOT NULL");
            });
            builder.Entity<Representatives>(rep =>
            {
                rep.HasOne<ChartOfAccounts>().WithMany().HasForeignKey(r => r.CustodyAccountId).OnDelete(DeleteBehavior.NoAction);
                rep.HasIndex(r => r.CustodyAccountId).IsUnique().HasFilter("[CustodyAccountId] IS NOT NULL");
            });
        }
    }
}
