namespace ZhEaIsNsAaBn.EFCore;

/// <summary>
/// Records how <typeparamref name="TDbContext"/> and its <see cref="IDbContextProvider{TDbContext}"/> are registered.
/// The last <c>As*</c> call wins; registration happens in <see cref="IEFCoreBuilder.Build"/>.
/// </summary>
/// <typeparam name="TDbContext">The context type.</typeparam>
public interface IEFCoreBuilder< TDbContext > : IEFCoreBuilder
    where TDbContext : DbContext
{
    /// <summary>The service collection the registrations go to (for extension authors; prefer the builder methods).</summary>
    IServiceCollection Services { get; }

    /// <summary>Registers the context with <c>AddDbContext</c> and the provider with the same lifetime.</summary>
    /// <param name="contextLifetime">The lifetime of the context and the provider.</param>
    /// <returns>This builder.</returns>
    IEFCoreBuilder<TDbContext> AsCustom( ServiceLifetime contextLifetime );

    /// <summary>
    /// Registers a pooled <see cref="IDbContextFactory{TContext}"/> and a scoped provider that takes its contexts from it.
    /// Required for <c>GetDbContext( singleInstance: false )</c>.
    /// </summary>
    /// <param name="poolSize">The maximum number of pooled contexts.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="poolSize"/> is not positive.</exception>
    IEFCoreBuilder<TDbContext> AsFactoryPool( int poolSize = 1024 );

    /// <summary>Same as <c>AsCustom( ServiceLifetime.Scoped )</c>: one context per request.</summary>
    /// <returns>This builder.</returns>
    IEFCoreBuilder<TDbContext> AsScoped();

    /// <summary>
    /// Records an extra options action for this context only, run after the <c>WithDbContext</c> action in every mode
    /// (scoped, custom, factory pool). For provider packages, e.g. <c>WithSqlServer()</c>. Applied in <see cref="IEFCoreBuilder.Build"/>.
    /// </summary>
    /// <param name="configure">Configures the context options.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="configure"/> is <see langword="null"/>.</exception>
    IEFCoreBuilder<TDbContext> ConfigureDbContextOptions( Action<DbContextOptionsBuilder> configure );

    /// <summary>
    /// Same as <see cref="ConfigureDbContextOptions(Action{DbContextOptionsBuilder})"/>, with the service provider EF Core passes to the options
    /// action: the request scope for scoped / custom contexts, the <b>root</b> provider for <c>AsFactoryPool()</c> (options are built once
    /// and shared by every pooled context, so resolve singletons only).
    /// </summary>
    /// <param name="configure">Configures the context options.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="configure"/> is <see langword="null"/>.</exception>
    IEFCoreBuilder<TDbContext> ConfigureDbContextOptions( Action<IServiceProvider, DbContextOptionsBuilder> configure );

    /// <summary>
    /// Records auditing for this context: an <see cref="AuditInterceptor{TId}"/> with these options and the
    /// <see cref="ICurrentUserProvider{TId}"/> from DI (none registered -> the system user). Added in <see cref="IEFCoreBuilder.Build"/>
    /// in every mode; with <c>AsFactoryPool()</c> the provider must be a singleton reading ambient state. Called again, the last call wins.
    /// </summary>
    /// <typeparam name="TId">The user key type.</typeparam>
    /// <param name="configure">Sets the system user (required), hard-delete types and the clock.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="configure"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="configure"/> didn't set a system user.</exception>
    IEFCoreBuilder<TDbContext> WithAuditing< TId >( Action<AuditOptions<TId>> configure )
        where TId : struct, IEquatable<TId>;

    /// <summary>
    /// Records the soft-delete query filter for this context (see <c>UseSoftDeleteFilter()</c>): rows whose flag is set are hidden until
    /// <c>IgnoreQueryFilters()</c>. Added in <see cref="IEFCoreBuilder.Build"/>.
    /// </summary>
    /// <returns>This builder.</returns>
    IEFCoreBuilder<TDbContext> WithSoftDeleteFilter();
}
