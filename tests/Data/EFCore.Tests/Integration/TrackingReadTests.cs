using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using NUnit.Framework;
using ZhEaIsNsAaBn.EFCore.Tests.TestDb;
using ZhEaIsNsAaBn.Utilities;

namespace ZhEaIsNsAaBn.EFCore.Tests.Integration;

/// <c>dbContext.GetTracking[Async]( id )</c>: the tracked entity as <see cref="LayerResponse{TResult}"/> (success with <see langword="null"/>
/// when no row has the key); database errors are classified by the context's provider.
[ TestFixture ]
[ Category( "Integration" ) ]
[ NonParallelizable ]
public class TrackingReadTests
{
    private DbContextOptions<TestDbContext> _empty   = null!;
    private int                             _id;
    private DbContextOptions<TestDbContext> _options = null!;


    [ OneTimeSetUp ]
    public async Task CreateDatabaseAsync()
    {
        _options = await SqlServerContainerFixture.CreateDatabaseAsync( "TrackingReadTests" );


        await using var context = new TestDbContext( _options );
        var             widget  = new Widget { Name = "original" };
        context.Widgets.Add( widget );
        await context.SaveChangesAsync();
        _id = widget.Id;


        // A database without tables: reads fail with a real (non-transient) SQL error, 208.
        _empty = new DbContextOptionsBuilder<TestDbContext>().UseSqlServer( SqlServerContainerFixture.ConnectionString( "TrackingReadTestsEmpty" ) ).UseEFCoreSqlServer().Options;

        await using var empty = new TestDbContext( _empty );
        await empty.Database.EnsureDeletedAsync();
        await empty.GetService<IRelationalDatabaseCreator>().CreateAsync();
    }


    [ Test ]
    public async Task GetTrackingAsync_ReturnsTrackedEntity_ChangeIsSavedWithoutUpdate()
    {
        await using var context = new TestDbContext( _options );


        var widget = ( await context.GetTrackingAsync<Widget>( _id ) ).Result;
        widget!.Name = "changed-async";
        await context.SaveChangesAsync();


        Assert.Multiple( () =>
        {
            Assert.That( context.Entry( widget ).State, Is.EqualTo( EntityState.Unchanged ), "tracked, and saved" );
            Assert.That( NameInNewContext(), Is.EqualTo( "changed-async" ) );
        } );
    }

    [ Test ]
    public void GetTracking_ReturnsTrackedEntity()
    {
        using var context = new TestDbContext( _options );


        var widget = context.GetTracking<Widget>( _id ).Result;


        Assert.Multiple( () =>
        {
            Assert.That( widget, Is.Not.Null );
            Assert.That( context.ChangeTracker.Entries<Widget>().Select( e => e.Entity ), Has.Member( widget ) );
        } );


        widget!.Name = "changed-sync";
        context.SaveChanges();

        Assert.That( NameInNewContext(), Is.EqualTo( "changed-sync" ) );
    }

    [ Test ]
    public async Task GetTracking_UnknownId_IsSuccessWithNull()
    {
        await using var context = new TestDbContext( _options );


        var viaAsync = await context.GetTrackingAsync<Widget>( -1 );
        var viaSync  = context.GetTracking<Widget, int>( -1 );


        Assert.Multiple( () =>
        {
            Assert.That( viaAsync.IsSuccess && viaSync.IsSuccess, Is.True );
            Assert.That( viaAsync.Result, Is.Null );
            Assert.That( viaSync.Result, Is.Null );
        } );
    }

    [ Test ]
    public async Task GetTracking_NoTable_ReturnsTheClassifiedError()
    {
        await using var context = new TestDbContext( _empty );


        var viaAsync = await context.GetTrackingAsync<Widget>( 1 );
        var viaSync  = context.GetTracking<Widget>( 1 );


        Assert.Multiple( () =>
        {
            AssertSqlError( viaAsync, 208 );
            AssertSqlError( viaSync, 208 );
        } );
    }

    [ Test ]
    public void GetTracking_NullContext_Throws()
        => Assert.That( () => ( (DbContext) null! ).GetTracking<Widget>( 1 ), Throws.ArgumentNullException );


    /// The provider's classifier adds the SQL error number; the unclassified <c>Error.Unknown</c> has no data.
    private static void AssertSqlError< T >( LayerResponse<T> result, int number )
    {
        Assert.That( result.IsFailure, Is.True, "expected an Error, got success" );
        Assert.That( result.Errors.Single().AdditionalData?[ "Number" ], Is.EqualTo( number ) );
    }

    private string NameInNewContext()
    {
        using var context = new TestDbContext( _options );

        return context.Widgets.AsNoTracking().Single( w => w.Id == _id ).Name;
    }
}
