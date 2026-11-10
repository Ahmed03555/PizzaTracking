using System.Diagnostics;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using PizzaTracking.Domain.Common;

namespace PizzaTracking.WebAPI.Controllers;

/// <summary>
/// Base for thin controllers: HTTP ⇄ MediatR only. Translates a Result into the right
/// status code + RFC 7807 ProblemDetails in ONE place (no duplicated error mapping).
/// Controllers depend on ISender (least privilege) - not IMediator.
/// </summary>
[ApiController]
[Produces("application/json")]
public abstract class ApiControllerBase(ISender sender) : ControllerBase
{
    protected ISender Sender { get; } = sender;

    protected IActionResult OkOrProblem<T>(Result<T> result) =>
        result.IsSuccess ? Ok(result.Value) : ToProblem(result);

    protected IActionResult NoContentOrProblem(Result result) =>
        result.IsSuccess ? NoContent() : ToProblem(result);

    protected IActionResult CreatedOrProblem<T>(Result<T> result, string actionName, Func<T, object> routeValues) =>
        result.IsSuccess
            ? CreatedAtAction(actionName, routeValues(result.Value), result.Value)
            : ToProblem(result);

    protected IActionResult ToProblem(Result result)
    {
        var error = result.Error;
        var status = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError
        };

        var problem = new ProblemDetails
        {
            Status = status,
            Title = error.Type == ErrorType.Validation ? "One or more validation errors occurred." : error.Message,
            Type = $"https://httpstatuses.io/{status}",
            Instance = HttpContext.Request.Path
        };

        problem.Extensions["code"] = error.Code;
        problem.Extensions["traceId"] = Activity.Current?.TraceId.ToString() ?? HttpContext.TraceIdentifier;

        if (error.Type == ErrorType.Validation)
        {
            problem.Extensions["errors"] = result.Errors
                .GroupBy(e => e.Code)
                .ToDictionary(g => g.Key, g => g.Select(e => e.Message).ToArray());
        }

        return new ObjectResult(problem) { StatusCode = status, ContentTypes = { "application/problem+json" } };
    }
}
