using PizzaTracking.Application.Features.Drivers.Commands.SetAvailability;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PizzaTracking.Application.Features.Deliveries.Commands.AcceptDelivery;
using PizzaTracking.Application.Features.Deliveries.Commands.CompleteDelivery;
using PizzaTracking.Application.Features.Deliveries.Commands.StartDelivery;
using PizzaTracking.Application.Features.Deliveries.Commands.UpdateDriverLocation;
using PizzaTracking.Application.Features.Deliveries.Queries.GetMyDeliveries;
using PizzaTracking.WebAPI.Authorization;

namespace PizzaTracking.WebAPI.Controllers;

/// <summary>Driver app endpoints. The driver id ALWAYS comes from the JWT.</summary>
[Route("api/driver")]
[Authorize(Policy = Policies.DriverOnly)]
public sealed class DriverController(ISender sender) : ApiControllerBase(sender)
{
    [HttpGet("orders")]
    [ProducesResponseType<IReadOnlyList<DriverDeliveryDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyDeliveries(CancellationToken ct) =>
        OkOrProblem(await Sender.Send(new GetMyDeliveriesQuery(), ct));

    [HttpPost("orders/{orderId:guid}/accept")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Accept(Guid orderId, CancellationToken ct) =>
        NoContentOrProblem(await Sender.Send(new AcceptDeliveryCommand(orderId), ct));

    /// <summary>Picked up → order becomes OutForDelivery and live tracking starts.</summary>
    [HttpPost("orders/{orderId:guid}/start")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Start(Guid orderId, CancellationToken ct) =>
        NoContentOrProblem(await Sender.Send(new StartDeliveryCommand(orderId), ct));

    [HttpPost("orders/{orderId:guid}/complete")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Complete(Guid orderId, CancellationToken ct) =>
        NoContentOrProblem(await Sender.Send(new CompleteDeliveryCommand(orderId), ct));

    /// <summary>GPS ping every ~5 s. Rate limited per driver.</summary>
    [HttpPost("location")]
    [EnableRateLimiting(RateLimitPolicies.DriverLocation)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateLocation(UpdateDriverLocationCommand command, CancellationToken ct) =>
        NoContentOrProblem(await Sender.Send(command, ct));

    [HttpPut("availability")]
    public async Task<IActionResult> SetAvailability(SetAvailabilityCommand command, CancellationToken ct) =>
        NoContentOrProblem(await Sender.Send(command, ct));
}
