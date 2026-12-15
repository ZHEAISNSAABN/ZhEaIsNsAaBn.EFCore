using ZhEaIsNsAaBn.EFCore;

// ReSharper disable once CheckNamespace
namespace Microsoft.EntityFrameworkCore;

/// <summary>
/// Reads on <see cref="DbContext"/> that return <see cref="LayerResponse{TResult}"/>, with database errors classified by the context's
/// <see cref="IDbErrorClassifier"/>: tracked read by key (<c>GetTracking[Async]</c>) and stored procedures (<c>GetFromSql[Async]</c>,
/// <c>OperateFromSql[Async]</c>); plus the <c>GetPaged[Async]</c> LINQ operator. Other reads go through
/// plain EF Core (<c>Set&lt;T&gt;().AsNoTracking()...</c>); <c>includes</c> are eager-loaded navigations.
/// </summary>
public static class DbContextReadExtensions
{
    /// <summary>
    /// Reads the entity with key <paramref name="id"/> <b>tracked</b> (changes are saved by the next <c>SaveChanges</c>); database errors are
    /// classified by the context's <see cref="IDbErrorClassifier"/>.
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <typeparam name="TId">The key type.</typeparam>
    /// <param name="dbContext">The context.</param>
    /// <param name="id">The key.</param>
    /// <param name="includes">Navigations to include.</param>
    /// <returns>The tracked entity, or success with <see langword="null"/> when no row has the key; otherwise the classified error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="dbContext"/> is <see langword="null"/>.</exception>
    public static LayerResponse<TEntity?> GetTracking< TEntity, TId >( this DbContext dbContext, TId id, params Expression<Func<TEntity, object>>[] includes )
        where TEntity : class, IBaseEntity<TId>
        where TId : struct, IEquatable<TId>
    {
        ArgumentNullException.ThrowIfNull( dbContext );

        return SafeExecution.ExecuteSafe( () => dbContext.Query( tracking: true, null, includes ).FirstOrDefault( t => t.Id.Equals( id ) ), dbContext.GetDbErrorClassifier() );
    }

    /// <summary><see cref="GetTracking{TEntity, TId}"/> for <see cref="Guid"/> keys.</summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <param name="dbContext">The context.</param>
    /// <param name="id">The key.</param>
    /// <param name="includes">Navigations to include.</param>
    /// <returns>The tracked entity, or success with <see langword="null"/> when no row has the key; otherwise the classified error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="dbContext"/> is <see langword="null"/>.</exception>
    public static LayerResponse<TEntity?> GetTracking< TEntity >( this DbContext dbContext, Guid id, params Expression<Func<TEntity, object>>[] includes )
        where TEntity : class, IBaseGuidEntity
        => dbContext.GetTracking<TEntity, Guid>( id, includes );

    /// <summary><see cref="GetTracking{TEntity, TId}"/> for <see cref="int"/> keys.</summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <param name="dbContext">The context.</param>
    /// <param name="id">The key.</param>
    /// <param name="includes">Navigations to include.</param>
    /// <returns>The tracked entity, or success with <see langword="null"/> when no row has the key; otherwise the classified error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="dbContext"/> is <see langword="null"/>.</exception>
    public static LayerResponse<TEntity?> GetTracking< TEntity >( this DbContext dbContext, int id, params Expression<Func<TEntity, object>>[] includes )
        where TEntity : class, IBaseEntity
        => dbContext.GetTracking<TEntity, int>( id, includes );

