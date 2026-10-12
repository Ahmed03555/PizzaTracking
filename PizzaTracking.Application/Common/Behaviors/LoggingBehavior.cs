using MediatR;
using Microsoft.Extensions.Logging;
using PizzaTracking.Domain.Common;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Application.Common.Behaviors
{
    public sealed class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull where TResponse : Result
    {
        private const int SlowRequestThresholdMs = 500;
        private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;

        public LoggingBehavior(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
        {
            _logger=logger;
        }

        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            var requestName = typeof(TRequest).Name;
            _logger.LogInformation("Handling {RequestName}", requestName);

            var stopwatch = Stopwatch.StartNew();
            var response = await next();
            stopwatch.Stop();

            if (response.IsFailure)
            {
                _logger.LogWarning(
                    "{RequestName} failed in {ElapsedMs} ms. Errors: {Errors}",
                     requestName, stopwatch.ElapsedMilliseconds,
                     string.Join("|", response.Errors.Select(e => $"{e.Code}: {e.Message}"))
                    );
            }
            else if (stopwatch.ElapsedMilliseconds > SlowRequestThresholdMs)
            {
                _logger.LogWarning(
                      "{RequestName} is slow: {ElapsedMs} ms",
                      requestName, stopwatch.ElapsedMilliseconds
                    );
            }
            else
            {
                _logger.LogWarning(
                "{RequestName} handled in {ElapsedMs} ms",
                requestName, stopwatch.ElapsedMilliseconds
                    );
            }

            return response;
        }
    }
}

