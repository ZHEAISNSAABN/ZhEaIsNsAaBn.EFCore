using System.Collections.Concurrent;
using System.Reflection;

namespace ZhEaIsNsAaBn.EFCore;

/// <summary>
/// Which property of an entity type plays which audit role: from the Domain attributes (<c>[CreatedDate]</c>, <c>[SoftDeleteFlag]</c>, ...)
/// first, then from the Domain interfaces (<see cref="IBaseTrackableEntity"/>, <see cref="IBaseTransactionEntity{TId}"/>,
/// <see cref="IDeletableEntity{TId}"/>). Built once per CLR type.
/// </summary>
internal sealed class AuditMap
{
    private static readonly ConcurrentDictionary<Type, AuditMap> Cache = new();

    private static readonly (Type Attribute, AuditRole Role)[] Attributes =
    [
        ( typeof( SoftDeleteFlagAttribute ), AuditRole.SoftDeleteFlag ), ( typeof( DeletedDateAttribute ), AuditRole.DeletedDate ),
        ( typeof( DeletedByIdAttribute ), AuditRole.DeletedById ), ( typeof( DeletedByUserAttribute ), AuditRole.DeletedByUser ),
        ( typeof( CreatedDateAttribute ), AuditRole.CreatedDate ), ( typeof( CreatedByIdAttribute ), AuditRole.CreatedById ),
        ( typeof( CreatedByUserAttribute ), AuditRole.CreatedByUser ), ( typeof( UpdatedDateAttribute ), AuditRole.UpdatedDate ),
        ( typeof( UpdatedByIdAttribute ), AuditRole.UpdatedById ), ( typeof( UpdatedByUserAttribute ), AuditRole.UpdatedByUser )
    ];

    private readonly PropertyInfo?[] _properties;


    private AuditMap( Type type, PropertyInfo?[] properties )
    {
        Type        = type;
        _properties = properties;
    }


    public Type Type { get; }

    public bool IsEmpty => _properties.All( p => p is null );

    public PropertyInfo? SoftDeleteFlag => this[ AuditRole.SoftDeleteFlag ];

    public PropertyInfo? this[ AuditRole role ] => _properties[ (int) role ];


    public static AuditMap For( Type type ) => Cache.GetOrAdd( type, Build );


    private static AuditMap Build( Type type )
    {
        var properties = new PropertyInfo?[ Enum.GetValues<AuditRole>().Length ];
        var candidates = type.GetProperties( BindingFlags.Public | BindingFlags.Instance );


        ScanAttributes( type, candidates, properties );


        if ( typeof( IBaseTrackableEntity ).IsAssignableFrom( type ) )
        {
            Fill( AuditRole.CreatedDate, nameof( IBaseTrackableEntity.CreatedDate ) );
            Fill( AuditRole.UpdatedDate, nameof( IBaseTrackableEntity.UpdatedDate ) );
        }

        if ( Implements( type, typeof( IBaseTransactionEntity<> ) ) )
        {
            Fill( AuditRole.CreatedById, nameof( IBaseTransactionEntity<int>.CreatedById ) );
            Fill( AuditRole.CreatedByUser, nameof( IBaseTransactionEntity<int>.CreatedByUser ) );
            Fill( AuditRole.UpdatedById, nameof( IBaseTransactionEntity<int>.UpdatedById ) );
            Fill( AuditRole.UpdatedByUser, nameof( IBaseTransactionEntity<int>.UpdatedByUser ) );
        }

        if ( Implements( type, typeof( IDeletableEntity<> ) ) )
        {
            Fill( AuditRole.SoftDeleteFlag, nameof( IDeletableEntity<int>.IsDeleted ) );
            Fill( AuditRole.DeletedDate, nameof( IDeletableEntity<int>.DeletedDate ) );
            Fill( AuditRole.DeletedById, nameof( IDeletableEntity<int>.DeletedById ) );
            Fill( AuditRole.DeletedByUser, nameof( IDeletableEntity<int>.DeletedByUser ) );
        }


        var map = new AuditMap( type, properties );
        map.Check();

        return map;


        // An attribute wins over the interface property of the same role.
        void Fill( AuditRole role, string name ) => properties[ (int) role ] ??= candidates.FirstOrDefault( p => string.Equals( p.Name, name, StringComparison.Ordinal ) && p.CanWrite );
    }

    // Attributes win over the interface properties filled afterwards.
    private static void ScanAttributes( Type type, PropertyInfo[] candidates, PropertyInfo?[] properties )
    {
        foreach ( var property in candidates )
        {
            foreach ( var (attribute, role) in Attributes )
            {
                if ( !Attribute.IsDefined( property, attribute, inherit: true ) ) { continue; }

                if ( properties[ (int) role ] is { } other && !string.Equals( other.Name, property.Name, StringComparison.Ordinal ) )
                {
                    throw new InvalidOperationException( $"{type.Name} has two {role} properties: {other.Name} and {property.Name}." );
                }

                properties[ (int) role ] = property;
            }
        }
    }

    private static bool Implements( Type type, Type openInterface )
        => type.GetInterfaces().Any( i => i.IsGenericType && i.GetGenericTypeDefinition() == openInterface );

    private void Check()
    {
        Require( AuditRole.SoftDeleteFlag, t => t == typeof( bool ), "bool" );

        foreach ( var role in new[] { AuditRole.CreatedDate, AuditRole.UpdatedDate, AuditRole.DeletedDate } )
        {
            Require( role, t => t == typeof( DateTime ) || t == typeof( DateTime? ), "DateTime or DateTime?" );
        }

        foreach ( var role in new[] { AuditRole.CreatedByUser, AuditRole.UpdatedByUser, AuditRole.DeletedByUser } )
        {
            Require( role, t => t == typeof( string ), "string" );
        }


        void Require( AuditRole role, Func<Type, bool> valid, string expected )
        {
            if ( this[ role ] is { } property && !valid( property.PropertyType ) )
            {
                throw new InvalidOperationException( $"{Type.Name}.{property.Name} ({role}) must be {expected}, not {property.PropertyType.Name}." );
            }
        }
    }
}
