using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TaskManagement.Infrastructure;
using TaskManagement.Infrastructure.Email;

namespace TaskManagement.UnitTests.Infrastructure.Email;

public class AccountEmailOptionsValidationTests
{
    private const string SmtpHost = "smtp.example.com";
    private const string FrontendBaseUrl = "https://tasks.example.com";

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void StartupValidation_EmailOffAndNoFrontendUrl_PassesSoTheApiStartsWithoutEmail(string? frontendBaseUrl)
    {
        using var provider = BuildProvider(smtpHost: null, frontendBaseUrl);

        var act = () => provider.GetRequiredService<IStartupValidator>().Validate();

        act.Should().NotThrow();
    }

    [Fact]
    public void StartupValidation_EmailOnAndNoFrontendUrl_Fails()
    {
        using var provider = BuildProvider(SmtpHost, frontendBaseUrl: "");

        var act = () => provider.GetRequiredService<IStartupValidator>().Validate();

        act.Should().Throw<OptionsValidationException>()
            .Which.Failures.Should().ContainMatch("*AccountEmails:FrontendBaseUrl*");
    }

    [Theory]
    [InlineData("tasks.example.com")]
    [InlineData("/reset-password")]
    [InlineData("ftp://tasks.example.com")]
    public void Options_EmailOnAndFrontendUrlNotAbsoluteHttp_FailValidation(string frontendBaseUrl)
    {
        ArgumentNullException.ThrowIfNull(frontendBaseUrl);

        var act = () => Resolve(SmtpHost, frontendBaseUrl);

        act.Should().Throw<OptionsValidationException>();
    }

    [Theory]
    [InlineData("tasks.example.com")]
    [InlineData("ftp://tasks.example.com")]
    public void Options_EmailOffButFrontendUrlSetAndInvalid_FailValidation(string frontendBaseUrl)
    {
        ArgumentNullException.ThrowIfNull(frontendBaseUrl);

        var act = () => Resolve(smtpHost: null, frontendBaseUrl);

        act.Should().Throw<OptionsValidationException>();
    }

    [Theory]
    [InlineData(FrontendBaseUrl)]
    [InlineData("http://localhost:5173")]
    public void Options_EmailOnAndAbsoluteHttpFrontendUrl_AreValid(string frontendBaseUrl)
    {
        ArgumentNullException.ThrowIfNull(frontendBaseUrl);

        var options = Resolve(SmtpHost, frontendBaseUrl);

        options.FrontendBaseUrl.Should().Be(frontendBaseUrl);
    }

    [Theory]
    [InlineData("4")]
    [InlineData("1441")]
    public void Options_TokenLifetimeOutsideRange_FailValidation(string minutes)
    {
        ArgumentNullException.ThrowIfNull(minutes);

        var act = () => Resolve(SmtpHost, FrontendBaseUrl, minutes);

        act.Should().Throw<OptionsValidationException>()
            .Which.Failures.Should().ContainMatch("*TokenLifetimeMinutes*");
    }

    private static AccountEmailOptions Resolve(string? smtpHost, string? frontendBaseUrl, string? tokenLifetime = null)
    {
        using var provider = BuildProvider(smtpHost, frontendBaseUrl, tokenLifetime);
        return provider.GetRequiredService<IOptions<AccountEmailOptions>>().Value;
    }

    private static ServiceProvider BuildProvider(
        string? smtpHost,
        string? frontendBaseUrl,
        string? tokenLifetime = null)
    {
        var settings = new Dictionary<string, string?>
        {
            ["Smtp:Host"] = smtpHost,
            ["Smtp:SenderEmail"] = smtpHost is null ? null : "noreply@example.com",
            ["AccountEmails:FrontendBaseUrl"] = frontendBaseUrl,
            ["AccountEmails:TokenLifetimeMinutes"] = tokenLifetime,
            ["FileStorage:RootPath"] = Path.GetTempPath(),
        };

        // Leave unset keys out: a key present with a null value would bind TokenLifetimeMinutes to 0.
        var configured = settings.Where(setting => setting.Value is not null);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(configured).Build());
        services.AddInfrastructure();
        return services.BuildServiceProvider();
    }
}
