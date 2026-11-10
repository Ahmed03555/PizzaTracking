using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using PizzaTracking.Application.Common.Behaviors;

namespace PizzaTracking.Application;

public static class DependencyInjection
{
    /// <summary>Registers MediatR (CQRS), pipeline behaviors and all validators.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);

            // Order = outermost → innermost (docs §9): Telemetry → Validation → CacheInvalidation → Handler
            cfg.AddOpenBehavior(typeof(TelemetryBehavior<,>));
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
            cfg.AddOpenBehavior(typeof(CacheInvalidationBehavior<,>));
        });

        // Validators are stateless → singleton avoids re-creating them on every request.
        services.AddValidatorsFromAssembly(assembly, ServiceLifetime.Singleton, includeInternalTypes: true);

        // Testable clock (TimeProvider is built into .NET 8+).
        services.AddSingleton(TimeProvider.System);

        return services;
    }
}
