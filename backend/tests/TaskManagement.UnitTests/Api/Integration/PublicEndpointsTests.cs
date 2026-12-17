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
}
