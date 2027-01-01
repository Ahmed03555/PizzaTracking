using PizzaTracking.Application.Features.Pizzas.Queries.GetRecommendations;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PizzaTracking.Application.Common.Models;
using PizzaTracking.Application.Features.Pizzas.Commands.CreatePizza;
using PizzaTracking.Application.Features.Pizzas.Commands.DeletePizza;
using PizzaTracking.Application.Features.Pizzas.Commands.UpdatePizza;
using PizzaTracking.Application.Features.Pizzas.Commands.UploadPizzaImage;
using PizzaTracking.Application.Features.Pizzas.Queries.GetPizzaById;
using PizzaTracking.Application.Features.Pizzas.Queries.GetPizzas;
using PizzaTracking.Application.Features.Pizzas.Queries.SearchPizzaSuggestions;
using PizzaTracking.WebAPI.Authorization;

namespace PizzaTracking.WebAPI.Controllers;

[Route("api/pizzas")]
public sealed class PizzasController(ISender sender) : ApiControllerBase(sender)
{
    /// <summary>Paged menu. Query: search, categoryId, pageNumber, pageSize (max 50).</summary>
    [HttpGet]
    [AllowAnonymous]
    [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any)]
    [ProducesResponseType<PagedResult<PizzaDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search,
        [FromQuery] Guid? categoryId,
        [FromQuery] int? pageNumber,
        [FromQuery] int? pageSize,
        CancellationToken ct) =>
        OkOrProblem(await Sender.Send(new GetPizzasQuery(search, categoryId, true, pageNumber, pageSize), ct));

    /// <summary>Autocomplete (call it debounced from the UI). Example: /api/pizzas/suggestions?term=mar</summary>
    [HttpGet("suggestions")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Search)]
    [ResponseCache(Duration = 120, Location = ResponseCacheLocation.Any)]
    [ProducesResponseType<IReadOnlyList<PizzaSuggestionDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Suggestions([FromQuery] string term, [FromQuery] int limit = 8, CancellationToken ct = default) =>
        OkOrProblem(await Sender.Send(new SearchPizzaSuggestionsQuery(term ?? string.Empty, limit), ct));

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any)]
    [ProducesResponseType<PizzaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct) =>
        OkOrProblem(await Sender.Send(new GetPizzaByIdQuery(id), ct));

    [HttpPost]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType<Guid>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreatePizzaCommand command, CancellationToken ct) =>
        CreatedOrProblem(await Sender.Send(command, ct), nameof(GetById), id => new { id });

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdatePizzaCommand command, CancellationToken ct) =>
        NoContentOrProblem(await Sender.Send(command with { Id = id }, ct));

    /// <summary>Soft delete.</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        NoContentOrProblem(await Sender.Send(new DeletePizzaCommand(id), ct));

    /// <summary>Upload a photo (JPEG/PNG/WebP ≤ 5 MB). Converted to WebP in the background → 202.</summary>
    [HttpPost("{id:guid}/image")]
    [Authorize(Policy = Policies.AdminOnly)]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> UploadImage(Guid id, IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        var result = await Sender.Send(new UploadPizzaImageCommand(id, stream, file.FileName, file.Length), ct);
        return result.IsSuccess ? Accepted() : ToProblem(result);
    }

    [HttpGet("{id:guid}/recommendations")]
    [AllowAnonymous]
    public async Task<IActionResult> Recommendations(Guid id, CancellationToken ct) =>
        OkOrProblem(await Sender.Send(new GetRecommendationsQuery(id), ct));
}
