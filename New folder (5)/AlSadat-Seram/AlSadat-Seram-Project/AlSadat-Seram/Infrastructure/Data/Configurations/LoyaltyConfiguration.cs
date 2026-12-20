using Domain.Entities.Loyalty;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Configurations;

/// <summary>Points wallets (contract M5 §1.6): one per customer, one per plumber.</summary>
public sealed class LoyaltyWalletConfiguration : IEntityTypeConfiguration<LoyaltyWallet>
{
    public void Configure(EntityTypeBuilder<LoyaltyWallet> b)
    {
        b.ToTable("LoyaltyWallets", table =>
        {
            table.HasCheckConstraint("CK_LoyaltyWallets_OneOwner",
                "([CustomerId] IS NOT NULL AND [PlumberId] IS NULL) OR ([CustomerId] IS NULL AND [PlumberId] IS NOT NULL)");
            table.HasCheckConstraint("CK_LoyaltyWallets_Points", "[Points] >= 0");
        });
        b.Property(w => w.Points).HasDefaultValue(0);
        b.HasOne(w => w.Customer).WithOne(c => c.Wallet).HasForeignKey<LoyaltyWallet>(w => w.CustomerId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(w => w.Plumber).WithOne(p => p.Wallet).HasForeignKey<LoyaltyWallet>(w => w.PlumberId).OnDelete(DeleteBehavior.NoAction);
        b.HasIndex(w => w.CustomerId).IsUnique().HasFilter("[CustomerId] IS NOT NULL");
        b.HasIndex(w => w.PlumberId).IsUnique().HasFilter("[PlumberId] IS NOT NULL");
    }
}

/// <summary>The points ledger (contract M5 §1.6).</summary>
public sealed class LoyaltyLedgerEntryConfiguration : IEntityTypeConfiguration<LoyaltyLedgerEntry>
{
    public void Configure(EntityTypeBuilder<LoyaltyLedgerEntry> b)
    {
        b.ToTable("LoyaltyLedgerEntries", table =>
            table.HasCheckConstraint("CK_LoyaltyLedgerEntries_Points", "[Points] <> 0"));
        b.Property(e => e.SourceNumber).HasMaxLength(LoyaltyLedgerEntry.SourceNumberMaxLength).IsRequired();
        b.Property(e => e.Note).HasMaxLength(LoyaltyLedgerEntry.NoteMaxLength);
        b.Property(e => e.CreatedByUserId).HasMaxLength(450);
        b.Property(e => e.CreatedByName).HasMaxLength(LoyaltyLedgerEntry.CreatedByNameMaxLength);
        b.HasOne(e => e.Wallet).WithMany().HasForeignKey(e => e.WalletId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(e => e.CounterpartWallet).WithMany().HasForeignKey(e => e.CounterpartWalletId).OnDelete(DeleteBehavior.NoAction);
        // A wallet's history is read by settling time; a document finds its points by source.
        b.HasIndex(e => new { e.WalletId, e.Status, e.SettledAt, e.Id });
        b.HasIndex(e => new { e.SourceType, e.SourceId });
    }
}
