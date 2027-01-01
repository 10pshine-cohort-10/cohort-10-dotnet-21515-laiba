using System.Text.Json;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TaskManagement.Api.Extensions;
using TaskManagement.Api.Middleware;
using TaskManagement.Application.Constants;
using TaskManagement.Application.Exceptions;

namespace TaskManagement.UnitTests.Api.Middleware;

public class GlobalExceptionHandlerTests
{
    private const string TraceId = "trace-123";
    private const string SensitiveMessage = "Login failed for user 'sa' on server db-01";

    public static TheoryData<Exception, int> MappedExceptions => new()
    {
        { new ValidationException([new ValidationFailure("Email", "Email is required.")]), StatusCodes.Status400BadRequest },
        { new InvalidCredentialsException(), StatusCodes.Status401Unauthorized },
        { new ForbiddenException(ErrorMessages.AdminOnly), StatusCodes.Status403Forbidden },
        { new NotFoundException("User 'x' was not found."), StatusCodes.Status404NotFound },
        { new ConflictException(ErrorMessages.DuplicateEmail), StatusCodes.Status409Conflict },
        { new ServiceUnavailableException(ErrorMessages.EmailNotQueued), StatusCodes.Status503ServiceUnavailable },
        { new InvalidOperationException(SensitiveMessage), StatusCodes.Status500InternalServerError },
    };

    [Theory]
    [MemberData(nameof(MappedExceptions))]
    public async Task TryHandleAsync_Exception_WritesProblemDetailsWithStatusAndTraceId(Exception exception, int expectedStatus)
    {
        ArgumentNullException.ThrowIfNull(exception);

        var (handled, context, body) = await HandleAsync(exception, Environments.Production);

        handled.Should().BeTrue();
        context.Response.StatusCode.Should().Be(expectedStatus);
        context.Response.ContentType.Should().Be("application/problem+json");
        body.GetProperty("status").GetInt32().Should().Be(expectedStatus);
        body.GetProperty("title").GetString().Should().NotBeNullOrEmpty();
        body.GetProperty(ProblemDetailsExtensions.TraceIdKey).GetString().Should().Be(TraceId);
    }

    [Theory]
    [MemberData(nameof(MappedExceptions))]
    public async Task TryHandleAsync_ClientAcceptsOnlyHtml_WritesSameBodyAsForJson(Exception exception, int expectedStatus)
    {
        ArgumentNullException.ThrowIfNull(exception);

        var (_, _, jsonBody) = await HandleAsync(exception, Environments.Production);
        var (handled, context, body) = await HandleAsync(exception, Environments.Production, accept: "text/html");

        handled.Should().BeTrue();
        context.Response.StatusCode.Should().Be(expectedStatus);
        context.Response.ContentType.Should().Be("application/problem+json");
        JsonElement.DeepEquals(body, jsonBody).Should().BeTrue();
    }

    [Fact]
    public async Task TryHandleAsync_UnexpectedExceptionOutsideDevelopment_HidesInternalDetails()
    {
        var (_, _, body) = await HandleAsync(new InvalidOperationException(SensitiveMessage), Environments.Production);

        body.GetProperty("detail").GetString().Should().Be(GlobalExceptionHandler.GenericErrorDetail);
        body.GetRawText().Should().NotContain(SensitiveMessage)
            .And.NotContain(nameof(InvalidOperationException))
            .And.NotContain("stackTrace", because: "stack traces must never reach the client");
    }

    [Fact]
    public async Task TryHandleAsync_UnexpectedExceptionInDevelopment_IncludesExceptionMessage()
    {
        var (_, _, body) = await HandleAsync(new InvalidOperationException(SensitiveMessage), Environments.Development);

        body.GetProperty("detail").GetString().Should().Be(SensitiveMessage);
    }

    [Fact]
    public async Task TryHandleAsync_ValidationException_ListsErrorsByField()
    {
        var exception = new ValidationException([new ValidationFailure("Email", "Email is required.")]);

        var (_, _, body) = await HandleAsync(exception, Environments.Production);

        body.GetProperty("errors").GetProperty("Email")[0].GetString().Should().Be("Email is required.");
    }

    private static async Task<(bool Handled, HttpContext Context, JsonElement Body)> HandleAsync(
        Exception exception,
        string environmentName,
        string accept = "application/json")
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddErrorHandling();
        var provider = services.BuildServiceProvider();

        var environment = new Mock<IHostEnvironment>();
        environment.SetupGet(e => e.EnvironmentName).Returns(environmentName);

        var context = new DefaultHttpContext
        {
            RequestServices = provider,
            TraceIdentifier = TraceId,
        };
        context.Request.Headers.Accept = accept;
        context.Response.Body = new MemoryStream();

        var sut = new GlobalExceptionHandler(
            provider.GetRequiredService<IProblemDetailsService>(),
            environment.Object,
            NullLogger<GlobalExceptionHandler>.Instance);

        var handled = await sut.TryHandleAsync(context, exception, CancellationToken.None);

        context.Response.Body.Position = 0;
        var body = (await JsonDocument.ParseAsync(context.Response.Body)).RootElement;
        return (handled, context, body);
    }
}
