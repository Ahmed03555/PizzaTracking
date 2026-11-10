using MediatR;
using PizzaTracking.Domain.Common;

namespace PizzaTracking.Application.Common.Messaging;

/// <summary>Handler for <see cref="ICommand"/>. One handler = one use case (SRP).</summary>
public interface ICommandHandler<in TCommand> : IRequestHandler<TCommand, Result>
    where TCommand : ICommand
{
}

public interface ICommandHandler<in TCommand, TResponse> : IRequestHandler<TCommand, Result<TResponse>>
    where TCommand : ICommand<TResponse>
{
}
