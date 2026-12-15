// ReSharper disable once CheckNamespace
namespace Microsoft.EntityFrameworkCore;

/// <summary>Errors for a <see cref="SqlException"/> raised outside <c>SaveChanges</c>, by SQL Server error number. Type: <c>DatabaseError</c>.</summary>
public static class SqlExceptions
{
    private const string DatabaseError = nameof( DatabaseError );


    /// <summary>A custom <c>RAISERROR</c> / <c>THROW</c> (SQL 50000).</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>CustomException</c> error (severity Medium).</returns>
    public static Error CustomException( SqlException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( CustomException ), DatabaseError, "A custom (RAISERROR) error occurred", Severity.Medium, exception,
                additionalData );

    /// <summary>The database login failed (SQL 18456).</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>DataBaseAuthenticationFailed</c> error (severity High).</returns>
    public static Error DataBaseAuthenticationFailed( SqlException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( DataBaseAuthenticationFailed ), DatabaseError, "DataBase User Or Password is incorrect", Severity.High, exception, additionalData );

    /// <summary>The server or database can't be reached (SQL -1, 2, 1225, 4060).</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>DatabaseNotAccessible</c> error (severity High).</returns>
    public static Error DatabaseNotAccessible( SqlException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( DatabaseNotAccessible ), DatabaseError, "Cannot access the database", Severity.High,
                exception, additionalData );

    /// <summary>The transaction was chosen as a deadlock victim (SQL 1205). Safe to retry.</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>DeadlockVictim</c> error (severity Medium).</returns>
    public static Error DeadlockVictim( SqlException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( DeadlockVictim ), DatabaseError, "Resources are accessed in conflicting order on separate transactions, causing a deadlock", Severity.Medium, exception, additionalData );

    /// <summary>A value violates a foreign key (SQL 547).</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>ForeignKey</c> error (severity Medium).</returns>
    public static Error ForeignKey( SqlException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( ForeignKey ), DatabaseError, "Value violates foreign key constraint", Severity.Medium,
                exception, additionalData );

    /// <summary>A value can't be converted, e.g. a date string (SQL 241).</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>InvalidData</c> error (severity High).</returns>
    public static Error InvalidData( SqlException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( InvalidData ), DatabaseError, "Data is invalid (string or number overflow, or datatype conversion, or foreign key constraint)", Severity.High, exception,
                additionalData );

    /// <summary>A number overflows its column type (SQL 8115).</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>InvalidType</c> error (severity Medium).</returns>
    public static Error InvalidType( SqlException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( InvalidType ), DatabaseError, "Number is invalid for column definition", Severity.Medium,
                exception, additionalData );

    /// <summary>The minimum query memory is not available.</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>LowMemoryCondition</c> error (severity Medium).</returns>
    public static Error LowMemoryCondition( SqlException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( LowMemoryCondition ), DatabaseError, "The requested operation was refused because the minimum query memory is not available", Severity.Medium, exception, additionalData );

    /// <summary>A row is larger than the allowed maximum.</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>MaximumSizeOfRow</c> error (severity Medium).</returns>
    public static Error MaximumSizeOfRow( SqlException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( MaximumSizeOfRow ), DatabaseError, "The row is larger than the allowed maximum size",
                Severity.Medium, exception, additionalData );

    /// <summary>A sub-query returned no data.</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>NoDataFound</c> error (severity Medium).</returns>
    public static Error NoDataFound( SqlException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( NoDataFound ), DatabaseError, "No data was found in sub-query", Severity.Medium,
                exception, additionalData );

    /// <summary>A non-null column got <c>NULL</c> (SQL 515).</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>Null</c> error (severity Medium).</returns>
    public static Error Null( SqlException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( Null ), DatabaseError, "Null value not allowed in non-null column", Severity.Medium,
                exception, additionalData );

    /// <summary>SQL Server can't get a lock resource (SQL 1204).</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>OutOfLocks</c> error (severity Medium).</returns>
    public static Error OutOfLocks( SqlException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( OutOfLocks ), DatabaseError, "The SQL Server Database Engine cannot obtain a LOCK resource at this time. Retry when there are fewer active users.",
                Severity.Medium, exception, additionalData );

    /// <summary>Not enough server memory to run the query (SQL 701, 8651).</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>OutOfMemory</c> error (severity Medium).</returns>
    public static Error OutOfMemory( SqlException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( OutOfMemory ), DatabaseError, "There is insufficient system memory to run this query. Run the query again", Severity.Medium, exception, additionalData );

    /// <summary>A row would be larger than the allowed maximum.</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>OutofRange</c> error (severity Medium).</returns>
    public static Error OutofRange( SqlException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( OutofRange ), DatabaseError, "Cannot create a row larger than the allowable maximum.", Severity.Medium, exception, additionalData );

    /// <summary>The request timed out or waited too long for a lock (SQL -2, 8645, 30053, 1222). Safe to retry.</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>RequestTimeout</c> error (severity Medium).</returns>
    public static Error RequestTimeout( SqlException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( RequestTimeout ), DatabaseError, "The server request timed out. Please retry",
                Severity.Medium, exception, additionalData );

    /// <summary>A string is longer than its column (SQL 8152).</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>StringTooLong</c> error (severity Medium).</returns>
    public static Error StringTooLong( SqlException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( StringTooLong ), DatabaseError, "The given text is longer than allowed",
                Severity.Medium, exception, additionalData );

    /// <summary>A sub-query returned more than one row, or a row is too large (SQL 512, 511).</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>TooManyRows</c> error (severity Medium).</returns>
    public static Error TooManyRows( SqlException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( TooManyRows ), DatabaseError, "Too many rows were found in sub-query",
                Severity.Medium, exception, additionalData );

    /// <summary>A duplicate value violates a unique index or primary key (SQL 2627, 2601).</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>UniqueConstraint</c> error (severity Medium).</returns>
    public static Error UniqueConstraint( SqlException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( UniqueConstraint ), DatabaseError, "Duplicate value violates unique (or primary key) constraint", Severity.Medium, exception, additionalData );

    /// <summary>Any other SQL Server error.</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>Unknown</c> error (severity Unknown).</returns>
    public static Error Unknown( SqlException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( Unknown ), DatabaseError, "An unknown database error occurred", Severity.Unknown,
                exception, additionalData );
}
