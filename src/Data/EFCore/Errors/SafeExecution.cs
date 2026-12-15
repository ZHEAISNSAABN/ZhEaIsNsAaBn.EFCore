namespace ZhEaIsNsAaBn.EFCore;

/// <summary>
/// The shared error ladder (STYLE_GUIDE S6): runs a database call and turns its exception into an <see cref="Error"/>.
/// Cancellation always propagates; a concurrency conflict is classified here (provider-neutral); everything else goes to the
/// context's <see cref="IDbErrorClassifier"/> (from its provider package), else <see cref="Error.Unknown"/>.
/// </summary>
public static class SafeExecution
{
    /// <summary>Runs <paramref name="action"/> and returns its result, or the classified error.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="action">The database call, e.g. <c>() =&gt; dbContext.SaveChanges()</c>.</param>
    /// <param name="classifier">The provider classifier (<c>dbContext.GetDbErrorClassifier()</c>); <see langword="null"/> for none.</param>
    /// <returns>
    /// The result on success; otherwise <c>ConcurrencyException</c>, the classifier's error, or <see cref="Error.Unknown"/>.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException">The call was cancelled.</exception>
    [ System.Diagnostics.CodeAnalysis.SuppressMessage( "Design", "CA1031:Do not catch general exception types", Justification = "Boundary ladder (STYLE_GUIDE S6): any other exception becomes an Error, classified by the context's IDbErrorClassifier or Error.Unknown." ) ]
    public static LayerResponse<T> ExecuteSafe< T >( Func<T> action, IDbErrorClassifier? classifier = null )
    {
        ArgumentNullException.ThrowIfNull( action );

        try { return action(); }
        catch ( OperationCanceledException ) { throw; }
        catch ( DbUpdateConcurrencyException ex ) { return ex.Classify(); }
        catch ( Exception ex ) { return classifier?.Classify( ex ) ?? Error.Unknown( ex ); }
    }

    /// <summary>Async version of <see cref="ExecuteSafe{T}(Func{T}, IDbErrorClassifier)"/>.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="action">The database call, e.g. <c>() =&gt; dbContext.SaveChangesAsync( cancellationToken )</c>.</param>
    /// <param name="classifier">The provider classifier (<c>dbContext.GetDbErrorClassifier()</c>); <see langword="null"/> for none.</param>
    /// <returns>
    /// The result on success; otherwise <c>ConcurrencyException</c>, the classifier's error, or <see cref="Error.Unknown"/>.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException">The call was cancelled.</exception>
    [ System.Diagnostics.CodeAnalysis.SuppressMessage( "Design", "CA1031:Do not catch general exception types", Justification = "Boundary ladder (STYLE_GUIDE S6): any other exception becomes an Error, classified by the context's IDbErrorClassifier or Error.Unknown." ) ]
    public static async Task<LayerResponse<T>> ExecuteSafeAsync< T >( Func<Task<T>> action, IDbErrorClassifier? classifier = null )
    {
        ArgumentNullException.ThrowIfNull( action );

        try { return await action().ConfigureAwait( false ); }
        catch ( OperationCanceledException ) { throw; }
        catch ( DbUpdateConcurrencyException ex ) { return ex.Classify(); }
        catch ( Exception ex ) { return classifier?.Classify( ex ) ?? Error.Unknown( ex ); }
    }


    // Same ladder, but an ArgumentException (a programmer error, e.g. an invalid procedure or parameter name) propagates (STYLE_GUIDE S6).
    [ System.Diagnostics.CodeAnalysis.SuppressMessage( "Design", "CA1031:Do not catch general exception types", Justification = "Boundary ladder (STYLE_GUIDE S6): any other exception becomes an Error, classified by the context's IDbErrorClassifier or Error.Unknown." ) ]
    internal static LayerResponse<T> ExecuteSafeOrThrowArgument< T >( Func<T> action, IDbErrorClassifier? classifier )
    {
        try { return action(); }
        catch ( OperationCanceledException ) { throw; }
        catch ( ArgumentException ) { throw; }
        catch ( DbUpdateConcurrencyException ex ) { return ex.Classify(); }
        catch ( Exception ex ) { return classifier?.Classify( ex ) ?? Error.Unknown( ex ); }
    }

    [ System.Diagnostics.CodeAnalysis.SuppressMessage( "Design", "CA1031:Do not catch general exception types", Justification = "Boundary ladder (STYLE_GUIDE S6): any other exception becomes an Error, classified by the context's IDbErrorClassifier or Error.Unknown." ) ]
    internal static async Task<LayerResponse<T>> ExecuteSafeOrThrowArgumentAsync< T >( Func<Task<T>> action, IDbErrorClassifier? classifier )
    {
        try { return await action().ConfigureAwait( false ); }
        catch ( OperationCanceledException ) { throw; }
        catch ( ArgumentException ) { throw; }
        catch ( DbUpdateConcurrencyException ex ) { return ex.Classify(); }
        catch ( Exception ex ) { return classifier?.Classify( ex ) ?? Error.Unknown( ex ); }
    }
}
