using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using TaskManagement.Api.Constants;
using TaskManagement.Application.Constants;
using TaskManagement.Application.Interfaces;
using TaskManagement.Domain.Constants;
using TaskManagement.Infrastructure.Identity;

namespace TaskManagement.Api.Extensions;

/// <summary>
/// Registers JWT bearer authentication and the authorization policies.
/// </summary>
public static class AuthenticationExtensions
{
    private const string AuthLoggerCategory = "TaskManagement.Api.Authentication";
    private const string SessionEndedMessage = "The session has ended.";

    /// <summary>
    /// Binds and validates <see cref="JwtOptions"/> and configures JWT bearer token validation.
    /// </summary>
    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddOptions<JwtOptions>()
            .BindConfiguration(JwtOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
            {
                var jwt = jwtOptions.Value;

                // Keep claim names exactly as issued ("sub", "role") instead of mapping them to long URIs.
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = jwt.CreateSigningKey(),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    ClockSkew = TimeSpan.Zero,
                    NameClaimType = AppClaimTypes.UserId,
                    RoleClaimType = AppClaimTypes.Role,
                };
                bearer.Events = new JwtBearerEvents
                {
                    // The signature only proves who issued the token. Also require that the account still
                    // exists and that its role, password and email have not changed since: changing any of
                    // them ends every earlier session, so a demoted Admin loses Admin access at once.
                    OnTokenValidated = async context =>
                    {
                        var principal = context.Principal;
                        var stamp = principal?.FindFirst(AppClaimTypes.SessionStamp)?.Value;
                        var isCurrent = stamp is not null
                            && Guid.TryParse(principal!.FindFirst(AppClaimTypes.UserId)?.Value, out var userId)
                            && await context.HttpContext.RequestServices.GetRequiredService<IIdentityService>()
                                .IsSessionValidAsync(userId, stamp, context.HttpContext.RequestAborted);

                        if (!isCurrent)
                        {
                            CreateLogger(context.HttpContext).LogInformation(
                                "Rejected a token whose session has ended for {Path}",
                                context.Request.Path);
                            context.Fail(SessionEndedMessage);
                        }
                    },
                    OnChallenge = context =>
                    {
                        CreateLogger(context.HttpContext).LogWarning(
                            "Unauthenticated request to {Path} rejected",
                            context.Request.Path);
                        return Task.CompletedTask;
                    },
                    OnForbidden = context =>
                    {
                        CreateLogger(context.HttpContext).LogWarning(
                            "User {UserId} was forbidden from {Path}",
                            context.HttpContext.User.FindFirst(AppClaimTypes.UserId)?.Value,
                            context.Request.Path);
                        return Task.CompletedTask;
                    },
                };
            });

        return services;
    }

    /// <summary>
    /// Requires authentication for every endpoint by default and registers the role-based policies.
    /// </summary>
    public static IServiceCollection AddAuthorizationPolicies(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build())
            .AddPolicy(AuthorizationPolicies.AdminOnly, policy => policy.RequireRole(Roles.Admin));

        return services;
    }

    private static ILogger CreateLogger(HttpContext httpContext) =>
        httpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(AuthLoggerCategory);
}
