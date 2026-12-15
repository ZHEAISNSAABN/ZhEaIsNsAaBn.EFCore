// ReSharper disable once CheckNamespace
namespace Microsoft.EntityFrameworkCore;

/// <summary>Errors raised by EF Core itself rather than by SQL Server. Type: <c>DatabaseError</c>.</summary>
public static class EfExceptions
{
    private const string DatabaseError = nameof( DatabaseError );


    /// <summary>The row changed (or was deleted) since it was read, so the save was rejected.</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs, e.g. the entity names involved.</param>
    /// <returns>The <c>ConcurrencyException</c> error (severity Medium).</returns>
    public static Error ConcurrencyException( DbUpdateConcurrencyException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( ConcurrencyException ), DatabaseError, "The changes couldn't be saved due to modifications by another user; please refresh and retry", Severity.Medium, exception,
                additionalData );

    /// <summary>A table couldn't be truncated.</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>CouldNotTruncate</c> error (severity Medium).</returns>
    public static Error CouldNotTruncate( DbUpdateConcurrencyException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( CouldNotTruncate ), DatabaseError, "The table couldn't be truncated.", Severity.Medium, exception,
                additionalData );

    /// <summary>The changes couldn't be saved to the database.</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>UpdateException</c> error (severity Medium).</returns>
    public static Error UpdateException( DbUpdateConcurrencyException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( UpdateException ), DatabaseError, "The changes couldn't be saved to the database.",
                Severity.Medium, exception, additionalData );

    /// <summary>A transaction was started while another one is still open on the same context.</summary>
    /// <returns>The <c>TransactionAlreadyStarted</c> error (severity Medium).</returns>
    public static Error TransactionAlreadyStarted()
        => new( nameof( TransactionAlreadyStarted ), DatabaseError, "A transaction is already open.", Severity.Medium );

    /// <summary>Commit or rollback was called with no open transaction.</summary>
    /// <returns>The <c>NoActiveTransaction</c> error (severity Medium).</returns>
    public static Error NoActiveTransaction()
        => new( nameof( NoActiveTransaction ), DatabaseError, "There is no open transaction.", Severity.Medium );

    /// <summary>Some values didn't meet the rules required for saving.</summary>
    /// <param name="exception">The exception, kept for logs.</param>
    /// <param name="additionalData">Extra values for logs.</param>
    /// <returns>The <c>ValidationException</c> error (severity Medium).</returns>
    public static Error ValidationException( DbUpdateConcurrencyException exception, IReadOnlyDictionary<string, object>? additionalData = null )
        => new( nameof( ValidationException ), DatabaseError, "The changes couldn't be saved because some data didn't meet the required rules.", Severity.Medium, exception, additionalData );
}
