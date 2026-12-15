using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using NUnit.Framework;
using ZhEaIsNsAaBn.EFCore.Tests.TestDb;
using ZhEaIsNsAaBn.Utilities;

namespace ZhEaIsNsAaBn.EFCore.Tests.Integration;

/// <c>dbContext.GetFromSql[Async]</c> / <c>OperateFromSql[Async]</c>: parameterised calls returning <see cref="LayerResponse{TResult}"/>;
/// database errors are classified by the context's provider; invalid names and a missing provider still throw.
[ TestFixture ]
[ Category( "Integration" ) ]
[ NonParallelizable ]
public class StoredProcedureTests
{
    private DbContextOptions<TestDbContext> _empty   = null!;
    private DbContextOptions<TestDbContext> _options = null!;


    [ OneTimeSetUp ]
    public async Task CreateDatabaseAsync()
    {
        _options = await SqlServerContainerFixture.CreateDatabaseAsync( "StoredProcedureTests" );


        await using var context = new TestDbContext( _options );

        await context.Database.ExecuteSqlRawAsync( """
                                                   CREATE PROCEDURE dbo.EchoParams @A int, @B nvarchar(50), @C nvarchar(50) = N'unset', @CmdType int = NULL
                                                   AS SELECT @A AS A, @B AS B, @C AS C, @CmdType AS CmdType;
                                                   """ );

        await context.Database.ExecuteSqlRawAsync( """
                                                   CREATE PROCEDURE dbo.DoubleIt @A int, @CmdType int = NULL, @retVal int OUTPUT
                                                   AS SET @retVal = @A * 2;
                                                   """ );


        // A database without procedures: calls fail with a real (non-transient) SQL error, 2812.
        _empty = new DbContextOptionsBuilder<TestDbContext>().UseSqlServer( SqlServerContainerFixture.ConnectionString( "StoredProcedureTestsEmpty" ) ).UseEFCoreSqlServer().Options;

        await using var empty = new TestDbContext( _empty );
        await empty.Database.EnsureDeletedAsync();
        await empty.GetService<IRelationalDatabaseCreator>().CreateAsync();
    }


    [ Test ]
    public async Task GetFromSqlAsync_PassesEveryKeyByNameWithItsValue_AndCmdType()
    {
        await using var context = new TestDbContext( _options );


        var result = await context.GetFromSqlAsync<EchoRow>( "dbo.EchoParams", 3, CancellationToken.None,
                                                             new Dictionary<object, object> { [ "A" ] = 7, [ "B" ] = "seven", [ "C" ] = null! } );
        var rows   = result.Result!;


        Assert.That( rows, Has.Count.EqualTo( 1 ) );
        Assert.Multiple( () =>
        {
            Assert.That( rows[ 0 ].A, Is.EqualTo( 7 ) );
            Assert.That( rows[ 0 ].B, Is.EqualTo( "seven" ) );
            Assert.That( rows[ 0 ].C, Is.Null, "a null value is sent as DBNull, not left to the default" );
            Assert.That( rows[ 0 ].CmdType, Is.EqualTo( 3 ) );
        } );
    }

    /// Was the unit-of-work <c>GetFromSqlAsync</c> on the shared context; now the sync extension (the async one is above).
    [ Test ]
    public void GetFromSql_Sync_PassesEveryKeyByNameWithItsValue()
    {
        using var context = new TestDbContext( _options );


        var rows = context.GetFromSql<EchoRow>( "EchoParams", 1, new Dictionary<object, object> { [ "A" ] = 1, [ "B" ] = "one" } ).Result!;


        Assert.Multiple( () =>
        {
            Assert.That( rows.Single().A, Is.EqualTo( 1 ) );
            Assert.That( rows.Single().B, Is.EqualTo( "one" ) );
            Assert.That( rows.Single().C, Is.EqualTo( "unset" ) );
            Assert.That( rows.Single().CmdType, Is.EqualTo( 1 ) );
        } );
    }

