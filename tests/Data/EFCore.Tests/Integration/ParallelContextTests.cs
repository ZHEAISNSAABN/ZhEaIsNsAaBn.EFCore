using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using ZhEaIsNsAaBn.EFCore.Tests.TestDb;
using ZhEaIsNsAaBn.Utilities;

namespace ZhEaIsNsAaBn.EFCore.Tests.Integration;

/// No context is shared across threads: parallel work uses one context per task (README "DbContext lifetime").
[ TestFixture ]
[ Category( "Integration" ) ]
[ NonParallelizable ]
public class ParallelContextTests
{
    private string _connectionString = null!;


    [ OneTimeSetUp ]
    public async Task CreateDatabaseAsync()
    {
        await SqlServerContainerFixture.CreateDatabaseAsync( "ParallelContextTests" );

        _connectionString = SqlServerContainerFixture.ConnectionString( "ParallelContextTests" );
    }


    [ Test ]
    public void SharedContextLock_IsGone() => Assert.Multiple( () =>
    {
        Assert.That( typeof( IDbContextProvider<TestDbContext> ).GetProperty( "DbContextLock" ), Is.Null );
        Assert.That( typeof( IDbContextProvider<> ).Assembly.GetTypes().Where( t => t.Name.StartsWith( "ThreadSafeBaseRepository", StringComparison.Ordinal ) ), Is.Empty );
    } );

    [ Test ]
    public async Task TwoParallelTasks_EachWithItsOwnProviderContext_BothSave()
    {
        var services = new ServiceCollection();
        services.AddEFCore().WithDbContext<TestDbContext>( o => o.UseSqlServer( _connectionString ).UseEFCoreSqlServer() ).AsFactoryPool( 4 ).Build();

        await using var root  = services.BuildServiceProvider();
        await using var scope = root.CreateAsyncScope();
        var             provider = scope.ServiceProvider.GetRequiredService<IDbContextProvider<TestDbContext>>();
        using var       start    = new SemaphoreSlim( 0, 2 );


        async Task<LayerResponse<int>> SaveInOwnContextAsync( string name )
        {
            await using var own    = await provider.GetDbContextAsync( singleInstance: false );
            var             widget = new Widget { Name = name };
            await start.WaitAsync();

            own.Widgets.Add( widget );
            var saved = await own.SaveChangesSafeAsync();

            return saved.IsSuccess ? widget.Id : LayerResponse<int>.Failure( saved.Errors );
        }


        var first  = Task.Run( () => SaveInOwnContextAsync( "provider-1" ) );
        var second = Task.Run( () => SaveInOwnContextAsync( "provider-2" ) );
        start.Release( 2 );
        var results = await Task.WhenAll( first, second );


        await using var check = await provider.GetDbContextAsync( singleInstance: false );

        Assert.Multiple( () =>
        {
            Assert.That( results.Select( r => r.IsSuccess ), Is.All.True );
            Assert.That( results.Select( r => r.Result ).Distinct().Count(), Is.EqualTo( 2 ) );
            Assert.That( check.Widgets.Count( w => w.Name.StartsWith( "provider-" ) ), Is.EqualTo( 2 ) );
        } );
    }

    [ Test ]
    public async Task TwoParallelTasks_EachWithItsOwnFactoryContext_BothSave()
    {
        var services = new ServiceCollection();
        services.AddEFCore().WithDbContext<TestDbContext>( o => o.UseSqlServer( _connectionString ).UseEFCoreSqlServer() ).AsFactoryPool( 4 ).Build();

        await using var root    = services.BuildServiceProvider();
        var             factory = root.GetRequiredService<IDbContextFactory<TestDbContext>>();


        await Task.WhenAll( Enumerable.Range( 1, 2 ).Select( i => Task.Run( async () =>
        {
            await using var own = await factory.CreateDbContextAsync();
            own.Widgets.Add( new Widget { Name = $"factory-{i}" } );
            await own.SaveChangesAsync();
        } ) ) );


        await using var check = await factory.CreateDbContextAsync();

        Assert.That( check.Widgets.Count( w => w.Name.StartsWith( "factory-" ) ), Is.EqualTo( 2 ) );
    }
}
