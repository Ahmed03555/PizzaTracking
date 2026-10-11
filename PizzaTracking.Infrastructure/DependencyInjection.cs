using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PizzaTracking.Domain.Interfaces;
using PizzaTracking.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PizzaTracking.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructureDependencyInjection(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")
                , sql => sql.EnableRetryOnFailure()).ConfigureWarnings(w => w.Ignore(
                       CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning)));
            services.AddScoped<IunitOfWork, UniteOfWork>();
            return services;
        }
    }
}
