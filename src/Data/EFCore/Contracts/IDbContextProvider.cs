namespace ZhEaIsNsAaBn.EFCore;

/// <summary>
/// Hands out the <typeparamref name="TDbContext"/> for app services and parallel tasks: one shared instance per provider
/// (default, the request's context), or a fresh one from the factory for a task that runs on its own.
/// </summary>
/// <remarks>
/// A <see cref="DbContext"/> is not thread-safe and is never shared across threads. Use one scoped context per request;
/// for parallel work, give each task its own context (<c>GetDbContextAsync( singleInstance: false )</c> or
/// <see cref="IDbContextFactory{TContext}"/>) and dispose it when the task ends.
/// </remarks>
/// <typeparam name="TDbContext">The application's context.</typeparam>
public interface IDbContextProvider< TDbContext >
    where TDbContext : DbContext
{
    /// <summary>Returns the shared context, or a new one when <paramref name="singleInstance"/> is <see langword="false"/>.</summary>
    /// <param name="singleInstance"><see langword="true"/> (default) for the shared context; <see langword="false"/> for a new context the caller disposes.</param>
    /// <param name="cancellationToken">Token to cancel waiting for the provider.</param>
    /// <returns>The context.</returns>
    /// <exception cref="InvalidOperationException">A new context was asked for, but the provider has no factory.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    TDbContext GetDbContext( bool singleInstance = true, CancellationToken cancellationToken = default );

    /// <summary>Async version of <see cref="GetDbContext"/>.</summary>
    /// <param name="singleInstance"><see langword="true"/> (default) for the shared context; <see langword="false"/> for a new context the caller disposes.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>The context.</returns>
    /// <exception cref="InvalidOperationException">A new context was asked for, but the provider has no factory.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    Task<TDbContext> GetDbContextAsync( bool singleInstance = true, CancellationToken cancellationToken = default );
}
