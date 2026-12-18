using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace TaskManagement.Api.OpenApi;

/// <summary>
/// Adds the JWT bearer security scheme to the OpenAPI document.
/// </summary>
internal sealed class BearerSecuritySchemeTransformer : IOpenApiDocumentTransformer
{
    public const string SchemeName = "Bearer";

    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(context);

        document.AddComponent(SchemeName, new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "JWT access token from POST /api/auth/login.",
        });

        return Task.CompletedTask;
    }
}
