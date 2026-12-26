using GreenCycle.Domain.Entities;
using GreenCycle.Domain.ValueObjects;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GreenCycle.Infrastructure.Persistence.Configurations;

public sealed class PickupItemConfiguration : IEntityTypeConfiguration<PickupItem>
{
    public void Configure(EntityTypeBuilder<PickupItem> b)
    {
        b.ToTable("PickupItems", t =>
        {
            t.HasCheckConstraint("CK_PickupItems_WeightKg_Positive", "[WeightKg] > 0");
            t.HasCheckConstraint("CK_PickupItems_PointsPerKg_NonNegative", "[PointsPerKgSnapshot] >= 0");
        });

        b.HasKey(x => x.Id);
        b.Ignore(x => x.DomainEvents);

        b.Property<Guid>("PickupRequestId").IsRequired();
        b.Property(x => x.CategoryId).IsRequired();
        b.Property(x => x.CategoryName).HasMaxLength(100).IsRequired();
        b.Property(x => x.WeightKg).HasColumnType("decimal(18,3)").IsRequired();
        b.Property(x => x.PointsPerKgSnapshot).HasColumnType("decimal(18,2)").IsRequired();

        b.HasOne<WasteCategory>()
            .WithMany()
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex("PickupRequestId");
    }
}