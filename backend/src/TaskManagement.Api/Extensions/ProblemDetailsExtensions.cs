using TaskManagement.Api.Middleware;

namespace TaskManagement.Api.Extensions;

/// <summary>
/// Registers consistent ProblemDetails error responses.
/// </summary>
public static class ProblemDetailsExtensions
{
    /// <summary>Name of the ProblemDetails extension member that carries the request's trace id.</summary>
    public const string TraceIdKey = "traceId";

    /// <summary>
    /// Adds ProblemDetails (with a trace id on every error response) and the global exception handler.
    /// </summary>
    public static IServiceCollection AddErrorHandling(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddProblemDetails(options =>
            options.CustomizeProblemDetails = context =>
                context.ProblemDetails.Extensions[TraceIdKey] = context.HttpContext.TraceIdentifier);

        services.AddExceptionHandler<GlobalExceptionHandler>();

        return services;
    }
}
