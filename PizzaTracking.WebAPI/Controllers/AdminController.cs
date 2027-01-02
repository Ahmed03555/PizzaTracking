using PizzaTracking.Application.Features.Analytics.Queries.GetAnalytics;
using PizzaTracking.Application.Features.Analytics.Queries.GetDemandForecast;
using PizzaTracking.Application.Features.Analytics.Queries.GetLateOrders;
using PizzaTracking.Application.Features.Orders.Commands.UnassignDriver;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PizzaTracking.Application.Common.Models;
using PizzaTracking.Application.Features.Drivers.Commands.CreateDriver;
using PizzaTracking.Application.Features.Drivers.Queries.GetDrivers;
using PizzaTracking.Application.Features.Orders.Commands.AssignDriver;
using PizzaTracking.Application.Features.Orders.Commands.UpdateOrderStatus;
using PizzaTracking.Application.Features.Orders.Common;
using PizzaTracking.Application.Features.Orders.Queries.GetAdminOrders;
using PizzaTracking.Application.Features.Orders.Queries.GetDashboardStats;
using PizzaTracking.Application.Features.Orders.Queries.GetOrderById;
using PizzaTracking.Domain.Enums;
using PizzaTracking.WebAPI.Authorization;

namespace PizzaTracking.WebAPI.Controllers;

/// <summary>Restaurant dashboard endpoints (Admin role only).</summary>
[Route("api/admin")]
[Authorize(Policy = Policies.AdminOnly)]
public sealed class AdminController(ISender sender) : ApiControllerBase(sender)
{
    /// <summary>All orders. status = comma separated (e.g. "Pending,Ready"), dates are UTC, search = order number prefix.</summary>
    [HttpGet("orders")]
    [ProducesResponseType<PagedResult<AdminOrderSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOrders(
        [FromQuery] string? status,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] string? search,
        [FromQuery] int? pageNumber,
        [FromQuery] int? pageSize,
        CancellationToken ct) =>
        OkOrProblem(await Sender.Send(
            new GetAdminOrdersQuery(ParseStatuses(status), fromDate, toDate, search, pageNumber, pageSize), ct));

    [HttpGet("orders/{id:guid}")]
    [ProducesResponseType<OrderDetailsDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOrder(Guid id, CancellationToken ct) =>
        OkOrProblem(await Sender.Send(new GetOrderByIdQuery(id), ct));

    /// <summary>Confirmed / Preparing / Ready / Cancelled (reason required).</summary>
    [HttpPut("orders/{id:guid}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateStatus(Guid id, UpdateOrderStatusCommand command, CancellationToken ct) =>
        NoContentOrProblem(await Sender.Send(command with { OrderId = id }, ct));

    [HttpPost("orders/{id:guid}/assign-driver")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AssignDriver(Guid id, AssignDriverCommand command, CancellationToken ct) =>
        NoContentOrProblem(await Sender.Send(command with { OrderId = id }, ct));

    [HttpGet("drivers")]
    [ProducesResponseType<IReadOnlyList<DriverDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDrivers([FromQuery] bool onlyAvailable, CancellationToken ct) =>
        OkOrProblem(await Sender.Send(new GetDriversQuery(onlyAvailable), ct));

    [HttpPost("drivers")]
    [ProducesResponseType<Guid>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateDriver(CreateDriverCommand command, CancellationToken ct)
    {
        var result = await Sender.Send(command, ct);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : ToProblem(result);
    }

    [HttpGet("dashboard")]
    [ProducesResponseType<DashboardStatsDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Dashboard(CancellationToken ct) =>
        OkOrProblem(await Sender.Send(new GetDashboardStatsQuery(), ct));

    private static IReadOnlyList<OrderStatus>? ParseStatuses(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        return value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => Enum.TryParse<OrderStatus>(s, ignoreCase: true, out var parsed) ? parsed : (OrderStatus?)null)
            .Where(s => s.HasValue)
            .Select(s => s!.Value)
            .Distinct()
            .ToList();
    }

    [HttpGet("analytics")]
    public async Task<IActionResult> Analytics([FromQuery] int? days, CancellationToken ct) =>
        OkOrProblem(await Sender.Send(new GetAnalyticsQuery(days ?? 30), ct));

    [HttpGet("forecast")]
    public async Task<IActionResult> Forecast(CancellationToken ct) =>
        OkOrProblem(await Sender.Send(new GetDemandForecastQuery(), ct));

    [HttpGet("orders/late")]
    public async Task<IActionResult> LateOrders(CancellationToken ct) =>
        OkOrProblem(await Sender.Send(new GetLateOrdersQuery(), ct));

    [HttpDelete("orders/{id:guid}/driver")]
    public async Task<IActionResult> UnassignDriver(Guid id, CancellationToken ct) =>
        NoContentOrProblem(await Sender.Send(new UnassignDriverCommand(id), ct));
}
