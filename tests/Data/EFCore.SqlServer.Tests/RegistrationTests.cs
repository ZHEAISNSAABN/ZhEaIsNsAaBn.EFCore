using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using ZhEaIsNsAaBn.EFCore;
using ZhEaIsNsAaBn.EFCore.SqlServer.Tests.TestDb;

namespace ZhEaIsNsAaBn.EFCore.SqlServer.Tests;

/// Primary form <c>WithDbContext&lt;T&gt;( ... ).WithSqlServer()</c> and secondary form <c>UseEFCoreSqlServer()</c>.
[ TestFixture ]
public class RegistrationTests
{
    private const string UnusedConnectionString = "Server=unused;Database=unused";


    [ Test ]
    public void WithSqlServer_BeforeBuild_RegistersNothing()
    {
        var services = new ServiceCollection();


        services.AddEFCore().WithDbContext<GadgetDbContext>( o => o.UseSqlServer( UnusedConnectionString ) ).WithSqlServer().AsFactoryPool( 4 );


        Assert.That( services, Is.Empty );
    }

    [ Test ]
    public async Task WithSqlServer_AppliesToTheMostRecentContextOnly()
    {
        var services = new ServiceCollection();


        services.AddEFCore()
                .WithDbContext<GadgetDbContext>( o => o.UseSqlServer( UnusedConnectionString ) )
                .WithSqlServer()
                .AsFactoryPool( 4 )
                .WithDbContext<OtherGadgetDbContext>( o => o.UseSqlServer( UnusedConnectionString ) )
                .Build();


        await using var provider = services.BuildServiceProvider();
        await using var scope    = provider.CreateAsyncScope();
        var             with     = await Context<GadgetDbContext>( scope );
        var             without  = await Context<OtherGadgetDbContext>( scope );

        Assert.Multiple( () =>
        {
            Assert.That( with.GetDbErrorClassifier(), Is.SameAs( SqlServerDbErrorClassifier.Instance ) );
            Assert.That( with.GetStoredProcedureExecutor(), Is.Not.Null );
            Assert.That( with.GetModelDefaultsProvider(), Is.Not.Null );
            Assert.That( without.GetDbErrorClassifier(), Is.Null );
            Assert.That( without.GetStoredProcedureExecutor(), Is.Null );
            Assert.That( without.GetModelDefaultsProvider(), Is.Null );
        } );
    }

    [ TestCase( "scoped" ) ]
    [ TestCase( "pool" ) ]
    public async Task WithSqlServer_BeforeOrAfterAs_InEveryMode( string mode )
    {
        var services = new ServiceCollection();
        var builder  = services.AddEFCore().WithDbContext<GadgetDbContext>( o => o.UseSqlServer( UnusedConnectionString ) );


        ( string.Equals( mode, "pool", StringComparison.Ordinal ) ? builder.AsFactoryPool( 4 ) : builder.AsScoped() ).WithSqlServer().WithSqlServer().Build();


        await using var provider = services.BuildServiceProvider();
        await using var scope    = provider.CreateAsyncScope();
        var             context  = await Context<GadgetDbContext>( scope );

        Assert.Multiple( () =>
        {
            Assert.That( context.GetDbErrorClassifier(), Is.Not.Null );
            Assert.That( context.Model.FindEntityType( typeof( Token ) )!.FindProperty( nameof( Token.Id ) )!.GetDefaultValueSql(), Is.EqualTo( "NEWSEQUENTIALID()" ) );
        } );
    }

    [ Test ]
    public async Task UseEFCoreSqlServer_WithoutTheCoreBuilder()
    {
        var services = new ServiceCollection();


        services.AddDbContext<GadgetDbContext>( o => o.UseSqlServer( UnusedConnectionString ).UseEFCoreSqlServer() );


        await using var provider = services.BuildServiceProvider();
        await using var scope    = provider.CreateAsyncScope();

        Assert.That( scope.ServiceProvider.GetRequiredService<GadgetDbContext>().GetDbErrorClassifier(), Is.SameAs( SqlServerDbErrorClassifier.Instance ) );
    }

    [ Test ]
    public void WithSqlServer_Null_Throws()
        => Assert.That( () => ( (IEFCoreBuilder<GadgetDbContext>) null! ).WithSqlServer(), Throws.ArgumentNullException );


    private static Task<TContext> Context< TContext >( AsyncServiceScope scope ) where TContext : DbContext
        => scope.ServiceProvider.GetRequiredService<IDbContextProvider<TContext>>().GetDbContextAsync();
}
