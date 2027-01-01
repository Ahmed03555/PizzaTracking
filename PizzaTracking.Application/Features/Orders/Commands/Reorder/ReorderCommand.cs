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

namespace PizzaTracking.Application.Features.Orders.Commands.Reorder;

public sealed record ReorderCommand(Guid OrderId) : ICommand<ReorderResponse>;
public sealed record ReorderResponse(int AddedLines, IReadOnlyList<string> Unavailable);
