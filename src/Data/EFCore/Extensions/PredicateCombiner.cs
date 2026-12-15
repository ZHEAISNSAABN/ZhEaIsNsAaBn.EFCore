namespace ZhEaIsNsAaBn.EFCore;

/// <summary>
/// Combines predicate expressions into one, rebinding every condition onto a single shared
/// parameter so EF Core sees one translatable lambda. Internal on purpose: the public surface is
/// the filter helpers that use it, not a general predicate builder.
/// </summary>
internal static class PredicateCombiner
{
    /// <summary>
    /// ORs <paramref name="conditions"/> into a single predicate. One condition is returned
    /// as-is, unwrapped; the caller handles the empty case.
    /// </summary>
    internal static Expression<Func<TEntity, bool>> Or<TEntity>( IReadOnlyList<Expression<Func<TEntity, bool>>> conditions )
    {
        if ( conditions.Count == 1 ) { return conditions[ 0 ]; }


        var parameter = Expression.Parameter( typeof( TEntity ), "entity" );
        var body      = Rebind( conditions[ 0 ], parameter );

        for ( var i = 1; i < conditions.Count; i++ )
        {
            body = Expression.OrElse( body, Rebind( conditions[ i ], parameter ) );
        }


        return Expression.Lambda<Func<TEntity, bool>>( body, parameter );
    }

    private static Expression Rebind<TEntity>( Expression<Func<TEntity, bool>> condition, ParameterExpression parameter )
        => new ParameterRebinder( condition.Parameters[ 0 ], parameter ).Visit( condition.Body );

    /// <summary>
    /// Replaces exactly one parameter instance - the condition lambda's own - with the shared
    /// parameter. Identity comparison, never name or type: a nested lambda's parameter (an
    /// <c>Any(...)</c> over a collection property, say) is a different instance and stays bound
    /// to its own lambda, even when it shadows the outer name.
    /// </summary>
    private sealed class ParameterRebinder( ParameterExpression from, ParameterExpression to ) : ExpressionVisitor
    {
        protected override Expression VisitParameter( ParameterExpression node )
            => ReferenceEquals( node, from ) ? to : node;
    }
}
