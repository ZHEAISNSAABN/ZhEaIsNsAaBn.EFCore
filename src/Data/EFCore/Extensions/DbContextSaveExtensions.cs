using ZhEaIsNsAaBn.EFCore;

// ReSharper disable once CheckNamespace
namespace Microsoft.EntityFrameworkCore;

/// <summary>
/// Saving on <see cref="DbContext"/> with the error ladder (STYLE_GUIDE S6): the context is the unit of work, so one call saves every
/// pending change in one batch and database errors come back as an <see cref="Error"/>, classified by the context's
/// <see cref="IDbErrorClassifier"/>.
/// </summary>
public static class DbContextSaveExtensions
{
    /// <summary>Saves every pending change and converts database errors to a result.</summary>
    /// <param name="dbContext">The context to save.</param>
    /// <returns>
    /// The number of rows written on success; otherwise <c>ConcurrencyException</c>, the provider's error (e.g. a duplicate key), or
    /// <see cref="Error.Unknown"/>.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="dbContext"/> is <see langword="null"/>.</exception>
    public static LayerResponse<int> SaveChangesSafe( this DbContext dbContext )
    {
        ArgumentNullException.ThrowIfNull( dbContext );

        return SafeExecution.ExecuteSafe( dbContext.SaveChanges, dbContext.GetDbErrorClassifier() );
    }

    /// <summary>Async version of <see cref="SaveChangesSafe"/>.</summary>
    /// <param name="dbContext">The context to save.</param>
    /// <param name="cancellationToken">Token to cancel the save.</param>
    /// <returns>
    /// The number of rows written on success; otherwise <c>ConcurrencyException</c>, the provider's error (e.g. a duplicate key), or
    /// <see cref="Error.Unknown"/>.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="dbContext"/> is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public static Task<LayerResponse<int>> SaveChangesSafeAsync( this DbContext dbContext, CancellationToken cancellationToken = default )
    {
        ArgumentNullException.ThrowIfNull( dbContext );

        return SafeExecution.ExecuteSafeAsync( () => dbContext.SaveChangesAsync( cancellationToken ), dbContext.GetDbErrorClassifier() );
    }
}
