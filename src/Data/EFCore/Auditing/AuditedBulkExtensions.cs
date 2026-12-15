using System.Reflection;
using ZhEaIsNsAaBn.EFCore;

// ReSharper disable once CheckNamespace
namespace Microsoft.EntityFrameworkCore;

/// <summary>
/// Set-based updates and deletes that stamp the same audit fields as <see cref="AuditInterceptor{TId}"/> (<c>ExecuteUpdate</c> /
/// <c>ExecuteDelete</c> skip <c>SaveChanges</c>, so the interceptor never sees them).
/// <para>
/// Each method takes the <c>context</c> the query came from: an EF query doesn't expose its context, and the auditing settings
/// (user, clock, hard-delete types) and error classifier belong to it. The context must have auditing (<c>WithAuditing&lt;TId&gt;()</c>),
/// otherwise <see cref="InvalidOperationException"/>. Database errors come back as <see cref="Error"/> (the <c>SafeExecution</c> ladder).
/// </para>
/// </summary>
public static class AuditedBulkExtensions
{
    /// <summary>Updates the matching rows with <paramref name="setters"/> and stamps <c>UpdatedDate</c> / <c>UpdatedById</c> / <c>UpdatedByUser</c>.</summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <param name="query">The rows, e.g. <c>db.Orders.Where( o =&gt; o.Expired )</c>.</param>
    /// <param name="context">The context the query came from.</param>
    /// <param name="setters">The columns to set, e.g. <c>s =&gt; s.SetProperty( o =&gt; o.Status, "Closed" )</c>.</param>
    /// <returns>The number of rows updated, or the classified error.</returns>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The context has no auditing.</exception>
    public static LayerResponse<int> AuditedExecuteUpdate< TEntity >( this IQueryable<TEntity> query, DbContext context, Action<AuditedUpdateSetters<TEntity>> setters )
        where TEntity : class
    {
        var all = Update( query, context, setters );

        return SafeExecution.ExecuteSafe( () => all.Execute( query ), context.GetDbErrorClassifier() );
    }

    /// <inheritdoc cref="AuditedExecuteUpdate{TEntity}" />
    /// <param name="query">The rows.</param>
    /// <param name="context">The context the query came from.</param>
    /// <param name="setters">The columns to set.</param>
    /// <param name="cancellationToken">Token to cancel the command.</param>
    public static Task<LayerResponse<int>> AuditedExecuteUpdateAsync< TEntity >(
            this IQueryable<TEntity> query, DbContext context, Action<AuditedUpdateSetters<TEntity>> setters, CancellationToken cancellationToken = default
        )
        where TEntity : class
    {
        var all = Update( query, context, setters );

        return SafeExecution.ExecuteSafeAsync( () => all.ExecuteAsync( query, cancellationToken ), context.GetDbErrorClassifier() );
    }

    /// <summary>
    /// Deletes the matching rows: a soft delete (flag, <c>DeletedDate</c>, <c>DeletedById</c>, <c>DeletedByUser</c>; rows already flagged
    /// are left as they are) when <typeparamref name="TEntity"/> has a soft-delete flag and isn't <c>HardDelete&lt;T&gt;()</c>; otherwise a real
    /// <c>ExecuteDelete</c>.
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <param name="query">The rows.</param>
    /// <param name="context">The context the query came from.</param>
    /// <returns>The number of rows deleted (or flagged), or the classified error.</returns>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The context has no auditing.</exception>
    public static LayerResponse<int> AuditedExecuteDelete< TEntity >( this IQueryable<TEntity> query, DbContext context )
        where TEntity : class
    {
        var plan = Delete( query, context );

        return SafeExecution.ExecuteSafe( () => plan.Setters is null ? query.ExecuteDelete() : plan.Setters.Execute( plan.Query ), context.GetDbErrorClassifier() );
    }

    /// <inheritdoc cref="AuditedExecuteDelete{TEntity}" />
    /// <param name="query">The rows.</param>
    /// <param name="context">The context the query came from.</param>
    /// <param name="cancellationToken">Token to cancel the command.</param>
    public static Task<LayerResponse<int>> AuditedExecuteDeleteAsync< TEntity >( this IQueryable<TEntity> query, DbContext context, CancellationToken cancellationToken = default )
        where TEntity : class
    {
        var plan = Delete( query, context );

        return SafeExecution.ExecuteSafeAsync( () => plan.Setters is null ? query.ExecuteDeleteAsync( cancellationToken ) : plan.Setters.ExecuteAsync( plan.Query, cancellationToken ),
                                               context.GetDbErrorClassifier() );
    }

    /// <summary>
    /// Brings soft-deleted rows back: clears the flag and the deleted fields and stamps the updated fields. Only flagged rows are touched.
    /// <b>The soft-delete query filter hides them</b>, so pass a query without it, e.g. <c>db.Orders.IgnoreQueryFilters().Where( ... )</c>.
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <param name="query">The rows.</param>
    /// <param name="context">The context the query came from.</param>
    /// <returns>The number of rows restored, or the classified error.</returns>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The context has no auditing, or <typeparamref name="TEntity"/> has no soft-delete flag.</exception>
    public static LayerResponse<int> Restore< TEntity >( this IQueryable<TEntity> query, DbContext context )
        where TEntity : class
    {
        var (flagged, setters) = RestorePlan( query, context );

        return SafeExecution.ExecuteSafe( () => setters.Execute( flagged ), context.GetDbErrorClassifier() );
    }

