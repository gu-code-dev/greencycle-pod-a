using GreenCycle.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GreenCycle.Infrastructure.Persistence.Configurations;

public sealed class WasteCategoryConfiguration : IEntityTypeConfiguration<WasteCategory>
{
    public void Configure(EntityTypeBuilder<WasteCategory> b)
    {
        b.ToTable("WasteCategories", t =>
        {
            t.HasCheckConstraint("CK_WasteCategories_PointsPerKg_NonNegative", "[PointsPerKg] >= 0");
        });

        b.HasKey(x => x.Id);
        b.Ignore(x => x.DomainEvents);

        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.PointsPerKg).HasColumnType("decimal(18,2)").IsRequired();
        b.Property(x => x.IsActive).IsRequired();

        b.HasIndex(x => x.Name).IsUnique();
    }
}