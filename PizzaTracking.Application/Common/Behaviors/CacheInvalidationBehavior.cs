using MediatR;
using Microsoft.Extensions.Logging;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Domain.Common;

namespace PizzaTracking.Application.Common.Behaviors;

/// <summary>
/// After a successful write that implements <see cref="IInvalidatesCache"/>,
/// drops the affected cache tags. Handlers stay free of caching code (SRP).
/// A cache failure never fails the request - the data is already committed.
/// </summary>
internal sealed class CacheInvalidationBehavior<TRequest, TResponse>(
    ICacheService cache,
    ILogger<CacheInvalidationBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IInvalidatesCache
    where TResponse : Result
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var response = await next();
        if (response.IsFailure)
            return response;

        foreach (var tag in request.CacheTags)
        {
            try
            {
                await cache.RemoveByTagAsync(tag, cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Cache invalidation failed for tag {CacheTag}", tag);
            }
        }

        return response;
    }
}