    /// <summary>Async version of <see cref="GetTracking{TEntity, TId}"/>.</summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <typeparam name="TId">The key type.</typeparam>
    /// <param name="dbContext">The context.</param>
    /// <param name="id">The key.</param>
    /// <param name="cancellationToken">Token to cancel the query.</param>
    /// <param name="includes">Navigations to include.</param>
    /// <returns>The tracked entity, or success with <see langword="null"/> when no row has the key; otherwise the classified error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="dbContext"/> is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public static Task<LayerResponse<TEntity?>> GetTrackingAsync< TEntity, TId >(
            this DbContext dbContext, TId id, CancellationToken cancellationToken = default, params Expression<Func<TEntity, object>>[] includes
        )
        where TEntity : class, IBaseEntity<TId>
        where TId : struct, IEquatable<TId>
    {
        ArgumentNullException.ThrowIfNull( dbContext );

        return SafeExecution.ExecuteSafeAsync( () => dbContext.Query( tracking: true, null, includes ).FirstOrDefaultAsync( t => t.Id.Equals( id ), cancellationToken ),
                                               dbContext.GetDbErrorClassifier() );
    }

    /// <summary><see cref="GetTrackingAsync{TEntity, TId}"/> for <see cref="Guid"/> keys.</summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <param name="dbContext">The context.</param>
    /// <param name="id">The key.</param>
    /// <param name="cancellationToken">Token to cancel the query.</param>
    /// <param name="includes">Navigations to include.</param>
    /// <returns>The tracked entity, or success with <see langword="null"/> when no row has the key; otherwise the classified error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="dbContext"/> is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public static Task<LayerResponse<TEntity?>> GetTrackingAsync< TEntity >(
            this DbContext dbContext, Guid id, CancellationToken cancellationToken = default, params Expression<Func<TEntity, object>>[] includes
        )
        where TEntity : class, IBaseGuidEntity
        => dbContext.GetTrackingAsync<TEntity, Guid>( id, cancellationToken, includes );

    /// <summary><see cref="GetTrackingAsync{TEntity, TId}"/> for <see cref="int"/> keys.</summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <param name="dbContext">The context.</param>
    /// <param name="id">The key.</param>
    /// <param name="cancellationToken">Token to cancel the query.</param>
    /// <param name="includes">Navigations to include.</param>
    /// <returns>The tracked entity, or success with <see langword="null"/> when no row has the key; otherwise the classified error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="dbContext"/> is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public static Task<LayerResponse<TEntity?>> GetTrackingAsync< TEntity >(
            this DbContext dbContext, int id, CancellationToken cancellationToken = default, params Expression<Func<TEntity, object>>[] includes
        )
        where TEntity : class, IBaseEntity
        => dbContext.GetTrackingAsync<TEntity, int>( id, cancellationToken, includes );

    /// <summary>
    /// Runs a stored procedure through the context's <see cref="IStoredProcedureExecutor"/> and maps the rows to
    /// <typeparamref name="TEntity"/>. Every value is sent as a parameter; <see langword="null"/> is sent as <c>NULL</c>. On SQL
    /// Server (<c>UseEFCoreSqlServer()</c>) this is <c>EXEC [schema].[proc] @A = @A, ...</c>.
    /// </summary>
    /// <typeparam name="TEntity">A type in the model (usually keyless, <c>HasNoKey().ToView( null )</c>).</typeparam>
    /// <param name="dbContext">The context.</param>
    /// <param name="storedName">The procedure: <c>proc</c>, <c>schema.proc</c> or <c>[schema].[proc]</c>; a constant, never user input.</param>
    /// <param name="cmdType">The <c>@CmdType</c> value; <see langword="null"/> to leave it out.</param>
    /// <param name="parameters">The procedure parameters; keys are names with or without <c>@</c>.</param>
    /// <returns>The rows, or the classified database error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="dbContext"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="storedName"/> or a parameter name isn't a plain SQL identifier.</exception>
    /// <exception cref="InvalidOperationException">No provider registered an <see cref="IStoredProcedureExecutor"/> for the context.</exception>
    public static LayerResponse<IReadOnlyList<TEntity>> GetFromSql< TEntity >( this DbContext dbContext, string storedName, int? cmdType = null, params Dictionary<object, object>[] parameters )
        where TEntity : class
    {
        ArgumentNullException.ThrowIfNull( dbContext );

        var executor = dbContext.RequireStoredProcedureExecutor();


        return SafeExecution.ExecuteSafeOrThrowArgument( () => executor.GetFromSql<TEntity>( dbContext, storedName, cmdType, parameters ), dbContext.GetDbErrorClassifier() );
    }

    /// <summary>Async version of <see cref="GetFromSql{TEntity}"/>.</summary>
    /// <typeparam name="TEntity">A type in the model (usually keyless, <c>HasNoKey().ToView( null )</c>).</typeparam>
    /// <param name="dbContext">The context.</param>
    /// <param name="storedName">The procedure: <c>proc</c>, <c>schema.proc</c> or <c>[schema].[proc]</c>; a constant, never user input.</param>
    /// <param name="cmdType">The <c>@CmdType</c> value; <see langword="null"/> to leave it out.</param>
    /// <param name="cancellationToken">Token to cancel the query.</param>
    /// <param name="parameters">The procedure parameters; keys are names with or without <c>@</c>.</param>
    /// <returns>The rows, or the classified database error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="dbContext"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="storedName"/> or a parameter name isn't a plain SQL identifier.</exception>
    /// <exception cref="InvalidOperationException">No provider registered an <see cref="IStoredProcedureExecutor"/> for the context.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public static Task<LayerResponse<IReadOnlyList<TEntity>>> GetFromSqlAsync< TEntity >(
            this DbContext dbContext, string storedName, int? cmdType = null, CancellationToken cancellationToken = default, params Dictionary<object, object>[] parameters
        )
        where TEntity : class
    {
        ArgumentNullException.ThrowIfNull( dbContext );

        var executor = dbContext.RequireStoredProcedureExecutor();


        return SafeExecution.ExecuteSafeOrThrowArgumentAsync( () => executor.GetFromSqlAsync<TEntity>( dbContext, storedName, cmdType, parameters, cancellationToken ),
                                                              dbContext.GetDbErrorClassifier() );
    }

    /// <summary>
    /// Runs a stored procedure as a command through the context's <see cref="IStoredProcedureExecutor"/> and returns its
    /// <c>@retVal</c> output (0 when the procedure leaves it <c>NULL</c>). Every value is sent as a parameter. On SQL Server
    /// (<c>UseEFCoreSqlServer()</c>) this is <c>EXEC [schema].[proc] @A = @A, ..., @retVal = @retVal OUTPUT</c>.
    /// </summary>
    /// <param name="dbContext">The context.</param>
    /// <param name="storedName">The procedure: <c>proc</c>, <c>schema.proc</c> or <c>[schema].[proc]</c>; a constant, never user input.</param>
    /// <param name="cmdType">The <c>@CmdType</c> value; <see langword="null"/> to leave it out.</param>
    /// <param name="parameters">The procedure parameters; keys are names with or without <c>@</c> (<c>retVal</c> is reserved).</param>
    /// <returns>The <c>@retVal</c> value, or the classified database error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="dbContext"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="storedName"/> or a parameter name isn't a plain SQL identifier.</exception>
    /// <exception cref="InvalidOperationException">No provider registered an <see cref="IStoredProcedureExecutor"/> for the context.</exception>
    public static LayerResponse<int> OperateFromSql( this DbContext dbContext, string storedName, int? cmdType = null, params Dictionary<object, object>[] parameters )
    {
        ArgumentNullException.ThrowIfNull( dbContext );

        var executor = dbContext.RequireStoredProcedureExecutor();


        return SafeExecution.ExecuteSafeOrThrowArgument( () => executor.OperateFromSql( dbContext, storedName, cmdType, parameters ), dbContext.GetDbErrorClassifier() );
    }

    /// <summary>Async version of <see cref="OperateFromSql(DbContext, string, int?, Dictionary{object, object}[])"/>.</summary>
    /// <param name="dbContext">The context.</param>
    /// <param name="storedName">The procedure: <c>proc</c>, <c>schema.proc</c> or <c>[schema].[proc]</c>; a constant, never user input.</param>
    /// <param name="cmdType">The <c>@CmdType</c> value; <see langword="null"/> to leave it out.</param>
    /// <param name="cancellationToken">Token to cancel the call.</param>
    /// <param name="parameters">The procedure parameters; keys are names with or without <c>@</c> (<c>retVal</c> is reserved).</param>
    /// <returns>The <c>@retVal</c> value, or the classified database error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="dbContext"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="storedName"/> or a parameter name isn't a plain SQL identifier.</exception>
    /// <exception cref="InvalidOperationException">No provider registered an <see cref="IStoredProcedureExecutor"/> for the context.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public static Task<LayerResponse<int>> OperateFromSqlAsync(
            this DbContext dbContext, string storedName, int? cmdType = null, CancellationToken cancellationToken = default, params Dictionary<object, object>[] parameters
        )
    {
        ArgumentNullException.ThrowIfNull( dbContext );

        var executor = dbContext.RequireStoredProcedureExecutor();


        return SafeExecution.ExecuteSafeOrThrowArgumentAsync( () => executor.OperateFromSqlAsync( dbContext, storedName, cmdType, parameters, cancellationToken ),
                                                              dbContext.GetDbErrorClassifier() );
    }

    /// <summary>
    /// Returns a page of <paramref name="query"/>, read without tracking. A plain LINQ operator: a query doesn't expose its context, so
    /// database errors <b>throw</b> (like <c>ToListAsync</c>).
    /// </summary>
    /// <typeparam name="T">The row type.</typeparam>
    /// <param name="query">The query, already filtered and ordered.</param>
    /// <param name="page">1-based page number; values below 1 read page 1.</param>
    /// <param name="pageSize">Rows per page; 0 or less means 20, more than 100 means 100.</param>
    /// <returns>The page.</returns>
    public static PagedResult<T> GetPaged< T >( this IQueryable<T> query, int page, int pageSize )
        where T : class
    {
        ( page, pageSize ) = ClampPaging( page, pageSize );
        query              = query.AsNoTracking();


        var count = query.Count();
        var items = count == 0 ? [] : query.Skip( ( page - 1 ) * pageSize ).Take( pageSize ).ToList();


        return ToPagedResult( items, page, pageSize, count );
    }

    /// <summary>Async version of <see cref="GetPaged{T}"/> (database errors throw).</summary>
    /// <typeparam name="T">The row type.</typeparam>
    /// <param name="query">The query, already filtered and ordered.</param>
    /// <param name="page">1-based page number; values below 1 read page 1.</param>
    /// <param name="pageSize">Rows per page; 0 or less means 20, more than 100 means 100.</param>
    /// <param name="cancellationToken">Token to cancel the query.</param>
    /// <returns>The page.</returns>
    public static async Task<PagedResult<T>> GetPagedAsync< T >( this IQueryable<T> query, int page, int pageSize, CancellationToken cancellationToken = default )
        where T : class
    {
        ( page, pageSize ) = ClampPaging( page, pageSize );
        query              = query.AsNoTracking();


        var count = await query.CountAsync( cancellationToken ).ConfigureAwait( false );
        var items = count == 0 ? [] : await query.Skip( ( page - 1 ) * pageSize ).Take( pageSize ).ToListAsync( cancellationToken ).ConfigureAwait( false );


        return ToPagedResult( items, page, pageSize, count );
    }


    private static (int Page, int PageSize) ClampPaging( int page, int pageSize )
        => ( Math.Max( page, 1 ), pageSize switch
                                      {
                                          <= 0  => 20,
                                          > 100 => 100,
                                          _     => pageSize
                                      } );

    private static PagedResult<T> ToPagedResult< T >( List<T> items, int page, int pageSize, int count )
        where T : class
        => new()
               {
                   PageNumber = page,
                   PageSize   = pageSize,
                   TotalCount = count,
                   TotalPages = items.Count == 0 ? 0 : (int) Math.Ceiling( (double) count / pageSize ),
                   Items      = items
               };
}
