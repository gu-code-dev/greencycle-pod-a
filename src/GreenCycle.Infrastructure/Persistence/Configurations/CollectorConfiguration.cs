using GreenCycle.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GreenCycle.Infrastructure.Persistence.Configurations;

public sealed class CollectorConfiguration : IEntityTypeConfiguration<Collector>
{
    public void Configure(EntityTypeBuilder<Collector> b)
    {
        b.ToTable("Collectors", t =>
        {
            t.HasCheckConstraint("CK_Collectors_MaxStopsPerWindow_Positive", "[MaxStopsPerWindow] > 0");
        });

        b.HasKey(x => x.Id);
        b.Ignore(x => x.DomainEvents);
        b.Ignore(x => x.ScheduledStops);

        b.Property(x => x.Name).HasMaxLength(150).IsRequired();
        b.Property(x => x.ZoneId).IsRequired();
        b.Property(x => x.MaxStopsPerWindow).IsRequired();

        b.HasOne<Zone>()
            .WithMany()
            .HasForeignKey(x => x.ZoneId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => x.ZoneId);
    }
}