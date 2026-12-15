using AIBookReader.Application.Common.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace AIBookReader.Api.Exceptions;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _log;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> log) => _log = log;

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken ct)
    {
        var (status, problem) = MapException(exception);

        if (status >= 500)
            _log.LogError(exception, "Unhandled exception on {Path}", httpContext.Request.Path);
        else
            _log.LogWarning(exception, "Request failed {Status} on {Path}", status, httpContext.Request.Path);

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(problem, ct);
        return true;
    }

    private static (int status, ProblemDetails problem) MapException(Exception ex) => ex switch
    {
        ValidationException ve => (
            StatusCodes.Status400BadRequest,
            new HttpValidationProblemDetails(
                ve.Errors
                  .GroupBy(e => e.PropertyName)
                  .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()))
            {
                Status = 400,
                Title = "Validation failed",
                Detail = "One or more fields are invalid."
            }),

        NotFoundException nf => (
            StatusCodes.Status404NotFound,
            new ProblemDetails { Status = 404, Title = "Not found", Detail = nf.Message }),

        InvalidOperationException io => (
            StatusCodes.Status400BadRequest,
            new ProblemDetails { Status = 400, Title = "Invalid operation", Detail = io.Message }),

        UnauthorizedAccessException => (
            StatusCodes.Status401Unauthorized,
            new ProblemDetails { Status = 401, Title = "Unauthorized" }),

        _ => (
            StatusCodes.Status500InternalServerError,
            new ProblemDetails
            {
                Status = 500,
                Title = "Internal Server Error",
                Detail = "An unexpected error occurred."
            })
    };
}