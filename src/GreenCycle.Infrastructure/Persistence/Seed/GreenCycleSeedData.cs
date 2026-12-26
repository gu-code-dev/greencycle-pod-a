using GreenCycle.Domain.Entities;

using Microsoft.EntityFrameworkCore;

namespace GreenCycle.Infrastructure.Persistence.Seed;

public static class GreenCycleSeedData
{
    public static readonly Guid ZoneNorthId = Guid.Parse("11111111-1111-1111-1111-111111111101");
    public static readonly Guid ZoneSouthId = Guid.Parse("11111111-1111-1111-1111-111111111102");

    public static readonly Guid CategoryPaperId = Guid.Parse("22222222-2222-2222-2222-222222222201");
    public static readonly Guid CategoryPlasticId = Guid.Parse("22222222-2222-2222-2222-222222222202");
    public static readonly Guid CategoryMetalId = Guid.Parse("22222222-2222-2222-2222-222222222203");

    public static void Seed(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Zone>().HasData(
            new { Id = ZoneNorthId, Code = "N01", Name = "North Zone" },
            new { Id = ZoneSouthId, Code = "S01", Name = "South Zone" });

        modelBuilder.Entity<WasteCategory>().HasData(
            new { Id = CategoryPaperId, Name = "Paper", PointsPerKg = 4.00m, IsActive = true },
            new { Id = CategoryPlasticId, Name = "Plastic", PointsPerKg = 6.00m, IsActive = true },
            new { Id = CategoryMetalId, Name = "Metal", PointsPerKg = 10.00m, IsActive = true });
    }
}