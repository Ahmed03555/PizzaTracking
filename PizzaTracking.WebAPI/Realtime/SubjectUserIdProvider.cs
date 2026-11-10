using Microsoft.AspNetCore.SignalR;
using PizzaTracking.WebAPI.Services;

namespace PizzaTracking.WebAPI.Realtime;

/// <summary>We keep raw JWT claim names ("sub"), so tell SignalR where the user id is.</summary>
internal sealed class SubjectUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) =>
        connection.User?.FindFirst(CurrentUser.SubjectClaim)?.Value;
}
