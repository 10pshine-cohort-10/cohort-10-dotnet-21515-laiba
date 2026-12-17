using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Serilog.Core;
using Serilog.Events;
using TaskManagement.Infrastructure.Persistence;

namespace TaskManagement.UnitTests.Api.Integration;

public class StartupFailureTests
{
    [Fact]
    public void Startup_SeedingFails_LogsFatalErrorThenDisposesLogSinks()
    {
        using var factory = new FailingSeedApiFactory();

        var act = () => factory.CreateClient();

        act.Should().Throw<Exception>();
        factory.Sink.FatalLoggedBeforeDispose.Should().BeTrue();
        factory.Sink.Disposed.Should().BeTrue();
    }

    [Fact]
    public void Startup_HostFailsToStart_LogsFatalErrorThenDisposesLogSinks()
    {
        using var factory = new InvalidRateLimitApiFactory();

        var act = () => factory.CreateClient();

        act.Should().Throw<Exception>();
        factory.Sink.FatalLoggedBeforeDispose.Should().BeTrue();
        factory.Sink.Disposed.Should().BeTrue();
    }

    private sealed class FailingSeedApiFactory : ApiFactory
    {
        public RecordingSink Sink { get; } = new();

        protected override void ConfigureTestServices(IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);

            services.AddSingleton<ILogEventSink>(_ => Sink);

            // A database without any tables, as when migrations have not been applied.
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options => options.UseSqlite("DataSource=:memory:"));
        }
    }

    private sealed class InvalidRateLimitApiFactory : ApiFactory
    {
        public RecordingSink Sink { get; } = new();

        protected override int LoginPermitLimit => 0;

        protected override void ConfigureTestServices(IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);

            services.AddSingleton<ILogEventSink>(_ => Sink);
        }
    }

    private sealed class RecordingSink : ILogEventSink, IDisposable
    {
        public bool FatalLoggedBeforeDispose { get; private set; }

        public bool Disposed { get; private set; }

        public void Emit(LogEvent logEvent)
        {
            ArgumentNullException.ThrowIfNull(logEvent);

            if (logEvent.Level == LogEventLevel.Fatal && !Disposed)
            {
                FatalLoggedBeforeDispose = true;
            }
        }

        public void Dispose() => Disposed = true;
    }
}
