using GreenCycle.Domain.Ledger;

namespace GreenCycle.Application.Rewards;

public interface IRedemptionTransaction : IAsyncDisposable
{
    Task<bool> LockHouseholdAsync(Guid householdId, CancellationToken ct);
    Task<List<LedgerEntry>> GetEntriesAsync(Guid householdId, CancellationToken ct);
    void Add(LedgerEntry entry);
    Task SaveAsync(CancellationToken ct);
    Task CommitAsync(CancellationToken ct);
}