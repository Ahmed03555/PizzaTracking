using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PizzaTracking.Application.Features.Categories.Commands.CreateCategory;
using PizzaTracking.Application.Features.Categories.Commands.DeleteCategory;
using PizzaTracking.Application.Features.Categories.Commands.UpdateCategory;
using PizzaTracking.Application.Features.Categories.Queries.GetCategories;
using PizzaTracking.WebAPI.Authorization;

namespace PizzaTracking.WebAPI.Controllers;

[Route("api/categories")]
public sealed class CategoriesController(ISender sender) : ApiControllerBase(sender)
{
    /// <summary>Public, cached list (server cache + 60 s browser/CDN cache).</summary>
    [HttpGet]
    [AllowAnonymous]
    [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any)]
    [ProducesResponseType<IReadOnlyList<CategoryDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken ct) =>
        OkOrProblem(await Sender.Send(new GetCategoriesQuery(), ct));

    [HttpPost]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType<Guid>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreateCategoryCommand command, CancellationToken ct)
    {
        var result = await Sender.Send(command, ct);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : ToProblem(result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdateCategoryCommand command, CancellationToken ct) =>
        NoContentOrProblem(await Sender.Send(command with { Id = id }, ct));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        NoContentOrProblem(await Sender.Send(new DeleteCategoryCommand(id), ct));
}
