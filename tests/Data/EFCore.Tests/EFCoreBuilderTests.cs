using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using ZhEaIsNsAaBn.EFCore.Tests.TestDb;

namespace ZhEaIsNsAaBn.EFCore.Tests;

[ TestFixture ]
public class EFCoreBuilderTests
{
    private const string UnusedConnectionString = "Server=localhost;Database=Unused;Integrated Security=true;TrustServerCertificate=true";

    private static readonly string[] _contextThenExtra = [ "context", "extra after provider" ];


    [ Test ]
    public void BuilderMethods_BeforeBuild_RegisterNothing()
    {
        var services = new ServiceCollection();


        services.AddEFCore().WithDbContext<TestDbContext>( o => o.UseSqlServer( UnusedConnectionString ) ).AsFactoryPool( 8 );


        Assert.That( services, Is.Empty );
    }

    [ Test ]
    public void Build_AsScoped_RegistersScopedContextAndProvider()
    {
        var services = new ServiceCollection();


        var returned = services.AddEFCore().WithDbContext<TestDbContext>( o => o.UseSqlServer( UnusedConnectionString ) ).AsScoped().Build();


        using var provider = services.BuildServiceProvider();
        using var scope    = provider.CreateScope();
        var       resolved = scope.ServiceProvider.GetRequiredService<IDbContextProvider<TestDbContext>>();

        Assert.Multiple( () =>
        {
            Assert.That( returned, Is.SameAs( services ) );
            Assert.That( resolved.GetDbContext(), Is.SameAs( scope.ServiceProvider.GetRequiredService<TestDbContext>() ) );
            Assert.That( () => resolved.GetDbContext( singleInstance: false ), Throws.InvalidOperationException );
        } );
    }

    [ Test ]
    public void Build_WithoutAsCall_DefaultsToScoped()
    {
        var services = new ServiceCollection();


        services.AddEFCore().WithDbContext<TestDbContext>( o => o.UseSqlServer( UnusedConnectionString ) ).Build();


        Assert.That( services.Single( d => d.ServiceType == typeof( IDbContextProvider<TestDbContext> ) ).Lifetime, Is.EqualTo( ServiceLifetime.Scoped ) );
    }

    [ Test ]
    public async Task Build_AsFactoryPool_ProviderCreatesSharedAndFreshContexts()
    {
        var services = new ServiceCollection();


        services.AddEFCore( b => b.WithDbContext<TestDbContext>( o => o.UseSqlServer( UnusedConnectionString ) ).AsFactoryPool( 8 ) );


        await using var provider = services.BuildServiceProvider();
        await using var scope    = provider.CreateAsyncScope();
        var             resolved = scope.ServiceProvider.GetRequiredService<IDbContextProvider<TestDbContext>>();
        var             shared   = await resolved.GetDbContextAsync();
        await using var fresh    = await resolved.GetDbContextAsync( singleInstance: false );

        Assert.Multiple( () =>
        {
            Assert.That( services.Any( d => d.ServiceType == typeof( IDbContextFactory<TestDbContext> ) ) );
            Assert.That( shared, Is.SameAs( resolved.GetDbContext() ) );
            Assert.That( fresh, Is.Not.SameAs( shared ) );
        } );
    }

    [ Test ]
    public void Build_CalledTwice_RegistersOnce()
    {
        var services = new ServiceCollection();
        var builder  = services.AddEFCore().WithDbContext<TestDbContext>( o => o.UseSqlServer( UnusedConnectionString ) ).AsScoped();


        builder.Build();
        var count = services.Count;
        builder.Build();


        Assert.That( services, Has.Count.EqualTo( count ) );
    }

    [ TestCase( "scoped" ) ]
    [ TestCase( "custom" ) ]
    [ TestCase( "pool" ) ]
    public async Task ConfigureDbContextOptions_RunsAfterTheContextOptions_InEveryMode( string mode )
    {
        var services = new ServiceCollection();
        var calls    = new List<string>();

        var builder = services.AddEFCore()
                              .WithDbContext<TestDbContext>( o =>
                              {
                                  calls.Add( "context" );
                                  o.UseSqlServer( UnusedConnectionString );
                              } )
                              .ConfigureDbContextOptions( o => calls.Add( o.IsConfigured ? "extra after provider" : "extra before provider" ) );

        _ = mode switch
                {
                    "custom" => builder.AsCustom( ServiceLifetime.Transient ),
                    "pool"   => builder.AsFactoryPool( 4 ),
                    _        => builder.AsScoped()
                };


        var registeredBeforeBuild = services.Count;
        builder.Build();


        await using var provider = services.BuildServiceProvider();
        await using var scope    = provider.CreateAsyncScope();
        _ = await scope.ServiceProvider.GetRequiredService<IDbContextProvider<TestDbContext>>().GetDbContextAsync();

        Assert.Multiple( () =>
        {
            Assert.That( registeredBeforeBuild, Is.Zero );
            Assert.That( calls, Is.EqualTo( _contextThenExtra ) );
        } );
    }

