using System.Text.Json.Serialization;

namespace TaskManagement.Api.Extensions;

/// <summary>
/// Configures how enums are serialized across the API.
/// </summary>
public static class JsonExtensions
{
    /// <summary>
    /// Sends and receives enums (task status/priority) by name, e.g. <c>"InProgress"</c>.
    /// Applied to both the MVC serializer (controllers) and the HTTP JSON options the OpenAPI
    /// document generator reads, so the documented schema matches the actual payloads.
    /// </summary>
    public static IMvcBuilder AddEnumsAsStrings(this IMvcBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        return builder.AddJsonOptions(options =>
            options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
    }
}
