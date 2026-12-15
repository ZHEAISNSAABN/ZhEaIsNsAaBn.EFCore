namespace ZhEaIsNsAaBn.EFCore;

/// <summary>Builds the base query for the read helpers: entity set, includes, and tracking choice.</summary>
internal static class IncludeExtensions
{
    internal static IQueryable<TEntity> Query< TEntity >(
            this DbContext dbContext, bool tracking, string[]? includeStrings = null, params Expression<Func<TEntity, object>>[]? includes
        )
        where TEntity : class
    {
        ArgumentNullException.ThrowIfNull( dbContext );

        IQueryable<TEntity> query = dbContext.Set<TEntity>();


        foreach ( var include in includes ?? [] ) { query = query.Include( include ); }


        foreach ( var include in includeStrings ?? [] ) { query = query.Include( include ); }


        return tracking ? query : query.AsNoTracking();
    }
}
