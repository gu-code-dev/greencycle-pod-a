using GreenCycle.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GreenCycle.Infrastructure.Persistence.Configurations;

public sealed class CollectorWindowConfiguration : IEntityTypeConfiguration<CollectorWindow>
{
    public void Configure(EntityTypeBuilder<CollectorWindow> b)
    {
        b.ToTable("CollectorWindows", t =>
        {
            t.HasCheckConstraint("CK_CollectorWindows_MaxStops_Positive", "[MaxStops] > 0");
            t.HasCheckConstraint("CK_CollectorWindows_BookedStops_Range", "[BookedStops] >= 0 AND [BookedStops] <= [MaxStops]");
            t.HasCheckConstraint("CK_CollectorWindows_TimeOrder", "[EndTime] > [StartTime]");
        });

        b.HasKey(x => x.Id);
        b.Property(x => x.WindowDate).HasColumnType("date").IsRequired();
        b.Property(x => x.StartTime).HasColumnType("time").IsRequired();
        b.Property(x => x.EndTime).HasColumnType("time").IsRequired();
        b.Property(x => x.RowVersion).IsRowVersion();

        b.HasOne<Collector>()
            .WithMany()
            .HasForeignKey(x => x.CollectorId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => new { x.ZoneId, x.WindowDate });
        b.HasIndex(x => new { x.CollectorId, x.WindowDate, x.StartTime, x.EndTime }).IsUnique();
    }
}