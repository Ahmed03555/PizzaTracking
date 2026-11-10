using MediatR;
using PizzaTracking.Domain.Common;

namespace PizzaTracking.Application.Common.Messaging;

/// <summary>CQRS write side: a command changes state and returns a Result (no value).</summary>
public interface ICommand : IRequest<Result>, IBaseCommand
{
}

/// <summary>A command that returns a small value (usually the new Id).</summary>
public interface ICommand<TResponse> : IRequest<Result<TResponse>>, IBaseCommand
{
}

/// <summary>Marker used by pipeline behaviors to recognise commands.</summary>
public interface IBaseCommand
{
}
