namespace ZhEaIsNsAaBn.EFCore;

/// <summary>Settings for <see cref="AuditInterceptor{TId}"/> and the audited bulk operations.</summary>
/// <typeparam name="TId">The user key type.</typeparam>
public sealed class AuditOptions< TId >
    where TId : struct, IEquatable<TId>
{
    private readonly HashSet<Type> _hardDelete = [];


    /// <summary>The clock; audit times are <c>TimeProvider.GetLocalNow().DateTime</c>. Default <see cref="TimeProvider.System"/>.</summary>
    /// <exception cref="ArgumentNullException">The value is <see langword="null"/>.</exception>
    public TimeProvider TimeProvider
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull( value );

            field = value;
        }
    } = TimeProvider.System;

    internal TId?    SystemUserId   { get; private set; }
    internal string? SystemUserName { get; private set; }


    /// <summary>The user stamped when <see cref="ICurrentUserProvider{TId}"/> has no user (or none is registered). Required.</summary>
    /// <param name="id">The system user's key.</param>
    /// <param name="name">The system user's name.</param>
    /// <returns>These options.</returns>
    /// <exception cref="ArgumentException"><paramref name="name"/> is <see langword="null"/>, empty or white space.</exception>
    public AuditOptions<TId> SystemUser( TId id, string name )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace( name );

        SystemUserId   = id;
        SystemUserName = name;

        return this;
    }

    /// <summary>
    /// Deletes <typeparamref name="TEntity"/> (and types derived from it) for real even when it has a soft-delete flag
    /// (<c>IDeletableEntity</c> or <c>[SoftDeleteFlag]</c>).
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <returns>These options.</returns>
    public AuditOptions<TId> HardDelete< TEntity >()
        where TEntity : class
    {
        _hardDelete.Add( typeof( TEntity ) );

        return this;
    }


    internal bool IsHardDelete( Type entityType ) => _hardDelete.Any( type => type.IsAssignableFrom( entityType ) );

    internal void Validate()
    {
        if ( SystemUserId is null || SystemUserName is null )
        {
            throw new InvalidOperationException( "Auditing needs a system user for saves without a current user: call o.SystemUser( id, name )." );
        }
    }
}
