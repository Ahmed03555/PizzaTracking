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

namespace PizzaTracking.Application.Features.Analytics.Queries.GetDemandForecast;

public sealed record GetDemandForecastQuery : IQuery<DemandForecastDto>;
public sealed record DemandForecastDto(DateOnly Day, IReadOnlyList<double> ExpectedOrdersByHour);
