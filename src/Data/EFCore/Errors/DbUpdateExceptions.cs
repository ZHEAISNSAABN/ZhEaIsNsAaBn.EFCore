// ReSharper disable once CheckNamespace
namespace Microsoft.EntityFrameworkCore;

/// <summary>Errors for a failed <c>SaveChanges</c> (<see cref="DbUpdateException"/>), by SQL Server error number. Type: <c>DatabaseError</c>.</summary>
public static class DbUpdateExceptions
{
    private const string DatabaseError = nameof( DatabaseError );


    /// <summary>A row with the same unique value already exists (SQL 2627, 2601).</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>UniqueConstraintViolation</c> error (severity High).</returns>
    public static Error UniqueConstraintViolation( DbUpdateException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( UniqueConstraintViolation ), DatabaseError, "A record with this value already exists.",
                Severity.High, exception, additionalData );

    /// <summary>A foreign key or check constraint blocks the change (SQL 547).</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>ConstraintViolation</c> error (severity High).</returns>
    public static Error ConstraintViolation( DbUpdateException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( ConstraintViolation ), DatabaseError, "Cannot perform this operation due to a constraint violation.", Severity.High, exception, additionalData );

    /// <summary>A required column got <c>NULL</c> (SQL 515).</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>RequiredFieldMissing</c> error (severity Medium).</returns>
    public static Error RequiredFieldMissing( DbUpdateException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( RequiredFieldMissing ), DatabaseError, "A required field is missing.", Severity.Medium, exception,
                additionalData );

    /// <summary>A value is longer than its column (SQL 8152).</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>DataTooLong</c> error (severity Medium).</returns>
    public static Error DataTooLong( DbUpdateException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( DataTooLong ), DatabaseError, "The provided value is too long for the field.",
                Severity.Medium, exception, additionalData );

    /// <summary>A number is out of range for its column (SQL 8115).</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>NumericOverflow</c> error (severity Medium).</returns>
    public static Error NumericOverflow( DbUpdateException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( NumericOverflow ), DatabaseError, "The numeric value is out of range.", Severity.Medium,
                exception, additionalData );

    /// <summary>A value can't be converted to the column type (SQL 245, 241, 242).</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>InvalidDataType</c> error (severity Medium).</returns>
    public static Error InvalidDataType( DbUpdateException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( InvalidDataType ), DatabaseError, "Invalid data type for the field.", Severity.Medium,
                exception, additionalData );

    /// <summary>The transaction was chosen as a deadlock victim (SQL 1205). Safe to retry.</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>Deadlock</c> error (severity High).</returns>
    public static Error Deadlock( DbUpdateException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( Deadlock ), DatabaseError, "A deadlock occurred. Please try again.", Severity.High,
                exception, additionalData );

    /// <summary>The command timed out (SQL -2). Safe to retry.</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>Timeout</c> error (severity High).</returns>
    public static Error Timeout( DbUpdateException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( Timeout ), DatabaseError, "The operation timed out. Please try again.",
                Severity.High, exception, additionalData );

    /// <summary>Any other save failure.</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>UnexpectedError</c> error (severity Unknown).</returns>
    public static Error UnexpectedError( DbUpdateException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( UnexpectedError ), DatabaseError, "An unexpected error occurred.", Severity.Unknown, exception,
                additionalData );
}
