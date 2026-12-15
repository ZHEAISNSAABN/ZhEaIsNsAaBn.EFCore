using ZhEaIsNsAaBn.EFCore;

// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

/// <summary>Entry points for registering EF Core contexts and their add-ons.</summary>
public static class EFCoreRegistration
{
    /// <summary>Starts a fluent registration; call <see cref="IEFCoreBuilder.Build"/> at the end.</summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    /// <example><code>services.AddEFCore().WithDbContext&lt;AppDbContext&gt;( o =&gt; o.UseSqlServer( cs ) ).WithSqlServer().AsFactoryPool().Build();</code></example>
    public static IEFCoreBuilder AddEFCore( this IServiceCollection services ) => new EFCoreBuilder( services );

    /// <summary>Configures the registration in <paramref name="configure"/>, then builds it.</summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Records the registrations.</param>
    /// <returns>The service collection.</returns>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    public static IServiceCollection AddEFCore( this IServiceCollection services, Action<IEFCoreBuilder> configure )
    {
        ArgumentNullException.ThrowIfNull( configure );

        var builder = new EFCoreBuilder( services );


        configure( builder );

        return builder.Build();
    }
}
