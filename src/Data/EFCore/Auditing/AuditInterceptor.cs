using Microsoft.EntityFrameworkCore.Diagnostics;

namespace ZhEaIsNsAaBn.EFCore;

/// <summary>
/// Stamps the audit fields on <c>SaveChanges</c>, for one context (added to its options by <c>WithAuditing&lt;TId&gt;()</c> or
/// <c>UseAuditing&lt;TId&gt;()</c>). Fields come from the Domain interfaces or the Domain attributes; entities without them are left alone.
/// <list type="bullet">
/// <item><b>Added:</b> <c>CreatedDate</c>, <c>CreatedById</c>, <c>CreatedByUser</c>. Without a current user, a creator the app already set
/// (non-default) is kept; an id without a name gets the id's text.</item>
/// <item><b>Modified:</b> <c>UpdatedDate</c>, <c>UpdatedById</c>, <c>UpdatedByUser</c>. The created fields, the soft-delete flag and the
/// deleted fields are <b>never written by an update</b> (a disconnected <c>Update( entity )</c> can't reset them, and an update never brings a
/// soft-deleted row back; use <c>Restore[Async]</c>).</item>
/// <item><b>Deleted:</b> soft delete - the flag, <c>DeletedDate</c>, <c>DeletedById</c>, <c>DeletedByUser</c> - when the entity has a
/// soft-delete flag and isn't <c>HardDelete&lt;T&gt;()</c>; otherwise a real delete. Properties edited before <c>Remove()</c> are saved with
/// it (the created fields stay protected).</item>
/// </list>
/// The user is <see cref="ICurrentUserProvider{TId}"/>'s, else the system user; the time is the <see cref="TimeProvider"/>'s local time.
/// </summary>
/// <typeparam name="TId">The user key type.</typeparam>
public sealed class AuditInterceptor< TId > : SaveChangesInterceptor, IAuditStamper
    where TId : struct, IEquatable<TId>
{
    private readonly AuditOptions<TId>          _options;
    private readonly ICurrentUserProvider<TId>? _currentUser;


    /// <summary>Creates the interceptor.</summary>
    /// <param name="options">The settings; <see cref="AuditOptions{TId}.SystemUser"/> must have been called.</param>
    /// <param name="currentUser">The current user; <see langword="null"/> stamps the system user always.</param>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">No system user is set.</exception>
    public AuditInterceptor( AuditOptions<TId> options, ICurrentUserProvider<TId>? currentUser = null )
    {
        ArgumentNullException.ThrowIfNull( options );

        options.Validate();

        _options     = options;
        _currentUser = currentUser;
    }


    Type IAuditStamper.IdType => typeof( TId );


    /// <inheritdoc />
    public override InterceptionResult<int> SavingChanges( DbContextEventData eventData, InterceptionResult<int> result )
    {
        ArgumentNullException.ThrowIfNull( eventData );

        if ( eventData.Context is { } context ) { Apply( context ); }


        return result;
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync( DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default )
    {
        ArgumentNullException.ThrowIfNull( eventData );

        if ( eventData.Context is { } context ) { Apply( context ); }


        return ValueTask.FromResult( result );
    }


    AuditStamp IAuditStamper.Stamp() => Stamp();

    bool IAuditStamper.IsHardDelete( Type entityType ) => _options.IsHardDelete( entityType );


    private AuditStamp Stamp()
    {
        var now = _options.TimeProvider.GetLocalNow().DateTime;

        return _currentUser?.Id is { } id
                   ? new AuditStamp( now, id, _currentUser.Name ?? id.ToString() ?? string.Empty )
                   : new AuditStamp( now, _options.SystemUserId!.Value, _options.SystemUserName! );
    }

    private void Apply( DbContext context )
    {
        // Entries() runs DetectChanges first; materialise, because soft deletes change states while we walk.
        var entries = context.ChangeTracker.Entries().Where( e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted ).ToList();

        if ( entries.Count == 0 ) { return; }


        var stamp   = Stamp();
        var hasUser = _currentUser?.Id is not null;

        foreach ( var entry in entries )
        {
            var map = AuditMap.For( entry.Metadata.ClrType );

            if ( map.IsEmpty ) { continue; }


            switch ( entry.State )
            {
                case EntityState.Added:
                    Set( entry, map, AuditRole.CreatedDate, stamp.Now );

                    if ( hasUser ) { SetCreator( entry, map, stamp.UserId, stamp.UserName ); }
                    else { KeepOrSetCreator( entry, map, stamp ); }

                    break;

                case EntityState.Modified:
                    Keep( entry, map, AuditRole.CreatedDate, AuditRole.CreatedById, AuditRole.CreatedByUser,
                          AuditRole.SoftDeleteFlag, AuditRole.DeletedDate, AuditRole.DeletedById, AuditRole.DeletedByUser );

                    Set( entry, map, AuditRole.UpdatedDate, stamp.Now );
                    Set( entry, map, AuditRole.UpdatedById, stamp.UserId );
                    Set( entry, map, AuditRole.UpdatedByUser, stamp.UserName );

                    break;

                case EntityState.Deleted when map.SoftDeleteFlag is not null && Mapped( entry, map.SoftDeleteFlag.Name ) && !_options.IsHardDelete( map.Type ):
                    SoftDelete( context, entry, map, stamp );

                    break;
            }
        }
    }

    private void SetCreator( EntityEntry entry, AuditMap map, object userId, string userName )
    {
        Set( entry, map, AuditRole.CreatedById, userId );
        Set( entry, map, AuditRole.CreatedByUser, userName );
    }

    // No current user: a creator the app already set (e.g. a background job) is kept; a missing id is the system user's, a missing
    // name is the kept id's text, else the system user's.
    private void KeepOrSetCreator( EntityEntry entry, AuditMap map, AuditStamp stamp )
    {
        var id   = Current( entry, map, AuditRole.CreatedById );
        var name = Current( entry, map, AuditRole.CreatedByUser ) as string;

        var keepId = id is not null && !Equals( id, default( TId ) );

        string creatorName;

        if ( !string.IsNullOrEmpty( name ) ) { creatorName = name; }
        else if ( keepId ) { creatorName = Convert.ToString( id, CultureInfo.InvariantCulture ) ?? string.Empty; }
        else { creatorName = stamp.UserName; }


        SetCreator( entry, map, keepId ? id! : stamp.UserId, creatorName );
    }

    private void SoftDelete( DbContext context, EntityEntry entry, AuditMap map, AuditStamp stamp )
    {
        // Edits made before Remove() are saved with the soft delete; the created fields stay protected.
        var edited = entry.Properties
                          .Where( p => !p.Metadata.IsPrimaryKey() && !p.Metadata.GetValueComparer().Equals( p.CurrentValue, p.OriginalValue ) )
                          .Select( p => p.Metadata.Name )
                          .ToList();

        // Unchanged first, so only the delete fields and the edited ones are written (not every column).
        entry.State = EntityState.Unchanged;

        foreach ( var name in edited ) { entry.Property( name ).IsModified = true; }

        Keep( entry, map, AuditRole.CreatedDate, AuditRole.CreatedById, AuditRole.CreatedByUser );

        Set( entry, map, AuditRole.SoftDeleteFlag, true );
        Set( entry, map, AuditRole.DeletedDate, stamp.Now );
        Set( entry, map, AuditRole.DeletedById, stamp.UserId );
        Set( entry, map, AuditRole.DeletedByUser, stamp.UserName );


        // Owned dependents were marked Deleted with their owner; they stay with the soft-deleted row.
        foreach ( var navigation in entry.Navigations.Where( n => n.Metadata.TargetEntityType.IsOwned() ) )
        {
            var owned = navigation switch
                            {
                                ReferenceEntry reference   => reference.CurrentValue is null ? [] : [ reference.CurrentValue ],
                                CollectionEntry collection => collection.CurrentValue?.Cast<object>().ToArray() ?? [],
                                _                          => []
                            };

            foreach ( var dependent in owned.Select( context.Entry ).Where( d => d.State == EntityState.Deleted ) ) { dependent.State = EntityState.Unchanged; }
        }
    }

    private void Set( EntityEntry entry, AuditMap map, AuditRole role, object value )
    {
        if ( map[ role ] is not { } property || !Mapped( entry, property.Name ) ) { return; }

        if ( role is AuditRole.CreatedById or AuditRole.UpdatedById or AuditRole.DeletedById ) { ( (IAuditStamper) this ).CheckIdType( map.Type, property ); }


        entry.Property( property.Name ).CurrentValue = value;
    }

    private static void Keep( EntityEntry entry, AuditMap map, params AuditRole[] roles )
    {
        foreach ( var role in roles )
        {
            if ( map[ role ] is not { } property || !Mapped( entry, property.Name ) ) { continue; }


            var value = entry.Property( property.Name );

            if ( !value.IsModified ) { continue; }


            value.CurrentValue = value.OriginalValue;
            value.IsModified   = false;
        }
    }

    private static object? Current( EntityEntry entry, AuditMap map, AuditRole role )
        => map[ role ] is { } property && Mapped( entry, property.Name ) ? entry.Property( property.Name ).CurrentValue : null;

    private static bool Mapped( EntityEntry entry, string propertyName ) => entry.Metadata.FindProperty( propertyName ) is not null;
}