    [ Test ]
    public async Task ConfigureDbContextOptions_AppliesOnlyToItsOwnContext()
    {
        var services = new ServiceCollection();
        var extra    = 0;


        services.AddEFCore()
                .WithDbContext<TestDbContext>( o => o.UseSqlServer( UnusedConnectionString ) )
                .ConfigureDbContextOptions( _ => extra++ )
                .WithDbContext<OtherTestDbContext>( o => o.UseSqlServer( UnusedConnectionString ) )
                .Build();


        await using var provider = services.BuildServiceProvider();
        await using var scope    = provider.CreateAsyncScope();
        _ = scope.ServiceProvider.GetRequiredService<OtherTestDbContext>().Model;
        var afterOther = extra;
        _ = scope.ServiceProvider.GetRequiredService<TestDbContext>().Model;

        Assert.Multiple( () =>
        {
            Assert.That( afterOther, Is.Zero, "the second context doesn't get the first one's options" );
            Assert.That( extra, Is.EqualTo( 1 ) );
        } );
    }

    [ Test ]
    public void ConfigureDbContextOptions_Null_Throws()
    {
        var builder = new ServiceCollection().AddEFCore().WithDbContext<TestDbContext>( o => o.UseSqlServer( UnusedConnectionString ) );

        Assert.Multiple( () =>
        {
            Assert.That( () => builder.ConfigureDbContextOptions( (Action<DbContextOptionsBuilder>) null! ), Throws.ArgumentNullException );
            Assert.That( () => builder.ConfigureDbContextOptions( (Action<IServiceProvider, DbContextOptionsBuilder>) null! ), Throws.ArgumentNullException );
        } );
    }

    [ TestCase( "scoped" ) ]
    [ TestCase( "custom" ) ]
    [ TestCase( "pool" ) ]
    public async Task ConfigureDbContextOptions_WithServiceProvider_GetsTheContainer_InEveryMode( string mode )
    {
        var services = new ServiceCollection();
        var marker   = new Marker();
        Marker? seen = null;

        services.AddSingleton( marker );

        var builder = services.AddEFCore()
                              .WithDbContext<TestDbContext>( o => o.UseSqlServer( UnusedConnectionString ) )
                              .ConfigureDbContextOptions( ( serviceProvider, _ ) => seen = serviceProvider.GetService<Marker>() );

        _ = mode switch
                {
                    "custom" => builder.AsCustom( ServiceLifetime.Transient ),
                    "pool"   => builder.AsFactoryPool( 4 ),
                    _        => builder.AsScoped()
                };


        builder.Build();


        await using var provider = services.BuildServiceProvider( new ServiceProviderOptions { ValidateScopes = true } );
        await using var scope    = provider.CreateAsyncScope();
        _ = await scope.ServiceProvider.GetRequiredService<IDbContextProvider<TestDbContext>>().GetDbContextAsync();

        Assert.That( seen, Is.SameAs( marker ) );
    }

    [ Test ]
    public void WithAuditing_AndWithSoftDeleteFilter_RecordOnly()
    {
        var services = new ServiceCollection();


        services.AddEFCore()
                .WithDbContext<TestDbContext>( o => o.UseSqlServer( UnusedConnectionString ) )
                .WithAuditing<int>( o => o.SystemUser( 1, "system" ) )
                .WithSoftDeleteFilter();


        Assert.That( services, Is.Empty );
    }

    [ Test ]
    public void WithAuditing_WithoutSystemUser_Throws()
        => Assert.That( () => new ServiceCollection().AddEFCore()
                                                     .WithDbContext<TestDbContext>( o => o.UseSqlServer( UnusedConnectionString ) )
                                                     .WithAuditing<int>( o => o.HardDelete<Widget>() ),
                        Throws.InvalidOperationException.With.Message.Contains( "SystemUser" ) );

    [ Test ]
    public void SystemUser_BlankName_Throws()
        => Assert.That( () => new AuditOptions<int>().SystemUser( 1, " " ), Throws.ArgumentException );

    [ Test ]
    public async Task WithAuditing_AddsTheInterceptorToItsOwnContextOnly()
    {
        var services = new ServiceCollection();


        services.AddEFCore()
                .WithDbContext<TestDbContext>( o => o.UseSqlServer( UnusedConnectionString ) )
                .WithAuditing<int>( o => o.SystemUser( 1, "system" ) )
                .AsFactoryPool( 2 )
                .WithDbContext<OtherTestDbContext>( o => o.UseSqlServer( UnusedConnectionString ) )
                .Build();


        await using var provider = services.BuildServiceProvider();
        await using var scope    = provider.CreateAsyncScope();
        await using var audited  = await provider.GetRequiredService<IDbContextFactory<TestDbContext>>().CreateDbContextAsync();
        var             other    = scope.ServiceProvider.GetRequiredService<OtherTestDbContext>();

        Assert.Multiple( () =>
        {
            Assert.That( Interceptors( audited ).OfType<AuditInterceptor<int>>().Count(), Is.EqualTo( 1 ) );
            Assert.That( Interceptors( other ).OfType<AuditInterceptor<int>>(), Is.Empty );
        } );


        static IEnumerable<object> Interceptors( DbContext context )
            => context.GetService<IDbContextOptions>().FindExtension<CoreOptionsExtension>()?.Interceptors ?? [];
    }

    [ Test ]
    public void OnModelCreating_IsSealedAndNotObsolete()
    {
        var method = typeof( BaseDbContext<TestDbContext> ).GetMethod( "OnModelCreating", BindingFlags.Instance | BindingFlags.NonPublic )!;


        Assert.Multiple( () =>
        {
            Assert.That( method.IsFinal, Is.True );
            Assert.That( method.GetCustomAttribute<ObsoleteAttribute>(), Is.Null );
        } );
    }


    private sealed class OtherTestDbContext( DbContextOptions<OtherTestDbContext> options ) : DbContext( options );

    private sealed class Marker;
}
