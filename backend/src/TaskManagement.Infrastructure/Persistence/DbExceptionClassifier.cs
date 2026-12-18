using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace TaskManagement.Infrastructure.Persistence;

/// <summary>
/// Classifies database exceptions raised by SQL Server.
/// </summary>
internal static class DbExceptionClassifier
{
    // SQL Server error numbers for "duplicate key in unique index" and "violation of unique constraint".
    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;

    public static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return exception.InnerException is SqlException { Number: UniqueIndexViolation or UniqueConstraintViolation };
    }
}
