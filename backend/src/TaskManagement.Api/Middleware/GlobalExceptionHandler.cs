using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.Api.Extensions;
using TaskManagement.Application.Exceptions;

namespace TaskManagement.Api.Middleware;

/// <summary>
/// Converts every exception that reaches the pipeline into an RFC 7807 ProblemDetails response.
/// This is the only place that writes error response bodies for exceptions.
/// </summary>
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    /// <summary>Detail returned for unexpected errors outside Development.</summary>
    public const string GenericErrorDetail = "An unexpected error occurred.";

    /// <summary>Detail returned for validation failures.</summary>
    public const string ValidationErrorDetail = "One or more validation errors occurred.";

    private readonly IProblemDetailsService _problemDetailsService;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<GlobalExceptionHandler> _logger;

    /// <summary>
    /// Creates the handler.
    /// </summary>
    public GlobalExceptionHandler(
        IProblemDetailsService problemDetailsService,
        IHostEnvironment environment,
        ILogger<GlobalExceptionHandler> logger)
    {
        ArgumentNullException.ThrowIfNull(problemDetailsService);
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(logger);

        _problemDetailsService = problemDetailsService;
        _environment = environment;
        _logger = logger;
    }

    /// <inheritdoc />
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(exception);

        var problemDetails = CreateProblemDetails(exception);

        if (problemDetails.Status == StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(
                exception,
                "Unhandled exception for {Method} {Path} (TraceId {TraceId})",
                httpContext.Request.Method,
                httpContext.Request.Path,
                httpContext.TraceIdentifier);
        }

        httpContext.Response.StatusCode = problemDetails.Status!.Value;

        var written = await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails,
        });

        if (!written)
        {
            // The service writes nothing when the Accept header excludes JSON; send the same body anyway.
            problemDetails.Extensions[ProblemDetailsExtensions.TraceIdKey] = httpContext.TraceIdentifier;
            await TypedResults.Problem(problemDetails).ExecuteAsync(httpContext);
        }

        return true;
    }

    private ProblemDetails CreateProblemDetails(Exception exception) => exception switch
    {
        ValidationException validationException => new ValidationProblemDetails(
            validationException.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray()))
        {
            Status = StatusCodes.Status400BadRequest,
            Detail = ValidationErrorDetail,
        },
        InvalidCredentialsException => Create(StatusCodes.Status401Unauthorized, exception.Message),
        ForbiddenException => Create(StatusCodes.Status403Forbidden, exception.Message),
        NotFoundException => Create(StatusCodes.Status404NotFound, exception.Message),
        ConflictException => Create(StatusCodes.Status409Conflict, exception.Message),
        ServiceUnavailableException => Create(StatusCodes.Status503ServiceUnavailable, exception.Message),
        _ => Create(
            StatusCodes.Status500InternalServerError,
            _environment.IsDevelopment() ? exception.Message : GenericErrorDetail),
    };

    private static ProblemDetails Create(int status, string detail) => new()
    {
        Status = status,
        Detail = detail,
    };
}
