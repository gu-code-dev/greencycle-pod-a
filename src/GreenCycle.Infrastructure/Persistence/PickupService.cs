using GreenCycle.Application.Pickups;
using GreenCycle.Domain.Entities;
using GreenCycle.Domain.Enums;
using GreenCycle.Domain.ValueObjects;

using Microsoft.EntityFrameworkCore;

namespace GreenCycle.Infrastructure.Persistence;

public sealed class PickupService(GreenCycleDbContext db, TimeProvider clock) : IPickupService
{
    private static readonly TimeSpan India = new(5, 30, 0);

    public async Task<IReadOnlyList<WindowDto>> GetWindowsAsync(Guid zoneId, DateOnly date, CancellationToken ct) =>
        await db.CollectorWindows.AsNoTracking()
            .Where(w => w.ZoneId == zoneId && w.WindowDate == date && w.BookedStops < w.MaxStops)
            .OrderBy(w => w.StartTime)
            .Select(w => new WindowDto(w.Id, w.WindowDate, w.StartTime, w.EndTime, w.MaxStops - w.BookedStops))
            .ToListAsync(ct);

    public async Task<PickupDto> GetAsync(Guid id, CancellationToken ct) => ToDto(await FindPickupAsync(id, ct));

    public async Task<PickupDto> CreateAsync(CreatePickupRequest request, CancellationToken ct)
    {
        if (!await db.Households.AnyAsync(h => h.Id == request.HouseholdId, ct))
            throw new BookingException(404, "Household not found.");

        var window = await FindWindowAsync(request.WindowId, ct);
        EnsureBeforeCutOff(window.WindowDate);
        await ReserveAsync(window, ct);

        var pickup = new PickupRequest(Guid.NewGuid(), request.HouseholdId, window.ZoneId,
            window.WindowDate, new TimeWindow(window.StartTime, window.EndTime));

        foreach (var item in request.Items)
        {
            var category = await db.WasteCategories.SingleOrDefaultAsync(c => c.Id == item.CategoryId, ct);
            if (category is null || !category.IsActive)
                throw new BookingException(422, "Category is missing or inactive.");
            pickup.AddItem(category, item.WeightKg);
        }

        var collector = await db.Collectors.SingleAsync(c => c.Id == window.CollectorId, ct);
        pickup.Book(collector, clock.GetUtcNow());
        db.PickupRequests.Add(pickup);

        await SaveAsync(window, ct);
        return ToDto(pickup);
    }

    public async Task<PickupDto> CancelAsync(Guid id, CancellationToken ct)
    {
        var pickup = await FindPickupAsync(id, ct);
        if (pickup.Status == PickupStatus.Cancelled)
            return ToDto(pickup);
        if (pickup.Status != PickupStatus.Booked)
            throw new BookingException(422, "Only a booked pickup can be cancelled.");
        EnsureBeforeCutOff(pickup.PickupDate);

        var window = await FindBookedWindowAsync(pickup, ct);
        window.BookedStops--;
        pickup.Cancel();

        await SaveAsync(window, ct);
        return ToDto(pickup);
    }

    public async Task<PickupDto> RescheduleAsync(Guid id, Guid windowId, CancellationToken ct)
    {
        var pickup = await FindPickupAsync(id, ct);
        if (pickup.Status != PickupStatus.Booked)
            throw new BookingException(422, "Only a booked pickup can be rescheduled.");
        EnsureBeforeCutOff(pickup.PickupDate);

        var oldWindow = await FindBookedWindowAsync(pickup, ct);
        var newWindow = await FindWindowAsync(windowId, ct);
        if (oldWindow.Id == newWindow.Id)
            return ToDto(pickup);
        if (newWindow.ZoneId != pickup.ZoneId)
            throw new BookingException(422, "The new window is in another zone.");
        EnsureBeforeCutOff(newWindow.WindowDate);

        await ReserveAsync(newWindow, ct);
        oldWindow.BookedStops--;
        pickup.Reschedule(newWindow.CollectorId, newWindow.WindowDate,
            new TimeWindow(newWindow.StartTime, newWindow.EndTime));

        await SaveAsync(newWindow, ct);
        return ToDto(pickup);
    }

    private void EnsureBeforeCutOff(DateOnly pickupDate)
    {
        // Cut-off: 20:00 India time on the day before the pickup.
        var cutOff = new DateTimeOffset(pickupDate.AddDays(-1).ToDateTime(new TimeOnly(20, 0)), India);
        if (clock.GetUtcNow() > cutOff)
            throw new BookingException(422, "The cut-off time for this date has passed.");
    }

    private async Task ReserveAsync(CollectorWindow window, CancellationToken ct)
    {
        if (window.BookedStops >= window.MaxStops)
            throw new BookingException(409, "This window is full.", await OthersAsync(window, ct));
        window.BookedStops++;
    }

    // One SaveChanges is one transaction. RowVersion rejects a stale window update.
    private async Task SaveAsync(CollectorWindow window, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new BookingException(409, "The window changed. Please retry or pick another.",
                await OthersAsync(window, ct));
        }
    }

    private async Task<IReadOnlyList<WindowDto>> OthersAsync(CollectorWindow window, CancellationToken ct) =>
        [.. (await GetWindowsAsync(window.ZoneId, window.WindowDate, ct)).Where(w => w.Id != window.Id)];

    private async Task<CollectorWindow> FindWindowAsync(Guid id, CancellationToken ct) =>
        await db.CollectorWindows.SingleOrDefaultAsync(w => w.Id == id, ct)
        ?? throw new BookingException(404, "Window not found.");

    private async Task<PickupRequest> FindPickupAsync(Guid id, CancellationToken ct) =>
        await db.PickupRequests.SingleOrDefaultAsync(p => p.Id == id, ct)
        ?? throw new BookingException(404, "Pickup not found.");

    private Task<CollectorWindow> FindBookedWindowAsync(PickupRequest pickup, CancellationToken ct)
    {
        var (collectorId, date, start, end) =
            (pickup.CollectorId, pickup.PickupDate, pickup.Window.Start, pickup.Window.End);
        return db.CollectorWindows.SingleAsync(w => w.CollectorId == collectorId && w.WindowDate == date
            && w.StartTime == start && w.EndTime == end, ct);
    }

    private static PickupDto ToDto(PickupRequest p) =>
        new(p.Id, p.PickupDate, p.Window.Start, p.Window.End, p.Status.ToString());
}