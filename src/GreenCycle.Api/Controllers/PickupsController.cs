using FluentValidation;

using GreenCycle.Application.Pickups;

using Microsoft.AspNetCore.Mvc;

namespace GreenCycle.Api.Controllers;

[ApiController]
[Route("api/v1")]
public sealed class PickupsController(IPickupService service) : ControllerBase
{
    [HttpGet("windows")]
    public async Task<ActionResult<IReadOnlyList<WindowDto>>> Windows(Guid zoneId, DateOnly date, CancellationToken ct) =>
        Ok(await service.GetWindowsAsync(zoneId, date, ct));

    [HttpGet("pickups/{id:guid}")]
    public async Task<ActionResult<PickupDto>> GetById(Guid id, CancellationToken ct) =>
        await service.GetAsync(id, ct);

    [HttpPost("pickups")]
    [ProducesResponseType<PickupDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(
        CreatePickupRequest request, [FromServices] IValidator<CreatePickupRequest> validator, CancellationToken ct)
    {
        var result = await validator.ValidateAsync(request, ct);
        if (!result.IsValid)
            return ValidationProblem(new ValidationProblemDetails(result.ToDictionary()));

        var dto = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
    }

    [HttpPost("pickups/{id:guid}/cancel")]
    public async Task<ActionResult<PickupDto>> Cancel(Guid id, CancellationToken ct) =>
        await service.CancelAsync(id, ct);

    [HttpPost("pickups/{id:guid}/reschedule")]
    public async Task<ActionResult<PickupDto>> Reschedule(Guid id, ReschedulePickupRequest request, CancellationToken ct) =>
        await service.RescheduleAsync(id, request.WindowId, ct);
}