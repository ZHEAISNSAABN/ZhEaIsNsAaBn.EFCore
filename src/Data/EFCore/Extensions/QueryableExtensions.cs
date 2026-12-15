using System.Collections;
using System.Reflection;
using LinqKit;

// ReSharper disable once CheckNamespace
namespace Microsoft.EntityFrameworkCore;

/// <summary>Optional-filter helpers for <see cref="IQueryable{T}"/>: a filter is skipped when its value is empty.</summary>
public static class QueryableExtensions
{
    private static readonly MethodInfo _stringContains = typeof( string ).GetMethod( nameof( string.Contains ), [ typeof( string ) ] )!;

    private static readonly MethodInfo _enumerableContains = typeof( Enumerable ).GetMethods()
                                                                                 .First( m => string.Equals( m.Name, nameof( Enumerable.Contains ), StringComparison.Ordinal ) && m.GetParameters().Length == 2 );


    /// <summary>Keeps rows whose <paramref name="selector"/> value is in <paramref name="values"/>; no filter when <paramref name="values"/> is null or empty.</summary>
    /// <typeparam name="TEntity">The row type.</typeparam>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="source">The query.</param>
    /// <param name="values">The allowed values.</param>
    /// <param name="selector">The property to test.</param>
    /// <returns>The filtered query.</returns>
    public static IQueryable<TEntity> FilterIfAny< TEntity, TValue >( this IQueryable<TEntity> source, ICollection<TValue>? values, Expression<Func<TEntity, TValue>> selector )
    {
        ArgumentNullException.ThrowIfNull( selector );

        if ( values is not { Count: > 0 } ) { return source; }


        var contains = Expression.Call( Expression.Constant( values ), typeof( ICollection<TValue> ).GetMethod( nameof( ICollection<TValue>.Contains ) )!, selector.Body );


        return source.Where( Expression.Lambda<Func<TEntity, bool>>( contains, selector.Parameters ) );
    }

    /// <summary>Keeps rows whose <paramref name="selector"/> value equals <paramref name="value"/>; no filter when it is null or blank text.</summary>
    /// <typeparam name="TEntity">The row type.</typeparam>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="source">The query.</param>
    /// <param name="value">The value.</param>
    /// <param name="selector">The property to test.</param>
    /// <returns>The filtered query.</returns>
    public static IQueryable<TEntity> FilterIfAny< TEntity, TValue >( this IQueryable<TEntity> source, TValue? value, Expression<Func<TEntity, TValue>> selector )
    {
        ArgumentNullException.ThrowIfNull( selector );

        if ( value is null || value is string text && string.IsNullOrWhiteSpace( text ) ) { return source; }


        var equal = Expression.Equal( selector.Body, Expression.Constant( value, typeof( TValue ) ) );


        return source.Where( Expression.Lambda<Func<TEntity, bool>>( equal, selector.Parameters ) );
    }

    /// <summary>
    /// Keeps rows where any mapped request value (that isn't blank) equals its column (OR). When every value is blank,
    /// no rows are returned.
    /// </summary>
    /// <typeparam name="TEntity">The row type.</typeparam>
    /// <typeparam name="TRequest">The request type.</typeparam>
    /// <param name="query">The query.</param>
    /// <param name="request">The request holding the values.</param>
    /// <param name="mappings">Pairs of request value getter and column selector.</param>
    /// <returns>The filtered query.</returns>
    public static IQueryable<TEntity> FilterAnyOrNone< TEntity, TRequest >(
            this IQueryable<TEntity> query, TRequest request,
            IEnumerable<(Func<TRequest, string> getValue, Expression<Func<TEntity, string>> selector)> mappings
        )
    {
        ArgumentNullException.ThrowIfNull( mappings );

        var conditions = new List<Expression<Func<TEntity, bool>>>();


        foreach ( var (getValue, selector) in mappings )
        {
            var value = getValue( request );

            if ( string.IsNullOrWhiteSpace( value ) ) { continue; }


            conditions.Add( Expression.Lambda<Func<TEntity, bool>>( Expression.Equal( selector.Body, Expression.Constant( value ) ), selector.Parameters ) );
        }


        if ( conditions.Count == 0 ) { return query.Where( _ => false ); }


        Expression<Func<TEntity, bool>> none = PredicateBuilder.New<TEntity>( false );


        return query.Where( conditions.Aggregate( none, ( predicate, condition ) => predicate.Or( condition ) ) );
    }

