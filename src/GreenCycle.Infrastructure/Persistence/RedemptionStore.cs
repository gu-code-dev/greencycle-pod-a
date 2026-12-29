using System.Data;

using GreenCycle.Application.Rewards;
using GreenCycle.Domain.Ledger;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace GreenCycle.Infrastructure.Persistence;

public sealed class RedemptionStore(GreenCycleDbContext db) : IRedemptionStore
{
    public async Task<IRedemptionTransaction> BeginAsync(CancellationToken ct)
    {
        var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        return new RedemptionTransaction(db, tx);
    }

    private sealed class RedemptionTransaction(
        GreenCycleDbContext db, IDbContextTransaction tx) : IRedemptionTransaction
    {
        public async Task<bool> LockHouseholdAsync(Guid householdId, CancellationToken ct)
        {
            var ids = await db.Database
                .SqlQuery<Guid>($"SELECT Id AS [Value] FROM Households WITH (UPDLOCK, ROWLOCK) WHERE Id = {householdId}")
                .ToListAsync(ct);

            return ids.Count == 1;
        }

        public Task<List<LedgerEntry>> GetEntriesAsync(Guid householdId, CancellationToken ct) =>
            db.LedgerEntries
                .AsNoTracking()
                .Where(e => e.HouseholdId == householdId)
                .ToListAsync(ct);

        public void Add(LedgerEntry entry) => db.LedgerEntries.Add(entry);

        public Task SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);

        public Task CommitAsync(CancellationToken ct) => tx.CommitAsync(ct);

        public ValueTask DisposeAsync() => tx.DisposeAsync();
    }
}