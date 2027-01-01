using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PizzaTracking.Application.Features.Orders.Queries.GetSharedTracking;
using PizzaTracking.WebAPI.Authorization;

namespace PizzaTracking.WebAPI.Controllers;

/// <summary>Public "share my order" tracking. The signed token is the authorization.</summary>
[Route("api/track")]
public sealed class TrackController(ISender sender) : ApiControllerBase(sender)
{
    [HttpGet("{token}")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Search)]
    [ResponseCache(NoStore = true)]
    public async Task<IActionResult> Get(string token, CancellationToken ct) =>
        OkOrProblem(await Sender.Send(new GetSharedTrackingQuery(token), ct));
}
