using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PizzaTracking.Application.Features.Cart.Commands.AddCartItem;
using PizzaTracking.Application.Features.Cart.Commands.ClearCart;
using PizzaTracking.Application.Features.Cart.Commands.RemoveCartItem;
using PizzaTracking.Application.Features.Cart.Commands.UpdateCartItem;
using PizzaTracking.Application.Features.Cart.Queries.GetCart;
using PizzaTracking.WebAPI.Authorization;

namespace PizzaTracking.WebAPI.Controllers;

[Route("api/cart")]
[Authorize(Policy = Policies.CustomerOnly)]
public sealed class CartController(ISender sender) : ApiControllerBase(sender)
{
    [HttpGet]
    [ProducesResponseType<CartDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken ct) =>
        OkOrProblem(await Sender.Send(new GetCartQuery(), ct));

    [HttpPost("items")]
    [ProducesResponseType<Guid>(StatusCodes.Status200OK)]
    public async Task<IActionResult> AddItem(AddCartItemCommand command, CancellationToken ct) =>
        OkOrProblem(await Sender.Send(command, ct));

    [HttpPut("items/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateItem(Guid id, UpdateCartItemCommand command, CancellationToken ct) =>
        NoContentOrProblem(await Sender.Send(command with { ItemId = id }, ct));

    [HttpDelete("items/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveItem(Guid id, CancellationToken ct) =>
        NoContentOrProblem(await Sender.Send(new RemoveCartItemCommand(id), ct));

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Clear(CancellationToken ct) =>
        NoContentOrProblem(await Sender.Send(new ClearCartCommand(), ct));
}
