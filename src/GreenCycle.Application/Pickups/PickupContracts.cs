using FluentValidation;

namespace GreenCycle.Application.Pickups;

public sealed record PickupItemRequest(Guid CategoryId, decimal WeightKg);
public sealed record CreatePickupRequest(Guid HouseholdId, Guid WindowId, List<PickupItemRequest> Items);
public sealed record ReschedulePickupRequest(Guid WindowId);
public sealed record WindowDto(Guid Id, DateOnly Date, TimeOnly Start, TimeOnly End, int SpareStops);
public sealed record PickupDto(Guid Id, DateOnly Date, TimeOnly Start, TimeOnly End, string Status);

public interface IPickupService
{
    Task<IReadOnlyList<WindowDto>> GetWindowsAsync(Guid zoneId, DateOnly date, CancellationToken ct);
    Task<PickupDto> GetAsync(Guid id, CancellationToken ct);
    Task<PickupDto> CreateAsync(CreatePickupRequest request, CancellationToken ct);
    Task<PickupDto> CancelAsync(Guid id, CancellationToken ct);
    Task<PickupDto> RescheduleAsync(Guid id, Guid windowId, CancellationToken ct);
}

public sealed class BookingException(int statusCode, string message, IReadOnlyList<WindowDto>? otherWindows = null)
    : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public IReadOnlyList<WindowDto> OtherWindows { get; } = otherWindows ?? [];
}

public sealed class CreatePickupValidator : AbstractValidator<CreatePickupRequest>
{
    public CreatePickupValidator()
    {
        RuleFor(x => x.HouseholdId).NotEmpty();
        RuleFor(x => x.WindowId).NotEmpty();
        RuleFor(x => x.Items).NotEmpty();
        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.CategoryId).NotEmpty();
            item.RuleFor(i => i.WeightKg).GreaterThanOrEqualTo(0.001m).LessThanOrEqualTo(100m);
        });
    }
}