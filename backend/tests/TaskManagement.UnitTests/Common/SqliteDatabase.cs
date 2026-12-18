using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TaskManagement.Infrastructure.Persistence;

namespace TaskManagement.UnitTests.Common;

/// <summary>
/// Helpers for running AppDbContext against an in-memory SQLite database.
/// The connection must stay open for the lifetime of the database.
/// </summary>
internal static class SqliteDatabase
{
    public static SqliteConnection CreateOpenConnection()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options);
        context.Database.EnsureCreated();

        return connection;
    }

    /// <summary>
    /// Replaces the SQL Server registration made by AddInfrastructure with SQLite on the given connection.
    /// </summary>
    public static void ReplaceDbContext(IServiceCollection services, SqliteConnection connection)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(connection);

        services.RemoveAll<DbContextOptions<AppDbContext>>();
        services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connection));
    }
}
