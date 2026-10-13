using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using PizzaTracking.Application.Common.Behaviors;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection addApplocation(this IServiceCollection services)
        {
            var assembly = typeof(DependencyInjection).Assembly;

            services.AddMediatR(cfg => { cfg.RegisterServicesFromAssembly(assembly);
                cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
                cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
                });
            services.AddAutoMapper(cfg => { cfg.AddMaps(assembly); });
            services.AddValidatorsFromAssembly(assembly);

            return services;
        }
    }
}
