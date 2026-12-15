using System.Data;
using ZhEaIsNsAaBn.EFCore;

// ReSharper disable once CheckNamespace
namespace Microsoft.EntityFrameworkCore;

/// <summary>
/// Transactions on <see cref="DbContext"/>, returning <see cref="LayerResponse"/>: <see cref="ExecuteInTransactionAsync"/> (through the
/// execution strategy, commit only on success) and manual <c>Begin</c> / <c>Commit</c> / <c>RollbackTransactionSafe[Async]</c>. The default
/// isolation level is <see cref="IsolationLevel.ReadCommitted"/>; database errors are classified by the context's <see cref="IDbErrorClassifier"/>.
/// </summary>
public static class DbContextTransactionExtensions
{
    /// <summary>
    /// Runs <paramref name="work"/> in a transaction on <paramref name="dbContext"/>, through the context's execution strategy (so it works
    /// with <c>EnableRetryOnFailure</c>). Commits only when <paramref name="work"/> returns success; otherwise, or when it throws, rolls back.
    /// </summary>
    /// <remarks>
    /// On a transient failure the strategy runs <paramref name="work"/> again from the start, so it must be safe to repeat
    /// (load, change and save inside it; don't rely on changes tracked before the call).
    /// </remarks>
    /// <param name="dbContext">The context.</param>
    /// <param name="work">The work; it gets the cancellation token and returns success or the errors to roll back on.</param>
    /// <param name="isolationLevel">The isolation level; <see cref="IsolationLevel.ReadCommitted"/> by default.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>
    /// The result of <paramref name="work"/>; <see cref="EfExceptions.TransactionAlreadyStarted"/>; or the classified error when the
    /// work, the commit or the strategy throws.
    /// </returns>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public static async Task<LayerResponse> ExecuteInTransactionAsync(
            this DbContext dbContext, Func<CancellationToken, Task<LayerResponse>> work, IsolationLevel isolationLevel = IsolationLevel.ReadCommitted,
            CancellationToken cancellationToken = default
        )
    {
        ArgumentNullException.ThrowIfNull( dbContext );
        ArgumentNullException.ThrowIfNull( work );

        if ( dbContext.Database.CurrentTransaction is not null ) { return EfExceptions.TransactionAlreadyStarted(); }


        var strategy = dbContext.Database.CreateExecutionStrategy();


        var result = await SafeExecution.ExecuteSafeAsync( () => strategy.ExecuteAsync( ( work, isolationLevel ), RunInTransactionAsync, null, cancellationToken ),
                                                           dbContext.GetDbErrorClassifier() )
                                        .ConfigureAwait( false );


        return result.IsSuccess ? result.Result! : LayerResponse.Failure( result.Errors );
    }

    /// <summary>
    /// Starts a transaction on <paramref name="dbContext"/>; saves on the context are inside it until <see cref="CommitTransactionSafe"/> or
    /// <see cref="RollbackTransactionSafe"/>.
    /// </summary>
    /// <remarks>With a retrying execution strategy (<c>EnableRetryOnFailure</c>) use <see cref="ExecuteInTransactionAsync"/> instead.</remarks>
    /// <param name="dbContext">The context.</param>
    /// <param name="isolationLevel">The isolation level; <see cref="IsolationLevel.ReadCommitted"/> by default.</param>
    /// <returns>Success, <see cref="EfExceptions.TransactionAlreadyStarted"/>, or the classified database error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="dbContext"/> is <see langword="null"/>.</exception>
    public static LayerResponse BeginTransactionSafe( this DbContext dbContext, IsolationLevel isolationLevel = IsolationLevel.ReadCommitted )
    {
        ArgumentNullException.ThrowIfNull( dbContext );

        var database = dbContext.Database;

        if ( database.CurrentTransaction is not null ) { return EfExceptions.TransactionAlreadyStarted(); }


        return ToLayerResponse( SafeExecution.ExecuteSafe( () => database.BeginTransaction( isolationLevel ) is not null, dbContext.GetDbErrorClassifier() ) );
    }

    /// <summary>Async version of <see cref="BeginTransactionSafe"/>.</summary>
    /// <param name="dbContext">The context.</param>
    /// <param name="isolationLevel">The isolation level; <see cref="IsolationLevel.ReadCommitted"/> by default.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>Success, <see cref="EfExceptions.TransactionAlreadyStarted"/>, or the classified database error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="dbContext"/> is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public static async Task<LayerResponse> BeginTransactionSafeAsync(
            this DbContext dbContext, IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, CancellationToken cancellationToken = default
        )
    {
        ArgumentNullException.ThrowIfNull( dbContext );

        var database = dbContext.Database;

        if ( database.CurrentTransaction is not null ) { return EfExceptions.TransactionAlreadyStarted(); }


        var begun = await SafeExecution.ExecuteSafeAsync( async () => await database.BeginTransactionAsync( isolationLevel, cancellationToken ).ConfigureAwait( false ) is not null,
                                                          dbContext.GetDbErrorClassifier() )
                                       .ConfigureAwait( false );


        return ToLayerResponse( begun );
    }

    /// <summary>Commits the open transaction and closes it.</summary>
    /// <param name="dbContext">The context.</param>
    /// <returns>Success, <see cref="EfExceptions.NoActiveTransaction"/>, or the classified database error (the transaction is then rolled back).</returns>
    /// <exception cref="ArgumentNullException"><paramref name="dbContext"/> is <see langword="null"/>.</exception>
    public static LayerResponse CommitTransactionSafe( this DbContext dbContext )
    {
        ArgumentNullException.ThrowIfNull( dbContext );

        if ( dbContext.Database.CurrentTransaction is not { } transaction ) { return EfExceptions.NoActiveTransaction(); }


        try { return ToLayerResponse( SafeExecution.ExecuteSafe( () => Run( transaction.Commit ), dbContext.GetDbErrorClassifier() ) ); }
        finally { transaction.Dispose(); }
    }

    /// <summary>Async version of <see cref="CommitTransactionSafe"/>.</summary>
    /// <param name="dbContext">The context.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>Success, <see cref="EfExceptions.NoActiveTransaction"/>, or the classified database error (the transaction is then rolled back).</returns>
    /// <exception cref="ArgumentNullException"><paramref name="dbContext"/> is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public static async Task<LayerResponse> CommitTransactionSafeAsync( this DbContext dbContext, CancellationToken cancellationToken = default )
    {
        ArgumentNullException.ThrowIfNull( dbContext );

        if ( dbContext.Database.CurrentTransaction is not { } transaction ) { return EfExceptions.NoActiveTransaction(); }


        await using ( transaction.ConfigureAwait( false ) )
        {
            return ToLayerResponse( await SafeExecution.ExecuteSafeAsync( () => RunAsync( transaction.CommitAsync( cancellationToken ) ), dbContext.GetDbErrorClassifier() )
                                                       .ConfigureAwait( false ) );
        }
    }

    /// <summary>Rolls back the open transaction and closes it.</summary>
    /// <param name="dbContext">The context.</param>
    /// <returns>Success, <see cref="EfExceptions.NoActiveTransaction"/>, or the classified database error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="dbContext"/> is <see langword="null"/>.</exception>
    public static LayerResponse RollbackTransactionSafe( this DbContext dbContext )
    {
        ArgumentNullException.ThrowIfNull( dbContext );

        if ( dbContext.Database.CurrentTransaction is not { } transaction ) { return EfExceptions.NoActiveTransaction(); }


        try { return ToLayerResponse( SafeExecution.ExecuteSafe( () => Run( transaction.Rollback ), dbContext.GetDbErrorClassifier() ) ); }
        finally { transaction.Dispose(); }
    }

    /// <summary>Async version of <see cref="RollbackTransactionSafe"/>.</summary>
    /// <param name="dbContext">The context.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>Success, <see cref="EfExceptions.NoActiveTransaction"/>, or the classified database error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="dbContext"/> is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public static async Task<LayerResponse> RollbackTransactionSafeAsync( this DbContext dbContext, CancellationToken cancellationToken = default )
    {
        ArgumentNullException.ThrowIfNull( dbContext );

        if ( dbContext.Database.CurrentTransaction is not { } transaction ) { return EfExceptions.NoActiveTransaction(); }


        await using ( transaction.ConfigureAwait( false ) )
        {
            return ToLayerResponse( await SafeExecution.ExecuteSafeAsync( () => RunAsync( transaction.RollbackAsync( cancellationToken ) ), dbContext.GetDbErrorClassifier() )
                                                       .ConfigureAwait( false ) );
        }
    }


    private static async Task<LayerResponse> RunInTransactionAsync(
            DbContext dbContext, (Func<CancellationToken, Task<LayerResponse>> Work, IsolationLevel IsolationLevel) state, CancellationToken cancellationToken
        )
    {
        var transaction = await dbContext.Database.BeginTransactionAsync( state.IsolationLevel, cancellationToken ).ConfigureAwait( false );

        await using ( transaction.ConfigureAwait( false ) )
        {
            var result = await state.Work( cancellationToken ).ConfigureAwait( false );


            if ( result.IsSuccess ) { await transaction.CommitAsync( cancellationToken ).ConfigureAwait( false ); }
            else { await transaction.RollbackAsync( cancellationToken ).ConfigureAwait( false ); }


            return result;
        }
    }

    private static bool Run( Action action )
    {
        action();

        return true;
    }

    private static async Task<bool> RunAsync( Task task )
    {
        await task.ConfigureAwait( false );

        return true;
    }

    private static LayerResponse ToLayerResponse( LayerResponse<bool> result ) => result.IsSuccess ? LayerResponse.Success() : LayerResponse.Failure( result.Errors );
}