    [ Test ]
    public async Task OperateFromSql_ReturnsTheRetValOutput_SyncAndAsync()
    {
        await using var context = new TestDbContext( _options );


        var viaAsync = await context.OperateFromSqlAsync( "[dbo].[DoubleIt]", 2, CancellationToken.None, new Dictionary<object, object> { [ "@A" ] = 21 } );
        var viaSync  = context.OperateFromSql( "dbo.DoubleIt", null, new Dictionary<object, object> { [ "A" ] = 4 } );


        Assert.Multiple( () =>
        {
            Assert.That( viaAsync.Result, Is.EqualTo( 42 ) );
            Assert.That( viaSync.Result, Is.EqualTo( 8 ) );
        } );
    }

    [ Test ]
    public async Task MissingProcedure_ReturnsTheClassifiedError()
    {
        await using var context = new TestDbContext( _empty );


        var rows     = await context.GetFromSqlAsync<EchoRow>( "dbo.EchoParams", null, CancellationToken.None, new Dictionary<object, object> { [ "A" ] = 1 } );
        var syncRows = context.GetFromSql<EchoRow>( "dbo.EchoParams", null, new Dictionary<object, object> { [ "A" ] = 1 } );
        var operated = context.OperateFromSql( "dbo.DoubleIt", null, new Dictionary<object, object> { [ "A" ] = 1 } );
        var viaAsync = await context.OperateFromSqlAsync( "dbo.DoubleIt", null, CancellationToken.None, new Dictionary<object, object> { [ "A" ] = 1 } );


        Assert.Multiple( () =>
        {
            AssertSqlError( rows, 2812 );
            AssertSqlError( syncRows, 2812 );
            AssertSqlError( operated, 2812 );
            AssertSqlError( viaAsync, 2812 );
        } );
    }

    [ TestCase( "dbo.EchoParams; DROP TABLE dbo.Widgets" ) ]
    [ TestCase( "dbo.Echo Params" ) ]
    [ TestCase( "a.b.c" ) ]
    [ TestCase( "" ) ]
    public async Task InvalidProcedureName_ThrowsAndRunsNothing( string storedName )
    {
        await using var context = new TestDbContext( _options );


        Assert.Multiple( () =>
        {
            Assert.That( () => context.GetFromSqlAsync<EchoRow>( storedName, 1, CancellationToken.None, new Dictionary<object, object> { [ "A" ] = 1, [ "B" ] = "x" } ),
                         Throws.ArgumentException );
            Assert.That( () => context.GetFromSql<EchoRow>( storedName, 1, new Dictionary<object, object> { [ "A" ] = 1 } ), Throws.ArgumentException );
            Assert.That( () => context.OperateFromSqlAsync( storedName, 1, CancellationToken.None, new Dictionary<object, object> { [ "A" ] = 1 } ), Throws.ArgumentException );
            Assert.That( () => context.OperateFromSql( storedName ), Throws.ArgumentException );
        } );
        Assert.That( await context.Widgets.CountAsync(), Is.Zero, "the Widgets table still exists" );
    }

    [ Test ]
    public void InvalidParameterName_Throws()
    {
        using var context = new TestDbContext( _options );


        Assert.Multiple( () =>
        {
            Assert.That( () => context.GetFromSqlAsync<EchoRow>( "dbo.EchoParams", 1, CancellationToken.None, new Dictionary<object, object> { [ "A = 1; --" ] = 1 } ),
                         Throws.ArgumentException );
            Assert.That( () => context.OperateFromSql( "dbo.DoubleIt", 1, new Dictionary<object, object> { [ "A = 1; --" ] = 1 } ), Throws.ArgumentException );
        } );
    }

    [ Test ]
    public void NoProvider_Throws()
    {
        using var context = new TestDbContext( new DbContextOptionsBuilder<TestDbContext>().UseSqlServer( SqlServerContainerFixture.ConnectionString( "StoredProcedureTests" ) ).Options );


        Assert.Multiple( () =>
        {
            Assert.That( () => context.OperateFromSql( "dbo.DoubleIt" ), Throws.InvalidOperationException );
            Assert.That( () => context.GetFromSql<EchoRow>( "dbo.EchoParams" ), Throws.InvalidOperationException );
        } );
    }


    /// The provider's classifier adds the SQL error number; the unclassified <c>Error.Unknown</c> has no data.
    private static void AssertSqlError< T >( LayerResponse<T> result, int number )
    {
        Assert.That( result.IsFailure, Is.True, "expected an Error, got success" );
        Assert.That( result.Errors.Single().AdditionalData?[ "Number" ], Is.EqualTo( number ) );
    }
}
