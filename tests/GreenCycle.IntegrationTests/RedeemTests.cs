using GreenCycle.Application.Rewards;
using GreenCycle.Domain.Entities;
using GreenCycle.Domain.Exceptions;
using GreenCycle.Domain.Ledger;
using GreenCycle.Infrastructure.Persistence;
using GreenCycle.Infrastructure.Persistence.Seed;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GreenCycle.IntegrationTests;

public sealed class RedeemTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Redeem_ParallelRequests_SpendsPointsOnce()
    {
        var householdId = await CreateHouseholdAsync(60);

        var results = await Task.WhenAll(
            Enumerable.Range(0, 10).Select(_ => Task.Run(() => TryRedeemAsync(householdId))));

        Assert.Single(results, succeeded => succeeded);
        Assert.Equal(10, await GetBalanceAsync(householdId));
    }

    [Fact]
    public async Task Redeem_FailsBeforeCommit_RollsBack()
    {
        var householdId = await CreateHouseholdAsync(60);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<GreenCycleDbContext>();
            var service = new RedeemService(new FailingStore(new RedemptionStore(db)));

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.RedeemAsync(householdId, 50, "Rollback test"));
        }

        Assert.Equal(60, await GetBalanceAsync(householdId));
    }

    private async Task<Guid> CreateHouseholdAsync(int points)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GreenCycleDbContext>();
        var household = new Household(Guid.NewGuid(), "Meena", GreenCycleSeedData.ZoneNorthId);

        db.Households.Add(household);
        db.LedgerEntries.Add(LedgerEntry.Credit(household.Id, points, "Opening points"));
        await db.SaveChangesAsync();

        return household.Id;
    }

    private async Task<bool> TryRedeemAsync(Guid householdId)
    {
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<RedeemService>();

        try
        {
            await service.RedeemAsync(householdId, 50, "Parallel test");
            return true;
        }
        catch (InsufficientPointsException)
        {
            return false;
        }
    }

    private async Task<int> GetBalanceAsync(Guid householdId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GreenCycleDbContext>();

        return await db.LedgerEntries
            .Where(e => e.HouseholdId == householdId)
            .SumAsync(e => e.SignedPoints);
    }

    // Saves normally, then fails at commit.
    private sealed class FailingStore(IRedemptionStore inner) : IRedemptionStore
    {
        public async Task<IRedemptionTransaction> BeginAsync(CancellationToken ct) =>
            new FailingTransaction(await inner.BeginAsync(ct));
    }

    private sealed class FailingTransaction(IRedemptionTransaction inner) : IRedemptionTransaction
    {
        public Task<bool> LockHouseholdAsync(Guid id, CancellationToken ct) =>
            inner.LockHouseholdAsync(id, ct);

        public Task<List<LedgerEntry>> GetEntriesAsync(Guid id, CancellationToken ct) =>
            inner.GetEntriesAsync(id, ct);

        public void Add(LedgerEntry entry) => inner.Add(entry);

        public Task SaveAsync(CancellationToken ct) => inner.SaveAsync(ct);

        public Task CommitAsync(CancellationToken ct) =>
            throw new InvalidOperationException("Simulated failure");

        public ValueTask DisposeAsync() => inner.DisposeAsync();
    }
}