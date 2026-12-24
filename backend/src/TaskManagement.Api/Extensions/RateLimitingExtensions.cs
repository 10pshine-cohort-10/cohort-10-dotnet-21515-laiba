using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using TaskManagement.Api.Constants;
using TaskManagement.Api.RateLimiting;

namespace TaskManagement.Api.Extensions;

/// <summary>
/// Registers the rate limiting policies.
/// </summary>
public static class RateLimitingExtensions
{
    private const string RateLimitLoggerCategory = "TaskManagement.Api.RateLimiting";
    private const string UnknownClient = "unknown";
    private const int IPv6NetworkPrefixBytes = 8;

    /// <summary>
    /// Adds the per-IP login and registration policies, each with its own limit. Rejected requests get a 429,
    /// whose ProblemDetails body is written by the status code pages middleware like every other bodiless error.
    /// </summary>
    public static IServiceCollection AddAuthRateLimiting(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddRateLimitOptions(RateLimitPolicies.Login, IpRateLimitOptions.LoginSectionName);
        services.AddRateLimitOptions(RateLimitPolicies.Register, IpRateLimitOptions.RegisterSectionName);
        services.AddRateLimitOptions(
            RateLimitPolicies.AccountSecurity,
            IpRateLimitOptions.AccountSecuritySectionName);

        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.OnRejected = (context, _) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                }

                context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>()
                    .CreateLogger(RateLimitLoggerCategory)
                    .LogWarning("Rate limit exceeded for {Path}", context.HttpContext.Request.Path);

                return ValueTask.CompletedTask;
            };

            limiter.AddPolicy(RateLimitPolicies.Login, context => LimitByIp(context, RateLimitPolicies.Login));
            limiter.AddPolicy(RateLimitPolicies.Register, context => LimitByIp(context, RateLimitPolicies.Register));
            limiter.AddPolicy(
                RateLimitPolicies.AccountSecurity,
                context => LimitByIp(context, RateLimitPolicies.AccountSecurity));
        });

        return services;
    }

    private static void AddRateLimitOptions(this IServiceCollection services, string policyName, string sectionName) =>
        services.AddOptions<IpRateLimitOptions>(policyName)
            .BindConfiguration(sectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

    private static RateLimitPartition<string> LimitByIp(HttpContext httpContext, string policyName) =>
        RateLimitPartition.GetFixedWindowLimiter(
            GetClientKey(httpContext.Connection.RemoteIpAddress),
            _ =>
            {
                var options = httpContext.RequestServices
                    .GetRequiredService<IOptionsMonitor<IpRateLimitOptions>>().Get(policyName);

                return new FixedWindowRateLimiterOptions
                {
                    PermitLimit = options.PermitLimit,
                    Window = TimeSpan.FromSeconds(options.WindowSeconds),
                    QueueLimit = 0,
                };
            });

    // The address comes from the connection, never from X-Forwarded-For, which any client can forge.
    private static string GetClientKey(IPAddress? address)
    {
        if (address is null)
        {
            return UnknownClient;
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        // One IPv6 client usually controls a whole /64 network, so limit the network, not the address.
        return address.AddressFamily == AddressFamily.InterNetworkV6
            ? Convert.ToHexString(address.GetAddressBytes(), 0, IPv6NetworkPrefixBytes)
            : address.ToString();
    }
}