    /// <inheritdoc cref="Restore{TEntity}" />
    /// <param name="query">The rows.</param>
    /// <param name="context">The context the query came from.</param>
    /// <param name="cancellationToken">Token to cancel the command.</param>
    public static Task<LayerResponse<int>> RestoreAsync< TEntity >( this IQueryable<TEntity> query, DbContext context, CancellationToken cancellationToken = default )
        where TEntity : class
    {
        var (flagged, setters) = RestorePlan( query, context );

        return SafeExecution.ExecuteSafeAsync( () => setters.ExecuteAsync( flagged, cancellationToken ), context.GetDbErrorClassifier() );
    }


    private static AuditedUpdateSetters<TEntity> Update< TEntity >( IQueryable<TEntity> query, DbContext context, Action<AuditedUpdateSetters<TEntity>> setters )
        where TEntity : class
    {
        ArgumentNullException.ThrowIfNull( query );
        ArgumentNullException.ThrowIfNull( context );
        ArgumentNullException.ThrowIfNull( setters );

        var stamper = context.RequireAuditStamper();
        var all     = new AuditedUpdateSetters<TEntity>();


        setters( all );
        StampUpdated( all, stamper, AuditMap.For( typeof( TEntity ) ), stamper.Stamp() );

        return all;
    }

    private static (IQueryable<TEntity> Query, AuditedUpdateSetters<TEntity>? Setters) Delete< TEntity >( IQueryable<TEntity> query, DbContext context )
        where TEntity : class
    {
        ArgumentNullException.ThrowIfNull( query );
        ArgumentNullException.ThrowIfNull( context );

        var stamper = context.RequireAuditStamper();
        var map     = AuditMap.For( typeof( TEntity ) );

        if ( map.SoftDeleteFlag is not { } flag || stamper.IsHardDelete( typeof( TEntity ) ) ) { return ( query, null ); }


        var stamp   = stamper.Stamp();
        var setters = new AuditedUpdateSetters<TEntity>();

        setters.SetAuditValue( flag, true );
        Stamp( setters, stamper, map, AuditRole.DeletedDate, stamp.Now );
        Stamp( setters, stamper, map, AuditRole.DeletedById, stamp.UserId );
        Stamp( setters, stamper, map, AuditRole.DeletedByUser, stamp.UserName );


        return ( query.Where( Flag<TEntity>( flag, isSet: false ) ), setters );
    }

    private static (IQueryable<TEntity> Query, AuditedUpdateSetters<TEntity> Setters) RestorePlan< TEntity >( IQueryable<TEntity> query, DbContext context )
        where TEntity : class
    {
        ArgumentNullException.ThrowIfNull( query );
        ArgumentNullException.ThrowIfNull( context );

        var stamper = context.RequireAuditStamper();
        var map     = AuditMap.For( typeof( TEntity ) );
        var flag    = map.SoftDeleteFlag ?? throw new InvalidOperationException( $"{typeof( TEntity ).Name} has no soft-delete flag (IDeletableEntity or [SoftDeleteFlag]), so it can't be restored." );
        var setters = new AuditedUpdateSetters<TEntity>();

        setters.SetAuditValue( flag, false );

        foreach ( var role in new[] { AuditRole.DeletedDate, AuditRole.DeletedById, AuditRole.DeletedByUser } )
        {
            // Back to null where the column allows it.
            if ( map[ role ] is { } property && ( !property.PropertyType.IsValueType || Nullable.GetUnderlyingType( property.PropertyType ) is not null ) )
            {
                setters.SetAuditValue( property, null );
            }
        }

        StampUpdated( setters, stamper, map, stamper.Stamp() );


        return ( query.Where( Flag<TEntity>( flag, isSet: true ) ), setters );
    }

    private static void StampUpdated< TEntity >( AuditedUpdateSetters<TEntity> setters, IAuditStamper stamper, AuditMap map, AuditStamp stamp )
        where TEntity : class
    {
        Stamp( setters, stamper, map, AuditRole.UpdatedDate, stamp.Now );
        Stamp( setters, stamper, map, AuditRole.UpdatedById, stamp.UserId );
        Stamp( setters, stamper, map, AuditRole.UpdatedByUser, stamp.UserName );
    }

    private static void Stamp< TEntity >( AuditedUpdateSetters<TEntity> setters, IAuditStamper stamper, AuditMap map, AuditRole role, object value )
        where TEntity : class
    {
        if ( map[ role ] is not { } property ) { return; }

        if ( role is AuditRole.UpdatedById or AuditRole.DeletedById ) { stamper.CheckIdType( typeof( TEntity ), property ); }


        setters.SetAuditValue( property, value );
    }

    private static Expression<Func<TEntity, bool>> Flag< TEntity >( PropertyInfo flag, bool isSet )
    {
        var     row   = Expression.Parameter( typeof( TEntity ), "e" );
        Expression value = Expression.Property( row, flag );

        return Expression.Lambda<Func<TEntity, bool>>( isSet ? value : Expression.Not( value ), row );
    }
}
