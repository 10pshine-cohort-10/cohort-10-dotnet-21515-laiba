using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Mail;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using TaskManagement.Application.Interfaces;
using TaskManagement.Domain.Constants;
using TaskManagement.Infrastructure.Email;
using TaskManagement.Infrastructure.Identity;
using TaskManagement.Infrastructure.Persistence;
using TaskManagement.Infrastructure.Persistence.Repositories;
using TaskManagement.Infrastructure.Storage;

namespace TaskManagement.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "DefaultConnection";

    private const string InvalidFrontendBaseUrlMessage =
        "AccountEmails:FrontendBaseUrl must be an absolute http or https URL, such as https://tasks.example.com. "
        + "It may only be empty while Smtp:Host is empty, so no email is sent.";

    private const string InvalidTokenLifetimeMessage =
        "AccountEmails:TokenLifetimeMinutes must be between 5 and 1440.";

    private const string InvalidSmtpMessage =
        "Smtp settings are incomplete: set SenderEmail, a Port between 1 and 65535, and keep EnableSsl on unless "
        + "Host is a mail catcher on this machine (localhost).";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddDbContext<AppDbContext>((serviceProvider, options) =>
        {
            var connectionString = serviceProvider.GetRequiredService<IConfiguration>()
                .GetConnectionString(ConnectionStringName);

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    $"Connection string '{ConnectionStringName}' is not configured. Set it with dotnet user-secrets.");
            }

            options.UseSqlServer(connectionString);
        });

        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;

                // The email is also the username, so allow the symbols that are valid in an email address.
                options.User.AllowedUserNameCharacters += "!#$%&'*/=?^`{|}~";

                options.Password.RequiredLength = UserConstraints.PasswordMinLength;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;

                // Account lockout is out of scope for Phase 2A.
                options.Lockout.AllowedForNewUsers = false;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AppDbContext>()

            // Password reset and email change tokens: protected with Data Protection, bound to the user's
            // security stamp (so each works once) and limited to AccountEmailOptions.TokenLifetimeMinutes.
            .AddDefaultTokenProviders();

        services.AddDataProtection();
        // Links in emails need the front-end's address, so it is required once Smtp:Host turns email on. With
        // email off the API must still start without it; a value that is set must still be a valid address.
        services.AddOptions<AccountEmailOptions>()
            .BindConfiguration(AccountEmailOptions.SectionName)
            .Validate(HasValidTokenLifetime, InvalidTokenLifetimeMessage)
            .Validate<IOptions<SmtpOptions>>(
                (emails, smtp) => IsHttpUrl(emails.FrontendBaseUrl)
                    || (!smtp.Value.IsConfigured && string.IsNullOrWhiteSpace(emails.FrontendBaseUrl)),
                InvalidFrontendBaseUrlMessage)
            .ValidateOnStart();
        services.AddOptions<DataProtectionTokenProviderOptions>()
            .Configure<IOptions<AccountEmailOptions>>((tokens, emails) =>
                tokens.TokenLifespan = TimeSpan.FromMinutes(emails.Value.TokenLifetimeMinutes));

        services.AddOptions<SmtpOptions>()
            .BindConfiguration(SmtpOptions.SectionName)
            .Validate(IsValidSmtp, InvalidSmtpMessage)
            .ValidateOnStart();
        services.AddSingleton<IEmailSender, SmtpEmailSender>();
        services.AddSingleton<EmailQueue>();
        services.AddSingleton<IEmailQueue>(provider => provider.GetRequiredService<EmailQueue>());
        services.AddHostedService<EmailDispatcher>();
        services.AddSingleton<IAccountEmailSender, AccountEmailSender>();

        services.AddOptions<LocalFileStorageOptions>()
            .BindConfiguration(LocalFileStorageOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IFileStorage, LocalFileStorage>();

        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IIdentityService, IdentityService>();
        services.AddScoped<ITaskRepository, TaskRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddScoped<IdentitySeeder>();

        return services;
    }

    // Checks only the [Range] on TokenLifetimeMinutes: whether FrontendBaseUrl is required depends on SmtpOptions.
    private static bool HasValidTokenLifetime(AccountEmailOptions options) =>
        Validator.TryValidateProperty(
            options.TokenLifetimeMinutes,
            new ValidationContext(options) { MemberName = nameof(AccountEmailOptions.TokenLifetimeMinutes) },
            validationResults: null);

    private static bool IsHttpUrl(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    // Empty Host means email is off; otherwise the rest must be usable, and TLS is required off this machine.
    private static bool IsValidSmtp(SmtpOptions options) =>
        !options.IsConfigured
        || (options.Port is > 0 and <= 65535
            && MailAddressIsValid(options.SenderEmail)
            && (options.EnableSsl || IsLocalHost(options.Host)));

    private static bool MailAddressIsValid(string value) =>
        MailAddress.TryCreate(value, out _);

    private static bool IsLocalHost(string host) =>
        string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
        || (IPAddress.TryParse(host, out var address) && IPAddress.IsLoopback(address));
}
