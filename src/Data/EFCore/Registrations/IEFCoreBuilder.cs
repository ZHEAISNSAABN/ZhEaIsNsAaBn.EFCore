namespace ZhEaIsNsAaBn.EFCore;

/// <summary>
/// Fluent registration for EF Core contexts. Methods only record choices; nothing is added to the service collection
/// until <see cref="Build"/>.
/// </summary>
public interface IEFCoreBuilder
{
    /// <summary>Adds every recorded registration to the service collection. Calling it again adds nothing new.</summary>
    /// <returns>The service collection.</returns>
    IServiceCollection Build();

    /// <summary>Records a context to register. Without an <c>As*</c> call it is registered as scoped.</summary>
    /// <typeparam name="TDbContext">The context type.</typeparam>
    /// <param name="dbContextOptionsBuilder">Configures the context options, e.g. <c>o =&gt; o.UseSqlServer( connectionString )</c>; add the provider with <c>.WithSqlServer()</c>.</param>
    /// <returns>The builder for this context.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="dbContextOptionsBuilder"/> is <see langword="null"/>.</exception>
    IEFCoreBuilder<TDbContext> WithDbContext< TDbContext >( Action<DbContextOptionsBuilder> dbContextOptionsBuilder )
        where TDbContext : DbContext;
}
