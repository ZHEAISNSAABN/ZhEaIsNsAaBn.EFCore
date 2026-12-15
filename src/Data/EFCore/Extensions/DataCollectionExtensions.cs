using System.Reflection;

// ReSharper disable once CheckNamespace
namespace Microsoft.EntityFrameworkCore;

/// <summary>Sorting helpers for <see cref="IQueryable{T}"/> driven by request values.</summary>
public static class DataCollectionExtensions
{
    /// <summary>
    /// Sorts by the property or field named <paramref name="propertyName"/> (case-insensitive). The query is returned
    /// unsorted when the name is blank or <typeparamref name="T"/> has no such member, so a request value can be passed as is.
    /// </summary>
    /// <typeparam name="T">The row type.</typeparam>
    /// <param name="source">The query.</param>
    /// <param name="propertyName">The member to sort by.</param>
    /// <param name="dir">The direction; descending by default.</param>
    /// <returns>The sorted query.</returns>
    public static IQueryable<T> OrderByProperty< T >( this IQueryable<T> source, string? propertyName, OrderDirection? dir = OrderDirection.Descending )
    {
        ArgumentNullException.ThrowIfNull( source );

        if ( string.IsNullOrWhiteSpace( propertyName ) ) { return source; }


        const BindingFlags flags  = BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase;
        var                member = (MemberInfo?) typeof( T ).GetProperty( propertyName, flags ) ?? typeof( T ).GetField( propertyName, flags );

        if ( member is null ) { return source; }


        var parameter = Expression.Parameter( typeof( T ), "x" );
        var selector  = Expression.MakeMemberAccess( parameter, member );
        var method    = dir == OrderDirection.Descending ? nameof( Queryable.OrderByDescending ) : nameof( Queryable.OrderBy );


        var call = Expression.Call( typeof( Queryable ), method, [ typeof( T ), selector.Type ], source.Expression,
                                    Expression.Quote( Expression.Lambda( selector, parameter ) ) );


        return source.Provider.CreateQuery<T>( call );
    }

    /// <summary>Sorts the rows themselves (for queries of simple values).</summary>
    /// <typeparam name="T">The row type.</typeparam>
    /// <param name="source">The query.</param>
    /// <param name="dir">The direction; ascending by default.</param>
    /// <returns>The sorted query.</returns>
    public static IQueryable<T> OrderByDirection< T >( this IQueryable<T> source, OrderDirection? dir = OrderDirection.Ascending )
        => dir == OrderDirection.Descending ? source.OrderByDescending( x => x ) : source.OrderBy( x => x );
}
