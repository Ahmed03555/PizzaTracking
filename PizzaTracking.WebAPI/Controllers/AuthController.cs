using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PizzaTracking.Application.Features.Auth.Commands.Login;
using PizzaTracking.Application.Features.Auth.Commands.Logout;
using PizzaTracking.Application.Features.Auth.Commands.RefreshToken;
using PizzaTracking.Application.Features.Auth.Commands.Register;
using PizzaTracking.Application.Features.Auth.Common;
using PizzaTracking.WebAPI.Authorization;

namespace PizzaTracking.WebAPI.Controllers;

/// <summary>Register / login / refresh / logout. Strict rate limit against brute force.</summary>
[Route("api/auth")]
[EnableRateLimiting(RateLimitPolicies.Auth)]
public sealed class AuthController(ISender sender) : ApiControllerBase(sender)
{
    private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

    /// <summary>Register a new customer account.</summary>
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(RegisterCommand command, CancellationToken ct) =>
        OkOrProblem(await Sender.Send(command with { IpAddress = ClientIp }, ct));

    /// <summary>Returns an access token (15 min) and a refresh token (14 days).</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginCommand command, CancellationToken ct) =>
        OkOrProblem(await Sender.Send(command with { IpAddress = ClientIp }, ct));

    /// <summary>Exchange a refresh token for a new pair (the old one is revoked).</summary>
    [HttpPost("refresh-token")]
    [AllowAnonymous]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh(RefreshTokenCommand command, CancellationToken ct) =>
        OkOrProblem(await Sender.Send(command with { IpAddress = ClientIp }, ct));

    /// <summary>Revoke the refresh token.</summary>
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(LogoutCommand command, CancellationToken ct) =>
        NoContentOrProblem(await Sender.Send(command, ct));
}
