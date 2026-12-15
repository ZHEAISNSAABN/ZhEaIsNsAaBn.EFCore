using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ZhEaIsNsAaBn.EFCore;

/// <summary>Records the registration mode of one context; <see cref="Register"/> runs when the root builder builds.</summary>
/// <typeparam name="TDbContext">The context type.</typeparam>
internal sealed class EFCoreBuilder< TDbContext > : IEFCoreBuilder<TDbContext>
    where TDbContext : DbContext
{
    private readonly Action<DbContextOptionsBuilder>                         _dbContextOptionsBuilder;
    private readonly List<Action<IServiceProvider, DbContextOptionsBuilder>> _extraOptions = [];
    private readonly EFCoreBuilder                                           _root;
    private          Action<IServiceProvider, DbContextOptionsBuilder>?      _auditing;
    private          ServiceLifetime                                         _contextLifetime = ServiceLifetime.Scoped;
    private          int?                                                    _poolSize;
    private          bool                                                    _softDeleteFilter;


    internal EFCoreBuilder( EFCoreBuilder root, Action<DbContextOptionsBuilder> dbContextOptionsBuilder )
    {
        _root                    = root;
        _dbContextOptionsBuilder = dbContextOptionsBuilder;
    }


    public IServiceCollection Services => _root.Services;


    public IEFCoreBuilder<TDbContext> AsCustom( ServiceLifetime contextLifetime )
    {
        _contextLifetime = contextLifetime;
        _poolSize        = null;

        return this;
    }

    public IEFCoreBuilder<TDbContext> AsFactoryPool( int poolSize = 1024 )
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero( poolSize );

        _poolSize = poolSize;

        return this;
    }

    public IEFCoreBuilder<TDbContext> AsScoped() => AsCustom( ServiceLifetime.Scoped );

    public IEFCoreBuilder<TDbContext> ConfigureDbContextOptions( Action<DbContextOptionsBuilder> configure )
    {
        ArgumentNullException.ThrowIfNull( configure );

        _extraOptions.Add( ( _, options ) => configure( options ) );

        return this;
    }

    public IEFCoreBuilder<TDbContext> ConfigureDbContextOptions( Action<IServiceProvider, DbContextOptionsBuilder> configure )
    {
        ArgumentNullException.ThrowIfNull( configure );

        _extraOptions.Add( configure );

        return this;
    }

    public IEFCoreBuilder<TDbContext> WithAuditing< TId >( Action<AuditOptions<TId>> configure )
        where TId : struct, IEquatable<TId>
    {
        // Configured and checked now (fails fast); the interceptor is created with the options, in Build()'s registration.
        var auditOptions = AuditingOptionsExtensions.AuditOptionsFrom( configure );

        _auditing = ( serviceProvider, options ) => options.AddInterceptors( new AuditInterceptor<TId>( auditOptions, serviceProvider.GetService<ICurrentUserProvider<TId>>() ) );

        return this;
    }

    public IEFCoreBuilder<TDbContext> WithSoftDeleteFilter()
    {
        _softDeleteFilter = true;

        return this;
    }

    public IServiceCollection Build() => _root.Build();

    public IEFCoreBuilder<TOtherDbContext> WithDbContext< TOtherDbContext >( Action<DbContextOptionsBuilder> dbContextOptionsBuilder )
        where TOtherDbContext : DbContext
        => _root.WithDbContext<TOtherDbContext>( dbContextOptionsBuilder );

    internal void Register( IServiceCollection services )
    {
        // The context's own action first, then the recorded extras (e.g. a provider's options extension), auditing, the filter.
        var extras           = _extraOptions.ToArray();
        var auditing         = _auditing;
        var softDeleteFilter = _softDeleteFilter;

        void ConfigureOptions( IServiceProvider serviceProvider, DbContextOptionsBuilder options )
        {
            _dbContextOptionsBuilder( options );

            foreach ( var extra in extras ) { extra( serviceProvider, options ); }

            auditing?.Invoke( serviceProvider, options );

            if ( softDeleteFilter ) { options.UseSoftDeleteFilter(); }
        }


        if ( _poolSize is { } poolSize )
        {
            services.AddPooledDbContextFactory<TDbContext>( ConfigureOptions, poolSize );
            services.TryAddScoped<IDbContextProvider<TDbContext>>( sp => new DbContextProvider<TDbContext>( sp.GetRequiredService<IDbContextFactory<TDbContext>>() ) );


            return;
        }


        var optionsLifetime = _contextLifetime == ServiceLifetime.Singleton ? ServiceLifetime.Singleton : ServiceLifetime.Scoped;


        services.AddDbContext<TDbContext>( ConfigureOptions, _contextLifetime, optionsLifetime );
        services.TryAdd( new ServiceDescriptor( typeof( IDbContextProvider<TDbContext> ),
                                                sp => new DbContextProvider<TDbContext>( sp.GetRequiredService<TDbContext>(), sp.GetService<IDbContextFactory<TDbContext>>() ),
                                                _contextLifetime ) );
    }
}
