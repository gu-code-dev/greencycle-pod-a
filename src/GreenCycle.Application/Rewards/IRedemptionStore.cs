namespace GreenCycle.Application.Rewards;

public interface IRedemptionStore
{
    Task<IRedemptionTransaction> BeginAsync(CancellationToken ct);
}