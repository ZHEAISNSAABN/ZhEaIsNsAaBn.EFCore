// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

/// <summary>Builder entry point of the SQL Server provider for ZhEaIsNsAaBn.EFCore.</summary>
public static class SqlServerEFCoreRegistration
{
    /// <summary>
    /// Gives the context of this builder (the most recent <c>WithDbContext&lt;T&gt;()</c>) the SQL Server handlers. Only records (B1):
    /// <c>Build()</c> adds <c>UseEFCoreSqlServer()</c> to that context's options in every mode (scoped, custom, factory pool).
    /// Other contexts are not affected. Calling it twice adds the handlers once.
    /// </summary>
    /// <example><code>services.AddEFCore().WithDbContext&lt;AppDbContext&gt;( o =&gt; o.UseSqlServer( cs ) ).WithSqlServer().AsFactoryPool( 8 ).Build();</code></example>
    /// <typeparam name="TDbContext">The context type.</typeparam>
    /// <param name="builder">The builder of the context.</param>
    /// <returns>The same builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static IEFCoreBuilder<TDbContext> WithSqlServer< TDbContext >( this IEFCoreBuilder<TDbContext> builder )
        where TDbContext : DbContext
    {
        ArgumentNullException.ThrowIfNull( builder );

        return builder.ConfigureDbContextOptions( options => options.UseEFCoreSqlServer() );
    }
}
