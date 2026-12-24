using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;

namespace TaskManagement.UnitTests.Api.Integration;

public class PublicEndpointsTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public PublicEndpointsTests(ApiFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);

        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Health_NoToken_Returns200()
    {
        var response = await _client.GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task OpenApiDocument_NoTokenInDevelopment_DocumentsBearerSchemeOnProtectedEndpointsOnly()
    {
        var response = await _client.GetAsync("/openapi/v1.json");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var document = await response.Content.ReadFromJsonAsync<JsonElement>();
        var paths = document.GetProperty("paths");

        document.GetProperty("components").GetProperty("securitySchemes").TryGetProperty("Bearer", out _)
            .Should().BeTrue();
        paths.GetProperty("/api/users").GetProperty("get").TryGetProperty("security", out _).Should().BeTrue();
        paths.GetProperty("/api/users/me").GetProperty("get").TryGetProperty("security", out _).Should().BeTrue();
        paths.GetProperty("/api/auth/login").GetProperty("post").TryGetProperty("security", out _).Should().BeFalse();
        paths.GetProperty("/api/auth/register").GetProperty("post").TryGetProperty("security", out _).Should().BeFalse();
    }

    [Fact]
    public async Task OpenApiDocument_TaskEndpoints_AreProtectedAndDocumentEnumsAsNames()
    {
        var document = await _client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        var paths = document.GetProperty("paths");
        var schemas = document.GetProperty("components").GetProperty("schemas");

        foreach (var (path, method) in new[]
        {
            ("/api/tasks", "get"), ("/api/tasks", "post"), ("/api/tasks/{id}", "get"), ("/api/tasks/{id}", "put"),
            ("/api/tasks/{id}", "delete"), ("/api/tasks/{id}/status", "patch"), ("/api/categories", "get"),
        })
        {
            paths.GetProperty(path).GetProperty(method).TryGetProperty("security", out _)
                .Should().BeTrue(because: $"{method.ToUpperInvariant()} {path} requires a token");
        }

        schemas.GetProperty("TaskItemStatus").GetProperty("enum").EnumerateArray().Select(v => v.GetString())
            .Should().Equal("Pending", "InProgress", "Completed");
        schemas.GetProperty("TaskPriority").GetProperty("enum").EnumerateArray().Select(v => v.GetString())
            .Should().Equal("Low", "Medium", "High");
    }
}
