namespace ZhEaIsNsAaBn.EFCore;

/// <summary>Root builder: keeps the recorded registrations and runs them in <see cref="Build"/>.</summary>
internal sealed class EFCoreBuilder : IEFCoreBuilder
{
    private readonly List<Action<IServiceCollection>> _registrations = [];


    internal EFCoreBuilder( IServiceCollection services )
    {
        ArgumentNullException.ThrowIfNull( services );

        Services = services;
    }


    internal IServiceCollection Services { get; }


    public IServiceCollection Build()
    {
        foreach ( var registration in _registrations ) { registration( Services ); }


        _registrations.Clear();

        return Services;
    }

    public IEFCoreBuilder<TDbContext> WithDbContext< TDbContext >( Action<DbContextOptionsBuilder> dbContextOptionsBuilder )
        where TDbContext : DbContext
    {
        ArgumentNullException.ThrowIfNull( dbContextOptionsBuilder );

        var builder = new EFCoreBuilder<TDbContext>( this, dbContextOptionsBuilder );


        Record( builder.Register );

        return builder;
    }

    internal void Record( Action<IServiceCollection> registration ) => _registrations.Add( registration );
}
