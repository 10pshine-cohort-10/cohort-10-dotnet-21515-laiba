using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using TaskManagement.Api.Constants;
using TaskManagement.Api.Cors;

namespace TaskManagement.Api.Extensions;

/// <summary>
/// Registers the CORS policy for the front-end.
/// </summary>
public static class CorsExtensions
{
    private const string InvalidOriginsMessage =
        "Cors:AllowedOrigins must contain only exact http or https origins (scheme, host and optional port), "
        + "without wildcards, user names, paths or a trailing slash.";

    /// <summary>
    /// Binds and validates <see cref="FrontendCorsOptions"/> and adds a policy that allows only the configured
    /// origins, the methods and headers the API uses, and no credentials (the API uses bearer tokens, not cookies).
    /// </summary>
    public static IServiceCollection AddFrontendCors(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddOptions<FrontendCorsOptions>()
            .BindConfiguration(FrontendCorsOptions.SectionName)
            .Validate(options => options.AllowedOrigins.All(IsExactOrigin), InvalidOriginsMessage)
            .ValidateOnStart();

        services.AddCors();
        services.AddOptions<CorsOptions>()
            .Configure<IOptions<FrontendCorsOptions>>((cors, frontend) =>
                cors.AddPolicy(CorsPolicies.Frontend, policy => policy
                    .WithOrigins(frontend.Value.AllowedOrigins)
                    .WithMethods(
                        HttpMethods.Get,
                        HttpMethods.Post,
                        HttpMethods.Put,
                        HttpMethods.Patch,
                        HttpMethods.Delete)
                    .WithHeaders(HeaderNames.Authorization, HeaderNames.ContentType)

                    // Lets the front-end read how long to wait after a 429 from the login or register limit.
                    .WithExposedHeaders(HeaderNames.RetryAfter)));

        return services;
    }

    // An origin is compared as an exact string, so anything but "scheme://host[:port]" would never match.
    // GetLeftPart keeps any "user:password@" part, so that is rejected on its own: a browser never sends one.
    private static bool IsExactOrigin(string? origin) =>
        Uri.TryCreate(origin, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
        && uri.UserInfo.Length == 0
        && string.Equals(origin, uri.GetLeftPart(UriPartial.Authority), StringComparison.OrdinalIgnoreCase);
}
