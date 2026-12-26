using GreenCycle.Domain.Entities;
using GreenCycle.Domain.Ledger;

using Microsoft.EntityFrameworkCore;

namespace GreenCycle.Infrastructure.Persistence;

using GreenCycle.Infrastructure.Persistence.Seed;

public sealed class GreenCycleDbContext : DbContext
{
    public GreenCycleDbContext(DbContextOptions<GreenCycleDbContext> options)
        : base(options)
    {
    }

    public DbSet<WasteCategory> WasteCategories => Set<WasteCategory>();
    public DbSet<Zone> Zones => Set<Zone>();
    public DbSet<Household> Households => Set<Household>();
    public DbSet<Collector> Collectors => Set<Collector>();
    public DbSet<CollectorWindow> CollectorWindows => Set<CollectorWindow>();
    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();
    public DbSet<PickupRequest> PickupRequests => Set<PickupRequest>();
    public DbSet<PickupItem> PickupItems => Set<PickupItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GreenCycleDbContext).Assembly);
        GreenCycleSeedData.Seed(modelBuilder);
    }
}

public sealed class CollectorWindow
{
    public Guid Id { get; set; }
    public Guid CollectorId { get; set; }
    public Guid ZoneId { get; set; }
    public DateOnly WindowDate { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public int MaxStops { get; set; }
    public int BookedStops { get; set; }
    public byte[] RowVersion { get; set; } = [];
}