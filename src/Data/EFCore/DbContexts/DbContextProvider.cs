namespace ZhEaIsNsAaBn.EFCore;

/// <summary>
/// Default <see cref="IDbContextProvider{TDbContext}"/>. Wraps the context DI gives it (scoped registration), or creates
/// contexts from an <see cref="IDbContextFactory{TContext}"/> (pooled registration).
/// </summary>
/// <remarks>
/// The shared context is created once per provider. A shared context the provider created from the factory is disposed
/// with the provider (for a pool this returns it to the pool); a context DI gave it is left to DI.
/// </remarks>
/// <typeparam name="TDbContext">The application's context.</typeparam>
public class DbContextProvider< TDbContext > : IDbContextProvider<TDbContext>, IDisposable, IAsyncDisposable
    where TDbContext : DbContext
{
    private readonly IDbContextFactory<TDbContext>? _dbContextFactory;
    private readonly SemaphoreSlim                  _getDbContextLock = new( 1, 1 );
    private          TDbContext?                    _dbContext;
    private          bool                           _ownsDbContext;
    private          bool                           _disposed;


    /// <summary>Creates a provider that always hands out <paramref name="dbContext"/> as the shared context.</summary>
    /// <param name="dbContext">The context from DI.</param>
    /// <param name="dbContextFactory">Optional factory for <c>singleInstance: false</c>; without one, asking for a new context throws.</param>
    /// <exception cref="ArgumentNullException"><paramref name="dbContext"/> is <see langword="null"/>.</exception>
    public DbContextProvider( TDbContext dbContext, IDbContextFactory<TDbContext>? dbContextFactory = null )
    {
        ArgumentNullException.ThrowIfNull( dbContext );

        _dbContext        = dbContext;
        _dbContextFactory = dbContextFactory;
    }

    /// <summary>Creates a provider that takes every context from <paramref name="dbContextFactory"/>.</summary>
    /// <param name="dbContextFactory">The factory, e.g. from <c>AddPooledDbContextFactory</c>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="dbContextFactory"/> is <see langword="null"/>.</exception>
    public DbContextProvider( IDbContextFactory<TDbContext> dbContextFactory )
    {
        ArgumentNullException.ThrowIfNull( dbContextFactory );

        _dbContextFactory = dbContextFactory;
    }


    /// <inheritdoc />
    public virtual TDbContext GetDbContext( bool singleInstance = true, CancellationToken cancellationToken = default )
    {
        ObjectDisposedException.ThrowIf( _disposed, this );

        if ( !singleInstance ) { return RequireFactory().CreateDbContext(); }


        if ( _dbContext is not null ) { return _dbContext; }


        var factory = RequireFactory();


        _getDbContextLock.Wait( cancellationToken );

        try
        {
            if ( _dbContext is null )
            {
                _dbContext     = factory.CreateDbContext();
                _ownsDbContext = true;
            }


            return _dbContext;
        }
        finally { _getDbContextLock.Release(); }
    }

    /// <inheritdoc />
    public virtual async Task<TDbContext> GetDbContextAsync( bool singleInstance = true, CancellationToken cancellationToken = default )
    {
        ObjectDisposedException.ThrowIf( _disposed, this );

        if ( !singleInstance ) { return await RequireFactory().CreateDbContextAsync( cancellationToken ).ConfigureAwait( false ); }


        if ( _dbContext is not null ) { return _dbContext; }


        var factory = RequireFactory();


        await _getDbContextLock.WaitAsync( cancellationToken ).ConfigureAwait( false );

        try
        {
            if ( _dbContext is null )
            {
                _dbContext     = await factory.CreateDbContextAsync( cancellationToken ).ConfigureAwait( false );
                _ownsDbContext = true;
            }


            return _dbContext;
        }
        finally { _getDbContextLock.Release(); }
    }

    /// <summary>Disposes the shared context if this provider created it.</summary>
    public void Dispose()
    {
        Dispose( true );
        GC.SuppressFinalize( this );
    }

    /// <summary>Async version of <see cref="Dispose()"/>.</summary>
    /// <returns>A task that completes when the shared context is disposed.</returns>
    public async ValueTask DisposeAsync()
    {
        if ( !_disposed && _ownsDbContext && _dbContext is not null ) { await _dbContext.DisposeAsync().ConfigureAwait( false ); }


        _ownsDbContext = false;
        Dispose( true );
        GC.SuppressFinalize( this );
    }

    /// <summary>Releases the provider's resources.</summary>
    /// <param name="disposing"><see langword="true"/> when called from <see cref="Dispose()"/>.</param>
    protected virtual void Dispose( bool disposing )
    {
        if ( _disposed ) { return; }


        if ( disposing )
        {
            if ( _ownsDbContext ) { _dbContext?.Dispose(); }


            _getDbContextLock.Dispose();
        }


        _dbContext = null;
        _disposed  = true;
    }


    private IDbContextFactory<TDbContext> RequireFactory()
        => _dbContextFactory ??
           throw new InvalidOperationException( $"No IDbContextFactory<{typeof( TDbContext ).Name}> is registered. Register the context with AsFactoryPool() to create new contexts." );
}
