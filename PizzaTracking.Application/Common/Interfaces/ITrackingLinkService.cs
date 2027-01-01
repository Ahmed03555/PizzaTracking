using FluentValidation;
using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Constants;
using PizzaTracking.Application.Common.Extensions;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Entities;
using PizzaTracking.Domain.Enums;
using PizzaTracking.Domain.Errors;
using PizzaTracking.Domain.Insights;

namespace PizzaTracking.Application.Common.Interfaces;

public sealed record TrackingLink(string Token, DateTime ExpiresAt);

public interface ITrackingLinkService
{
    TrackingLink Create(Guid orderId);
    /// <returns>The order id, or null when the token is forged or expired.</returns>
    Guid? Validate(string token);
}
