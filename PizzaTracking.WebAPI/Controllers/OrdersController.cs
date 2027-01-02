using PizzaTracking.Application.Features.Orders.Queries.GetOrderEta;
using PizzaTracking.Application.Features.Orders.Commands.Reorder;
using PizzaTracking.Application.Features.Orders.Commands.CreateTrackingLink;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PizzaTracking.Application.Common.Models;
using PizzaTracking.Application.Features.Orders.Commands.CancelOrder;
using PizzaTracking.Application.Features.Orders.Commands.CreateOrder;
using PizzaTracking.Application.Features.Orders.Common;
using PizzaTracking.Application.Features.Orders.Queries.GetActiveOrder;
using PizzaTracking.Application.Features.Orders.Queries.GetMyOrders;
using PizzaTracking.Application.Features.Orders.Queries.GetOrderById;
using PizzaTracking.Application.Features.Orders.Queries.GetOrderDriverLocation;
using PizzaTracking.Domain.Enums;
using PizzaTracking.WebAPI.Authorization;

namespace PizzaTracking.WebAPI.Controllers;

[Route("api/orders")]
[Authorize]
public sealed class OrdersController(ISender sender) : ApiControllerBase(sender)
{
    /// <summary>Place an order from the current cart (prices calculated on the server).</summary>
    [HttpPost]
    [Authorize(Policy = Policies.CustomerOnly)]
    [ProducesResponseType<CreateOrderResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreateOrderCommand command, CancellationToken ct) =>
        CreatedOrProblem(await Sender.Send(command, ct), nameof(GetById), r => new { id = r.OrderId });

    /// <summary>Own order history (paged, newest first).</summary>
    [HttpGet]
    [Authorize(Policy = Policies.CustomerOnly)]
    [ProducesResponseType<PagedResult<OrderSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMine(
        [FromQuery] OrderStatus? status, [FromQuery] int? pageNumber, [FromQuery] int? pageSize, CancellationToken ct) =>
        OkOrProblem(await Sender.Send(new GetMyOrdersQuery(status, pageNumber, pageSize), ct));

    [HttpGet("active")]
    [Authorize(Policy = Policies.CustomerOnly)]
    [ProducesResponseType<OrderSummaryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetActive(CancellationToken ct) =>
        OkOrProblem(await Sender.Send(new GetActiveOrderQuery(), ct));

    /// <summary>Order details + driver + live location (owner, assigned driver or admin).</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<OrderDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct) =>
        OkOrProblem(await Sender.Send(new GetOrderByIdQuery(id), ct));

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = Policies.CustomerOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(Guid id, CancelOrderCommand? command, CancellationToken ct) =>
        NoContentOrProblem(await Sender.Send((command ?? new CancelOrderCommand(null)) with { OrderId = id }, ct));

    /// <summary>Latest driver location for the first map render / after reconnect.</summary>
    [HttpGet("{id:guid}/driver-location")]
    [ProducesResponseType<DriverLocationDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDriverLocation(Guid id, CancellationToken ct) =>
        OkOrProblem(await Sender.Send(new GetOrderDriverLocationQuery(id), ct));

    [HttpGet("{id:guid}/eta")]
    public async Task<IActionResult> GetEta(Guid id, CancellationToken ct) =>
        OkOrProblem(await Sender.Send(new GetOrderEtaQuery(id), ct));

    [HttpPost("{id:guid}/reorder")]
    [Authorize(Policy = Policies.CustomerOnly)]
    public async Task<IActionResult> Reorder(Guid id, CancellationToken ct) =>
        OkOrProblem(await Sender.Send(new ReorderCommand(id), ct));

    [HttpPost("{id:guid}/share")]
    [Authorize(Policy = Policies.CustomerOnly)]
    public async Task<IActionResult> Share(Guid id, CancellationToken ct) =>
        OkOrProblem(await Sender.Send(new CreateTrackingLinkCommand(id), ct));
}
