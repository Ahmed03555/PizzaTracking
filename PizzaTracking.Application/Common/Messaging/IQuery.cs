using MediatR;
using PizzaTracking.Domain.Common;

namespace PizzaTracking.Application.Common.Messaging;

/// <summary>CQRS read side: a query never changes state (AsNoTracking + projection).</summary>
public interface IQuery<TResponse> : IRequest<Result<TResponse>>
{
}

public interface IQueryHandler<in TQuery, TResponse> : IRequestHandler<TQuery, Result<TResponse>>
    where TQuery : IQuery<TResponse>
{
}
