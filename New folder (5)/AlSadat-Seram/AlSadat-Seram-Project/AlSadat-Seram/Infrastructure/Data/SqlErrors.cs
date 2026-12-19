using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Data;

/// <summary>What SQL Server refused, for services that answer it with their own message.</summary>
internal static class SqlErrors
{
    private const int ConstraintViolation = 547;
    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;

    /// <summary>True when another row still points at the deleted one (no cascades, D21).</summary>
    /// <param name="exception">The failed save.</param>
    public static bool IsForeignKeyViolation(DbUpdateException exception)
        => exception.InnerException is SqlException { Number: ConstraintViolation };

    /// <summary>True when the save repeats a value that must be unique.</summary>
    /// <param name="exception">The failed save.</param>
    public static bool IsUniqueViolation(DbUpdateException exception)
        => exception.InnerException is SqlException { Number: UniqueIndexViolation or UniqueConstraintViolation };
}
