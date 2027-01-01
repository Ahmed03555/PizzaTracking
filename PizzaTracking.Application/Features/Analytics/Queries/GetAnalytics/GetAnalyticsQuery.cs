using FluentValidation;
using Microsoft.EntityFrameworkCore;
using PizzaTracking.Application.Common.Constants;
using PizzaTracking.Application.Common.Extensions;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Application.Features.Pizzas.Queries.GetPizzas;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Entities;
using PizzaTracking.Domain.Enums;
using PizzaTracking.Domain.Errors;
using PizzaTracking.Domain.Insights;

namespace PizzaTracking.Application.Features.Analytics.Queries.GetAnalytics;

public sealed record GetAnalyticsQuery(int Days = 30) : IQuery<AnalyticsDto>;
public sealed record DailySalesDto(DateOnly Day, int Orders, decimal Revenue);
public sealed record TopPizzaDto(Guid PizzaId, string Name, int Quantity, decimal Revenue);
public sealed record AnalyticsDto(
    int TotalOrders, decimal Revenue, decimal AverageOrderValue, double CancellationRate,
    double RepeatCustomerRate, double? AverageDeliveryMinutes,
    IReadOnlyList<DailySalesDto> Daily, IReadOnlyList<int> OrdersByHour, IReadOnlyList<TopPizzaDto> TopPizzas);
