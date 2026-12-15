using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using Microsoft.EntityFrameworkCore.Query;

namespace ZhEaIsNsAaBn.EFCore;

internal sealed class SoftDeleteQueryFilterConvention : IModelFinalizingConvention
{
#if NET10_0_OR_GREATER
    // The named filter (EF 10): IgnoreQueryFilters( [ SoftDeleteQueryFilterConvention.FilterKey ] ) ignores only this one.
    internal const string FilterKey = "ZhEaIsNsAaBn.SoftDelete";
#endif


    public void ProcessModelFinalizing( IConventionModelBuilder modelBuilder, IConventionContext<IConventionModelBuilder> context )
    {
        ArgumentNullException.ThrowIfNull( modelBuilder );

        foreach ( var entityType in modelBuilder.Metadata.GetEntityTypes().Where( t => t.BaseType is null && !t.IsOwned() && !t.HasSharedClrType ).ToList() )
        {
            if ( AuditMap.For( entityType.ClrType ).SoftDeleteFlag is not { } flag || entityType.FindProperty( flag.Name ) is null ) { continue; }


            var entity = Expression.Parameter( entityType.ClrType, "e" );
            var filter = Expression.Lambda( Expression.Not( Expression.Property( entity, flag ) ), entity );

            Apply( entityType, filter );
        }
    }


#if NET10_0_OR_GREATER
    private static void Apply( IConventionEntityType entityType, LambdaExpression filter )
    {
        // EF 10 doesn't mix an unnamed filter with named ones: join an existing unnamed filter, else add ours by name.
        if ( entityType.FindDeclaredQueryFilter( null ) is { Expression: { } existing } )
        {
            entityType.SetQueryFilter( And( existing, filter ) );

            return;
        }

        entityType.SetQueryFilter( FilterKey, filter );
    }
#else
    private static void Apply( IConventionEntityType entityType, LambdaExpression filter )
        => entityType.SetQueryFilter( entityType.GetQueryFilter() is { } existing ? And( existing, filter ) : filter );
#endif

    private static LambdaExpression And( LambdaExpression existing, LambdaExpression filter )
    {
        var body = ReplacingExpressionVisitor.Replace( filter.Parameters[ 0 ], existing.Parameters[ 0 ], filter.Body );

        return Expression.Lambda( Expression.AndAlso( existing.Body, body ), existing.Parameters );
    }
}
