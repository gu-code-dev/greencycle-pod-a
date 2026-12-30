using GreenCycle.Domain.Common;
using GreenCycle.Domain.Entities;
using GreenCycle.Domain.Enums;
using GreenCycle.Domain.ValueObjects;
using GreenCycle.Infrastructure.Persistence;
using GreenCycle.Infrastructure.Persistence.Seed;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GreenCycle.IntegrationTests;

public sealed class TonnageViewTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task ViewAndPointsFunction_MatchLinqAndDomain()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GreenCycleDbContext>();
        var paperId = GreenCycleSeedData.CategoryPaperId;
        var paper = await db.WasteCategories.SingleAsync(c => c.Id == paperId);

        var zone = new Zone(Guid.NewGuid(), "T07", "Tonnage test zone");
        var household = new Household(Guid.NewGuid(), "Tonnage home", zone.Id);
        var collector = new Collector(Guid.NewGuid(), "Tonnage collector", zone.Id, 5);
        var month = new DateOnly(2026, 3, 1);

        PickupRequest Booked(decimal kg)
        {
            var pickup = new PickupRequest(Guid.NewGuid(), household.Id, zone.Id, month.AddDays(4),
                new TimeWindow(new TimeOnly(9, 0), new TimeOnly(10, 0)));
            pickup.AddItem(paper, kg);
            pickup.Book(collector);
            return pickup;
        }

        var completed = Booked(12.5m);
        completed.Complete(household);
        db.AddRange(zone, household, collector, completed, Booked(99m));
        await db.SaveChangesAsync();

        var expected = await db.PickupRequests
            .Where(p => p.ZoneId == zone.Id && p.Status == PickupStatus.Completed
                && p.PickupDate >= month && p.PickupDate < month.AddMonths(1))
            .SelectMany(p => p.Items)
            .Where(i => i.CategoryId == paperId)
            .SumAsync(i => i.WeightKg);

        var actual = await db.Database.SqlQuery<decimal>(
            $"SELECT TotalWeightKg AS Value FROM dbo.vw_ZoneTonnage WHERE ZoneId = {zone.Id} AND CategoryId = {paperId} AND MonthStart = {month}")
            .ToListAsync();

        Assert.Equal(12.5m, expected);
        Assert.Equal(expected, Assert.Single(actual));

        var points = await db.Database.SqlQuery<int>(
            $"SELECT dbo.fn_PointsFor({paperId}, {5.5m}) AS Value").ToListAsync();

        Assert.Equal(PointsPolicy.CalculatePoints(5.5m, paper.PointsPerKg), Assert.Single(points));
    }
}