namespace ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers.EFCore;

/// <summary>
/// Handles EF Core save failures with the same <see cref="Error"/> <c>dbContext.SaveChangesSafe[Async]()</c> returns, so the status is the same too (defaults:
/// unique / concurrency 409, other <c>DatabaseError</c> 500):
/// <list type="bullet">
/// <item><see cref="DbUpdateConcurrencyException"/> -> Core's <c>Classify()</c> (<c>ConcurrencyException</c>).</item>
/// <item><see cref="DbUpdateException"/> -> the failing context's <c>IDbErrorClassifier</c> (from <c>Entries[0].Context</c>, e.g. added
/// by <c>WithSqlServer()</c>); <see cref="Error.Unknown"/> when there is no entry, no classifier, the classifier doesn't recognise it, or
/// the context is already disposed.</item>
/// </list>
/// Other exceptions - a bare provider exception such as <c>SqlException</c> included - are left to the next handler (the fallback).
/// </summary>
public sealed class DatabaseExceptionHandler : BaseExceptionHandler<DatabaseExceptionHandler>, IExceptionHandler
{
    /// <summary>Creates the handler.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="environment">The host environment.</param>
    /// <param name="settings">The status mapping.</param>
    public DatabaseExceptionHandler( ILogger<DatabaseExceptionHandler> logger, IWebHostEnvironment environment, IOptions<APIResponsesSettings> settings )
        : base( logger, environment, settings ) { }


    /// <inheritdoc />
    public async ValueTask<bool> TryHandleAsync( HttpContext httpContext, Exception exception, CancellationToken cancellationToken )
    {
        ArgumentNullException.ThrowIfNull( httpContext );

        var error = Classify( exception );

        if ( error is null ) { return false; }


        Log.DatabaseError( Logger, exception, error.Code );


        await GenerateError( httpContext, error, cancellationToken ).ConfigureAwait( false );

        return true;
    }


    // The error for an EF Core save failure, or null when the exception isn't one.
    private static Error? Classify( Exception exception )
        => exception switch
               {
                   DbUpdateConcurrencyException concurrency => concurrency.Classify(),
                   DbUpdateException update                 => ClassifyWithContext( update ) ?? Error.Unknown( update ),
                   _                                        => null
               };

    private static Error? ClassifyWithContext( DbUpdateException exception )
    {
        if ( exception.Entries.Count == 0 ) { return null; }


        try { return exception.Entries[ 0 ].Context.GetDbErrorClassifier()?.Classify( exception ); }
        catch ( ObjectDisposedException )
        {
            // e.g. `using var context = factory.CreateDbContext()` already left: its services are gone.
            return null;
        }
    }
}
