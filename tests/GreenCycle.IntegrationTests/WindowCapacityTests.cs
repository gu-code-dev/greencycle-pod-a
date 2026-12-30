using System.Net;
using System.Net.Http.Json;

using GreenCycle.Application.Pickups;
using GreenCycle.Domain.Entities;
using GreenCycle.Infrastructure.Persistence;
using GreenCycle.Infrastructure.Persistence.Seed;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GreenCycle.IntegrationTests;

public sealed class WindowCapacityTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task TwentyParallelBookings_NeverExceedCapacity()
    {
        var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GreenCycleDbContext>();
        var (household, window, other) = await ArrangeAsync(db, maxStops: 3);
        var request = Booking(household, window);

        var responses = await Task.WhenAll(Enumerable.Range(0, 20)
            .Select(_ => client.PostAsJsonAsync("/api/v1/pickups", request)));

        var created = responses.Count(r => r.StatusCode == HttpStatusCode.Created);
        Assert.InRange(created, 1, 3);
        var losers = responses.Where(r => r.StatusCode == HttpStatusCode.Conflict).ToList();
        Assert.Equal(20 - created, losers.Count);
        foreach (var loser in losers)
            Assert.Contains(other.Id.ToString(), await loser.Content.ReadAsStringAsync());

        Assert.Equal(created, await BookedAsync(db, window));
    }

    [Fact]
    public async Task RescheduleThenCancel_MovesAndReleasesTheSlot()
    {
        var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GreenCycleDbContext>();
        var (household, window, other) = await ArrangeAsync(db, maxStops: 1);

        var created = await client.PostAsJsonAsync("/api/v1/pickups", Booking(household, window));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var pickup = await created.Content.ReadFromJsonAsync<PickupDto>();

        var moved = await client.PostAsJsonAsync(
            $"/api/v1/pickups/{pickup!.Id}/reschedule", new ReschedulePickupRequest(other.Id));
        Assert.Equal(HttpStatusCode.OK, moved.StatusCode);
        Assert.Equal(0, await BookedAsync(db, window));
        Assert.Equal(1, await BookedAsync(db, other));

        var cancelled = await client.PostAsync($"/api/v1/pickups/{pickup.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.OK, cancelled.StatusCode);
        Assert.Equal(0, await BookedAsync(db, other));
    }

    [Fact]
    public async Task BookingAfterCutOff_Returns422()
    {
        var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GreenCycleDbContext>();
        var (household, window, _) = await ArrangeAsync(db, maxStops: 1, daysAhead: -1);

        var response = await client.PostAsJsonAsync("/api/v1/pickups", Booking(household, window));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    private static CreatePickupRequest Booking(Household household, CollectorWindow window) =>
        new(household.Id, window.Id, [new(GreenCycleSeedData.CategoryPaperId, 2m)]);

    private static async Task<int> BookedAsync(GreenCycleDbContext db, CollectorWindow window) =>
        (await db.CollectorWindows.AsNoTracking().SingleAsync(w => w.Id == window.Id)).BookedStops;

    private static async Task<(Household, CollectorWindow, CollectorWindow)> ArrangeAsync(
        GreenCycleDbContext db, int maxStops, int daysAhead = 30)
    {
        var zoneId = GreenCycleSeedData.ZoneNorthId;
        var household = new Household(Guid.NewGuid(), "Test home", zoneId);
        var collector = new Collector(Guid.NewGuid(), "Test collector", zoneId, maxStops);
        var date = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(daysAhead);

        CollectorWindow Window(int hour) => new()
        {
            Id = Guid.NewGuid(),
            CollectorId = collector.Id,
            ZoneId = zoneId,
            WindowDate = date,
            StartTime = new TimeOnly(hour, 0),
            EndTime = new TimeOnly(hour + 1, 0),
            MaxStops = maxStops
        };

        var first = Window(9);
        var second = Window(11);
        db.AddRange(household, collector, first, second);
        await db.SaveChangesAsync();
        return (household, first, second);
    }
}