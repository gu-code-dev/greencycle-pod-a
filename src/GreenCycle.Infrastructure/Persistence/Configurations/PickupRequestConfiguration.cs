using GreenCycle.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GreenCycle.Infrastructure.Persistence.Configurations;

public sealed class PickupRequestConfiguration : IEntityTypeConfiguration<PickupRequest>
{
    public void Configure(EntityTypeBuilder<PickupRequest> b)
    {
        b.ToTable("PickupRequests");
        b.HasKey(x => x.Id);
        b.Ignore(x => x.DomainEvents);

        b.Property(x => x.HouseholdId).IsRequired();
        b.Property(x => x.ZoneId).IsRequired();
        b.Property(x => x.CollectorId);
        b.Property(x => x.PickupDate).HasColumnType("date").IsRequired();
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();

        b.ComplexProperty(x => x.Window, w =>
        {
            w.Property(p => p.Start).HasColumnName("WindowStart").HasColumnType("time").IsRequired();
            w.Property(p => p.End).HasColumnName("WindowEnd").HasColumnType("time").IsRequired();
        });

        b.HasMany(x => x.Items)
            .WithOne()
            .HasForeignKey("PickupRequestId")
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne<Household>()
            .WithMany()
            .HasForeignKey(x => x.HouseholdId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne<Zone>()
            .WithMany()
            .HasForeignKey(x => x.ZoneId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne<Collector>()
            .WithMany()
            .HasForeignKey(x => x.CollectorId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => new { x.ZoneId, x.PickupDate });
    }
}