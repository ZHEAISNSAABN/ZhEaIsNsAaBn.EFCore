using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using ZhEaIsNsAaBn.EFCore;
using ZhEaIsNsAaBn.EFCore.SqlServer.Tests.TestDb;
using ZhEaIsNsAaBn.Utilities;

namespace ZhEaIsNsAaBn.EFCore.SqlServer.Tests.Integration;

/// Two contexts in one host (Core builder): <see cref="GadgetDbContext"/> with <c>WithSqlServer()</c>, <see cref="OtherGadgetDbContext"/>
/// without. The handlers live in each context's own service provider, so neither affects the other.
[ TestFixture ]
[ Category( "Integration" ) ]
[ NonParallelizable ]
public class PerDbContextTests
{
    private ServiceProvider _host = null!;


    [ OneTimeSetUp ]
    public async Task StartHostAsync()
    {
        var services = new ServiceCollection();

        services.AddEFCore()
                .WithDbContext<GadgetDbContext>( o => o.UseSqlServer( SqlServerContainerFixture.ConnectionString( "PerDbContextWith" ) ) )
                .WithSqlServer()
                .WithDbContext<OtherGadgetDbContext>( o => o.UseSqlServer( SqlServerContainerFixture.ConnectionString( "PerDbContextWithout" ) ) )
                .Build();

        _host = services.BuildServiceProvider();


        await using var scope = _host.CreateAsyncScope();

        foreach ( var context in new DbContext[] { Get<GadgetDbContext>( scope ), Get<OtherGadgetDbContext>( scope ) } )
        {
            await context.Database.EnsureDeletedAsync();
            await context.Database.EnsureCreatedAsync();
            await context.Database.ExecuteSqlRawAsync( "CREATE PROCEDURE dbo.DoubleIt @A int, @CmdType int = NULL, @retVal int OUTPUT AS SET @retVal = @A * 2;" );
        }
    }

    [ OneTimeTearDown ]
    public async Task StopHostAsync() => await _host.DisposeAsync();


    [ Test ]
    public async Task Handlers_OnlyOnTheContextWithTheExtension()
    {
        await using var scope = _host.CreateAsyncScope();

        var with    = Get<GadgetDbContext>( scope );
        var without = Get<OtherGadgetDbContext>( scope );


        Assert.Multiple( () =>
        {
            Assert.That( with.GetDbErrorClassifier(), Is.Not.Null );
            Assert.That( with.GetStoredProcedureExecutor(), Is.Not.Null );
            Assert.That( with.GetModelDefaultsProvider(), Is.Not.Null );
            Assert.That( without.GetDbErrorClassifier(), Is.Null );
            Assert.That( without.GetStoredProcedureExecutor(), Is.Null );
            Assert.That( without.GetModelDefaultsProvider(), Is.Null );
        } );
    }

    [ Test ]
    public async Task ModelDefaults_OnlyOnTheContextWithTheExtension()
    {
        await using var scope = _host.CreateAsyncScope();

        var with    = Get<GadgetDbContext>( scope ).Model.FindEntityType( typeof( Token ) )!;
        var without = Get<OtherGadgetDbContext>( scope ).Model.FindEntityType( typeof( Token ) )!;


        Assert.Multiple( () =>
        {
            Assert.That( with.FindProperty( nameof( Token.CreatedDate ) )!.GetDefaultValueSql(), Is.EqualTo( "(getdate())" ) );
            Assert.That( with.FindProperty( nameof( Token.Id ) )!.GetDefaultValueSql(), Is.EqualTo( "NEWSEQUENTIALID()" ) );
            Assert.That( without.FindProperty( nameof( Token.CreatedDate ) )!.GetDefaultValueSql(), Is.Null );
            Assert.That( without.FindProperty( nameof( Token.Id ) )!.GetDefaultValueSql(), Is.Null );
        } );
    }

    [ Test ]
    public async Task StoredProcedure_RunsWithTheExtension_ThrowsWithout()
    {
        await using var scope = _host.CreateAsyncScope();

        var with    = Get<GadgetDbContext>( scope );
        var without = Get<OtherGadgetDbContext>( scope );


        var doubled = await with.OperateFromSqlAsync( "dbo.DoubleIt", 1, CancellationToken.None, new Dictionary<object, object> { [ "A" ] = 21 } );


        Assert.Multiple( () =>
        {
            Assert.That( doubled.Result, Is.EqualTo( 42 ) );
            Assert.That( () => without.OperateFromSqlAsync( "dbo.DoubleIt", 1, CancellationToken.None, new Dictionary<object, object> { [ "A" ] = 21 } ),
                         Throws.InvalidOperationException.With.Message.Contains( nameof( OtherGadgetDbContext ) ).And.Message.Contains( "UseEFCoreSqlServer" ) );
        } );
    }

    [ Test ]
    public async Task UniqueViolation_ClassifiedWithTheExtension_UnknownWithout()
    {
        await using var scope = _host.CreateAsyncScope();

        var with    = await SaveDuplicateAsync( Get<GadgetDbContext>( scope ), "with" );
        var without = await SaveDuplicateAsync( Get<OtherGadgetDbContext>( scope ), "without" );


        Assert.Multiple( () =>
        {
            Assert.That( with.IsSuccess, Is.False );
            Assert.That( with.Errors.Single().Code, Is.EqualTo( "UniqueConstraintViolation" ) );
            Assert.That( without.IsSuccess, Is.False );
            Assert.That( without.Errors.Single().Code, Is.EqualTo( "Unknown" ) );
        } );
    }


    private static TContext Get< TContext >( AsyncServiceScope scope ) where TContext : DbContext => scope.ServiceProvider.GetRequiredService<TContext>();

    private static async Task<LayerResponse<int>> SaveDuplicateAsync( DbContext context, string code )
    {
        context.Add( new Token { Id = Guid.NewGuid(), Code = code, CreatedDate = DateTime.Now } );
        context.Add( new Token { Id = Guid.NewGuid(), Code = code, CreatedDate = DateTime.Now } );


        return await SafeExecution.ExecuteSafeAsync( () => context.SaveChangesAsync(), context.GetDbErrorClassifier() );
    }
}
