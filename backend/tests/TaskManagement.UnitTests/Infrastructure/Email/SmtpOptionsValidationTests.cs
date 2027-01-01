using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TaskManagement.Application.DTOs.Email;
using TaskManagement.Application.Interfaces;
using TaskManagement.Infrastructure;
using TaskManagement.Infrastructure.Email;

namespace TaskManagement.UnitTests.Infrastructure.Email;

public class SmtpOptionsValidationTests
{
    [Fact]
    public void Options_NoHost_AreValidSoTheApiStartsWithoutEmail()
    {
        var options = Resolve([]);

        options.IsConfigured.Should().BeFalse();
    }

    [Fact]
    public void Options_RemoteHostWithoutTls_FailValidation()
    {
        var act = () => Resolve(new()
        {
            ["Smtp:Host"] = "smtp.example.com",
            ["Smtp:SenderEmail"] = "noreply@example.com",
            ["Smtp:EnableSsl"] = "false",
        });

        act.Should().Throw<OptionsValidationException>();
    }

    [Fact]
    public void Options_LocalMailCatcherWithoutTls_AreValid()
    {
        var options = Resolve(new()
        {
            ["Smtp:Host"] = "localhost",
            ["Smtp:Port"] = "2525",
            ["Smtp:SenderEmail"] = "noreply@example.com",
            ["Smtp:EnableSsl"] = "false",
        });

        options.IsConfigured.Should().BeTrue();
    }

    [Fact]
    public void Options_HostWithoutSenderEmail_FailValidation()
    {
        var act = () => Resolve(new() { ["Smtp:Host"] = "smtp.example.com" });

        act.Should().Throw<OptionsValidationException>();
    }

    [Fact]
    public async Task SendAsync_NotConfigured_ThrowsInvalidOperationException()
    {
        using var provider = BuildProvider([]);
        var sender = provider.GetRequiredService<IEmailSender>();

        var act = () => sender.SendAsync(new EmailMessage("a@example.com", "s", "h", "t"), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    private static SmtpOptions Resolve(Dictionary<string, string?> settings)
    {
        using var provider = BuildProvider(settings);
        return provider.GetRequiredService<IOptions<SmtpOptions>>().Value;
    }

    private static ServiceProvider BuildProvider(Dictionary<string, string?> settings)
    {
        settings["AccountEmails:FrontendBaseUrl"] = "https://tasks.example.com";
        settings["FileStorage:RootPath"] = Path.GetTempPath();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(settings).Build());
        services.AddInfrastructure();
        return services.BuildServiceProvider();
    }
}
