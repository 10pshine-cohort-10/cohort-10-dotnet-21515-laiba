using Serilog;
using TaskManagement.Api.Constants;
using TaskManagement.Api.Extensions;
using TaskManagement.Api.OpenApi;
using TaskManagement.Application;
using TaskManagement.Infrastructure;
using TaskManagement.Infrastructure.Storage;

var builder = WebApplication.CreateBuilder(args);

// Logger is created per host from configuration and kept out of the static Log.Logger, so each (test) host
// owns its instance and disposing one host never closes the logger of another.
builder.Services.AddSerilog((services, configuration) => configuration
    .ReadFrom.Configuration(services.GetRequiredService<IConfiguration>())
    .ReadFrom.Services(services), preserveStaticLogger: true);

builder.Services.AddControllers()
    .AddEnumsAsStrings();
builder.Services.AddErrorHandling();
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
    options.AddOperationTransformer<BearerSecurityRequirementTransformer>();
});

builder.Services.AddApplication();
builder.Services.AddInfrastructure();

// Uploaded files go in a folder relative to the API's content root, not the process's working directory.
builder.Services.PostConfigure<LocalFileStorageOptions>(options =>
{
    if (!string.IsNullOrWhiteSpace(options.RootPath))
    {
        options.RootPath = Path.Combine(builder.Environment.ContentRootPath, options.RootPath);
    }
});
builder.Services.AddAdminSeedOptions();
builder.Services.AddJwtAuthentication();
builder.Services.AddAuthorizationPolicies();
builder.Services.AddAuthRateLimiting();
builder.Services.AddFrontendCors();

// Disposed on every exit path, including failed seeding, so the asynchronous log sinks are flushed.
await using var app = builder.Build();

// Request logging goes first so it records the final status code written by the exception handler.
app.UseSerilogRequestLogging();
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.UseHttpsRedirection();

// Before rate limiting and authentication, so preflight requests are answered without a token and
// rejected requests (401, 429) still carry the CORS headers the browser needs to read them.
app.UseCors(CorsPolicies.Frontend);
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapGet(ApiRoutes.Health, () => Results.Ok(new { status = "Healthy" }))
    .AllowAnonymous();

try
{
    await app.SeedIdentityAsync();

    // Not RunAsync: it disposes the app, and with it the loggers, before the catch block can log a failure.
    await app.StartAsync();
    await app.WaitForShutdownAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    app.Logger.LogCritical(ex, "Application terminated unexpectedly");
    throw;
}
