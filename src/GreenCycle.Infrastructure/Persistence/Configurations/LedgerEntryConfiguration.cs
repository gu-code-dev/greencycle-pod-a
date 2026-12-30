using GreenCycle.Domain.Entities;
using GreenCycle.Domain.Ledger;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GreenCycle.Infrastructure.Persistence.Configurations;

public sealed class LedgerEntryConfiguration : IEntityTypeConfiguration<LedgerEntry>
{
    public void Configure(EntityTypeBuilder<LedgerEntry> b)
    {
        b.ToTable("LedgerEntries", t =>
        {
            t.HasCheckConstraint("CK_LedgerEntries_SignedPoints_NonZero", "[SignedPoints] <> 0");
        });

        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.HouseholdId).IsRequired();
        b.Property(x => x.Type).HasConversion<string>().HasMaxLength(32).IsRequired();
        b.Property(x => x.SignedPoints).IsRequired();
        b.Property(x => x.Reason).HasMaxLength(256).IsRequired();
        b.Property(x => x.CreatedAtUtc).IsRequired();

        b.HasOne<Household>()
            .WithMany()
            .HasForeignKey(x => x.HouseholdId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => new { x.HouseholdId, x.CreatedAtUtc })
            .IncludeProperties(x => x.SignedPoints);
    }
}