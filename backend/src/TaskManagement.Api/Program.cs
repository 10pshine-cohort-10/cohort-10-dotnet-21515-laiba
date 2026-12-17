using Serilog;
using TaskManagement.Api.Constants;
using TaskManagement.Api.Extensions;
using TaskManagement.Api.OpenApi;
using TaskManagement.Application;
using TaskManagement.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Logger is created per host from configuration, so each (test) host gets its own instance.
builder.Services.AddSerilog((services, configuration) => configuration
    .ReadFrom.Configuration(services.GetRequiredService<IConfiguration>())
    .ReadFrom.Services(services));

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
builder.Services.AddAdminSeedOptions();
builder.Services.AddJwtAuthentication();
builder.Services.AddAuthorizationPolicies();

var app = builder.Build();

// Request logging goes first so it records the final status code written by the exception handler.
app.UseSerilogRequestLogging();
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapGet(ApiRoutes.Health, () => Results.Ok(new { status = "Healthy" }))
    .AllowAnonymous();

try
{
    await app.SeedIdentityAsync();
    await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    app.Logger.LogCritical(ex, "Application terminated unexpectedly");
    throw;
}