    /// <summary>Keeps rows whose text <paramref name="selector"/> contains <paramref name="value"/>; no filter when it is null or blank.</summary>
    /// <typeparam name="TEntity">The row type.</typeparam>
    /// <typeparam name="TValue">The selected type (text).</typeparam>
    /// <param name="source">The query.</param>
    /// <param name="value">The text to look for.</param>
    /// <param name="selector">The text property.</param>
    /// <returns>The filtered query.</returns>
    public static IQueryable<TEntity> FilterIfAnyContains< TEntity, TValue >( this IQueryable<TEntity> source, string? value, Expression<Func<TEntity, TValue>> selector )
    {
        ArgumentNullException.ThrowIfNull( selector );

        if ( string.IsNullOrWhiteSpace( value ) ) { return source; }


        var contains = Expression.Call( selector.Body, _stringContains, Expression.Constant( value ) );


        return source.Where( Expression.Lambda<Func<TEntity, bool>>( contains, selector.Parameters ) );
    }

    /// <summary>Keeps rows whose property <paramref name="propertyName"/> equals <paramref name="value"/> (nullable properties must have a value).</summary>
    /// <typeparam name="T">The row type.</typeparam>
    /// <param name="source">The query.</param>
    /// <param name="propertyName">The property name.</param>
    /// <param name="value">The value, converted to the property type.</param>
    /// <returns>The filtered query.</returns>
    /// <exception cref="ArgumentException"><typeparamref name="T"/> has no property <paramref name="propertyName"/>.</exception>
    public static IQueryable<T> WhereEquals< T >( this IQueryable<T> source, string propertyName, object value )
    {
        var (parameter, property, valueType, isNullable) = Property<T>( propertyName );
        var constant                                      = Expression.Constant( Convert.ChangeType( value, valueType, CultureInfo.InvariantCulture ), valueType );


        Expression body = isNullable
                              ? Expression.AndAlso( Expression.Property( property, "HasValue" ), Expression.Equal( Expression.Property( property, "Value" ), constant ) )
                              : Expression.Equal( property, constant );


        return source.Where( Expression.Lambda<Func<T, bool>>( body, parameter ) );
    }

    /// <summary>Keeps rows whose property <paramref name="propertyName"/> is one of <paramref name="values"/>.</summary>
    /// <typeparam name="T">The row type.</typeparam>
    /// <param name="source">The query.</param>
    /// <param name="propertyName">The property name.</param>
    /// <param name="values">The values, converted to the property type.</param>
    /// <returns>The filtered query.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="values"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><typeparamref name="T"/> has no property <paramref name="propertyName"/>.</exception>
    public static IQueryable<T> WhereIn< T >( this IQueryable<T> source, string propertyName, IEnumerable<object> values )
    {
        ArgumentNullException.ThrowIfNull( values );

        var (parameter, property, valueType, isNullable) = Property<T>( propertyName );
        var typedValues                                   = (IList) Activator.CreateInstance( typeof( List<> ).MakeGenericType( valueType ) )!;


        foreach ( var item in values ) { typedValues.Add( Convert.ChangeType( item, valueType, CultureInfo.InvariantCulture ) ); }


        var        contains = _enumerableContains.MakeGenericMethod( valueType );
        var        list     = Expression.Constant( typedValues );
        Expression body     = isNullable
                                  ? Expression.AndAlso( Expression.Property( property, "HasValue" ), Expression.Call( contains, list, Expression.Property( property, "Value" ) ) )
                                  : Expression.Call( contains, list, property );


        return source.Where( Expression.Lambda<Func<T, bool>>( body, parameter ) );
    }


    private static (ParameterExpression Parameter, MemberExpression Property, Type ValueType, bool IsNullable) Property< T >( string propertyName )
    {
        var propertyInfo = typeof( T ).GetProperty( propertyName ) ?? throw new ArgumentException( $"Property '{propertyName}' not found on type '{typeof( T ).Name}'.", nameof( propertyName ) );
        var parameter    = Expression.Parameter( typeof( T ), "x" );
        var underlying   = Nullable.GetUnderlyingType( propertyInfo.PropertyType );


        return ( parameter, Expression.Property( parameter, propertyInfo ), underlying ?? propertyInfo.PropertyType, underlying is not null );
    }
}
