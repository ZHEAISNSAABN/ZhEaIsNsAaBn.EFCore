using System.Reflection;
#if NET8_0
using System.Runtime.CompilerServices;
#endif
using Microsoft.EntityFrameworkCore.Query;

// ReSharper disable once CheckNamespace
namespace Microsoft.EntityFrameworkCore;

/// <summary>
/// The columns an <c>AuditedExecuteUpdate[Async]</c> sets, besides the audit fields. One shape for both EF versions: EF 9 takes an
/// expression over <c>SetPropertyCalls&lt;T&gt;</c>, EF 10 an <c>Action&lt;UpdateSettersBuilder&lt;T&gt;&gt;</c>; this type builds either.
/// </summary>
/// <typeparam name="TEntity">The entity type.</typeparam>
public sealed class AuditedUpdateSetters< TEntity >
    where TEntity : class
{
#if NET10_0_OR_GREATER
    private readonly List<Action<UpdateSettersBuilder<TEntity>>> _setters = [];
#else
    private readonly List<Func<Expression, Expression>> _setters = [];
#endif


    internal AuditedUpdateSetters() { }


    /// <summary>Sets <paramref name="property"/> to <paramref name="value"/> (sent as a parameter).</summary>
    /// <typeparam name="TProperty">The property type.</typeparam>
    /// <param name="property">The property, e.g. <c>o =&gt; o.Status</c>.</param>
    /// <param name="value">The new value.</param>
    /// <returns>These setters.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="property"/> is <see langword="null"/>.</exception>
    public AuditedUpdateSetters<TEntity> SetProperty< TProperty >( Expression<Func<TEntity, TProperty>> property, TProperty value )
    {
        ArgumentNullException.ThrowIfNull( property );

#if NET10_0_OR_GREATER
        _setters.Add( builder => builder.SetProperty( property, value ) );
#else
        // A field of a constant box, so EF sends a parameter instead of inlining a literal.
        Expression boxed = Expression.Field( Expression.Constant( new StrongBox<TProperty>( value ) ), nameof( StrongBox<TProperty>.Value ) );

        _setters.Add( calls => Expression.Call( calls, Ef9.SetValue.MakeGenericMethod( typeof( TProperty ) ), property, boxed ) );
#endif

        return this;
    }

    /// <summary>Sets <paramref name="property"/> from an expression over the row, e.g. <c>o =&gt; o.Count + 1</c>.</summary>
    /// <typeparam name="TProperty">The property type.</typeparam>
    /// <param name="property">The property.</param>
    /// <param name="value">The value expression.</param>
    /// <returns>These setters.</returns>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    public AuditedUpdateSetters<TEntity> SetProperty< TProperty >( Expression<Func<TEntity, TProperty>> property, Expression<Func<TEntity, TProperty>> value )
    {
        ArgumentNullException.ThrowIfNull( property );
        ArgumentNullException.ThrowIfNull( value );

#if NET10_0_OR_GREATER
        _setters.Add( builder => builder.SetProperty( property, value ) );
#else
        _setters.Add( calls => Expression.Call( calls, Ef9.SetExpression.MakeGenericMethod( typeof( TProperty ) ), property, value ) );
#endif

        return this;
    }


    /// <summary>Adds <c>row.Property = value</c> for an audit column whose type is only known at run time.</summary>
    internal void SetAuditValue( PropertyInfo property, object? value )
    {
        var row    = Expression.Parameter( typeof( TEntity ), "e" );
        var lambda = Expression.Lambda( typeof( Func<,> ).MakeGenericType( typeof( TEntity ), property.PropertyType ), Expression.Property( row, property ), row );

        SetValueMethod.MakeGenericMethod( property.PropertyType ).Invoke( this, [ lambda, value ] );
    }

    internal int Count => _setters.Count;

#if NET10_0_OR_GREATER
    internal int Execute( IQueryable<TEntity> query ) => query.ExecuteUpdate( Apply );

    internal Task<int> ExecuteAsync( IQueryable<TEntity> query, CancellationToken cancellationToken ) => query.ExecuteUpdateAsync( Apply, cancellationToken );

    private void Apply( UpdateSettersBuilder<TEntity> builder )
    {
        foreach ( var setter in _setters ) { setter( builder ); }
    }
#else
    internal int Execute( IQueryable<TEntity> query ) => query.ExecuteUpdate( Build() );

    internal Task<int> ExecuteAsync( IQueryable<TEntity> query, CancellationToken cancellationToken ) => query.ExecuteUpdateAsync( Build(), cancellationToken );

    private Expression<Func<SetPropertyCalls<TEntity>, SetPropertyCalls<TEntity>>> Build()
    {
        var        calls = Expression.Parameter( typeof( SetPropertyCalls<TEntity> ), "s" );
        Expression body  = calls;

        foreach ( var setter in _setters ) { body = setter( body ); }


        return Expression.Lambda<Func<SetPropertyCalls<TEntity>, SetPropertyCalls<TEntity>>>( body, calls );
    }

    // The two EF 9 SetPropertyCalls<T>.SetProperty<P> overloads: ( Func<T, P>, P ) and ( Func<T, P>, Func<T, P> ).
    [ System.Diagnostics.CodeAnalysis.SuppressMessage( "Design", "S2743:Static fields should not be used in generic types", Justification = "Per-entity cache on purpose: SetPropertyCalls<TEntity>.SetProperty is a different method for each entity type." ) ]
    private static class Ef9
    {
        internal static readonly MethodInfo SetValue = Find( valueIsExpression: false );

        internal static readonly MethodInfo SetExpression = Find( valueIsExpression: true );


        private static MethodInfo Find( bool valueIsExpression )
            => typeof( SetPropertyCalls<TEntity> ).GetMethods()
                                                  .Single( m => string.Equals( m.Name, nameof( SetPropertyCalls<TEntity>.SetProperty ), StringComparison.Ordinal ) && m.IsGenericMethodDefinition
                                                                && m.GetParameters().Length == 2
                                                                && m.GetParameters()[ 1 ].ParameterType.IsGenericParameter != valueIsExpression );
    }
#endif

    private static readonly MethodInfo SetValueMethod = typeof( AuditedUpdateSetters<TEntity> ).GetMethods()
                                                                                                   .Single( m => string.Equals( m.Name, nameof( SetProperty ), StringComparison.Ordinal )
                                                                                                                 && m.GetParameters()[ 1 ].ParameterType.IsGenericParameter );
}
