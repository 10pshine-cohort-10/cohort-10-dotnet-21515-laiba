using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Moq;
using TaskManagement.Api.Middleware;
using TaskManagement.Application.DTOs.Common;
using TaskManagement.Application.Interfaces;

namespace TaskManagement.UnitTests.Api.Integration;

public class ExceptionHandlingTests : IClassFixture<ExceptionHandlingTests.ProductionApiFactory>
{
    private const string SensitiveMessage = "Cannot open database 'TaskManagementDb' requested by the login";

    private readonly ProductionApiFactory _factory;

    public ExceptionHandlingTests(ProductionApiFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);

        _factory = factory;
    }

    [Fact]
    public async Task UnexpectedException_OutsideDevelopment_Returns500ProblemDetailsWithoutInternalDetails()
    {
        var token = await _factory.LoginAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword);

        var response = await _factory.CreateClientWithToken(token).GetAsync("/api/users");

        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        (response.Content.Headers.ContentType?.MediaType).Should().Be("application/problem+json");

        var raw = await response.Content.ReadAsStringAsync();
        raw.Should().NotContain(SensitiveMessage).And.NotContain(nameof(InvalidOperationException));

        var problem = JsonSerializer.Deserialize<JsonElement>(raw);
        problem.GetProperty("status").GetInt32().Should().Be(500);
        problem.GetProperty("detail").GetString().Should().Be(GlobalExceptionHandler.GenericErrorDetail);
        problem.GetProperty("traceId").GetString().Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task OpenApiDocument_OutsideDevelopment_IsNotMapped()
    {
        var response = await _factory.CreateClient().GetAsync("/openapi/v1.json");

        response.StatusCode.Should().BeOneOf(HttpStatusCode.NotFound, HttpStatusCode.Unauthorized);
    }

    /// <summary>
    /// Production environment with a user service that fails unexpectedly.
    /// </summary>
    public sealed class ProductionApiFactory : ApiFactory
    {
        protected override string EnvironmentName => Environments.Production;

        protected override void ConfigureTestServices(IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);

            var failingService = new Mock<IUserService>();
            failingService
                .Setup(s => s.GetUsersAsync(It.IsAny<PaginationQuery>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException(SensitiveMessage));

            services.RemoveAll<IUserService>();
            services.AddSingleton(failingService.Object);
        }
    }
}
