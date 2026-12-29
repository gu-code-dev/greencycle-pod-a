using GreenCycle.Domain.Ledger;

namespace GreenCycle.Application.Rewards;

public sealed class RedeemService(IRedemptionStore store)
{
    public async Task<int> RedeemAsync(
        Guid householdId, int points, string reason, CancellationToken ct = default)
    {
        await using var tx = await store.BeginAsync(ct);

        if (!await tx.LockHouseholdAsync(householdId, ct))
        {
            throw new KeyNotFoundException("Household not found.");
        }

        var entries = await tx.GetEntriesAsync(householdId, ct);
        var wallet = new Wallet(householdId, entries);
        var debit = wallet.Redeem(points, reason);

        tx.Add(debit);
        await tx.SaveAsync(ct);
        await tx.CommitAsync(ct);

        return wallet.Balance;
    }
}