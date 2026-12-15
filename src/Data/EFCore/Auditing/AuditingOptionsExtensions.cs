using Microsoft.EntityFrameworkCore.Infrastructure;
using ZhEaIsNsAaBn.EFCore;

// ReSharper disable once CheckNamespace
namespace Microsoft.EntityFrameworkCore;

/// <summary>Auditing and the soft-delete filter for contexts registered without the Core builder.</summary>
public static class AuditingOptionsExtensions
{
    /// <summary>
    /// Adds an <see cref="AuditInterceptor{TId}"/> to this context. With the Core builder use <c>WithAuditing&lt;TId&gt;( ... )</c> instead,
    /// which takes the user provider from DI.
    /// </summary>
    /// <typeparam name="TId">The user key type.</typeparam>
    /// <param name="optionsBuilder">The context options builder.</param>
    /// <param name="configure">Sets the system user (required), hard-delete types and the clock.</param>
    /// <param name="currentUser">The current user (singleton / ambient); <see langword="null"/> always stamps the system user.</param>
    /// <returns>The same builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="optionsBuilder"/> or <paramref name="configure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="configure"/> didn't set a system user.</exception>
    /// <example><code>options.UseSqlServer( cs ).UseAuditing&lt;int&gt;( o =&gt; o.SystemUser( 1, "system" ), currentUser )</code></example>
    public static DbContextOptionsBuilder UseAuditing< TId >( this DbContextOptionsBuilder optionsBuilder, Action<AuditOptions<TId>> configure, ICurrentUserProvider<TId>? currentUser = null )
        where TId : struct, IEquatable<TId>
    {
        ArgumentNullException.ThrowIfNull( optionsBuilder );

        return optionsBuilder.AddInterceptors( new AuditInterceptor<TId>( AuditOptionsFrom( configure ), currentUser ) );
    }

    /// <summary>
    /// Hides soft-deleted rows: every root entity with a soft-delete flag (<c>IDeletableEntity</c> or <c>[SoftDeleteFlag]</c>) gets the query
    /// filter <c>!flag</c>, joined with any filter it already has. <c>IgnoreQueryFilters()</c> shows them again. With the Core builder use
    /// <c>WithSoftDeleteFilter()</c>.
    /// </summary>
    /// <param name="optionsBuilder">The context options builder.</param>
    /// <returns>The same builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="optionsBuilder"/> is <see langword="null"/>.</exception>
    public static DbContextOptionsBuilder UseSoftDeleteFilter( this DbContextOptionsBuilder optionsBuilder )
    {
        ArgumentNullException.ThrowIfNull( optionsBuilder );

        var extension = optionsBuilder.Options.FindExtension<SoftDeleteFilterOptionsExtension>() ?? new SoftDeleteFilterOptionsExtension();

        ( (IDbContextOptionsBuilderInfrastructure) optionsBuilder ).AddOrUpdateExtension( extension );


        return optionsBuilder;
    }


    /// <summary>Runs <paramref name="configure"/> on new options and checks them.</summary>
    internal static AuditOptions<TId> AuditOptionsFrom< TId >( Action<AuditOptions<TId>> configure )
        where TId : struct, IEquatable<TId>
    {
        ArgumentNullException.ThrowIfNull( configure );

        var options = new AuditOptions<TId>();

        configure( options );
        options.Validate();

        return options;
    }
}
