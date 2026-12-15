using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using ZhEaIsNsAaBn.EFCore.Tests.TestDb;
using ZhEaIsNsAaBn.Utilities;

namespace ZhEaIsNsAaBn.EFCore.Tests.Integration;

/// <c>dbContext.SaveChangesSafe[Async]()</c>: rows written, or the error classified by the context's provider. Also the scenarios of the
/// old repository <c>*AndSave</c> helpers (known issue #5: they were void / a bare Task), now written as <c>Add</c> / <c>Update</c> /
/// <c>Remove</c> + <c>SaveChangesSafe</c>.
[ TestFixture ]
[ Category( "Integration" ) ]
[ NonParallelizable ]
public class SaveChangesSafeTests
{
    private string _connectionString = null!;


    [ OneTimeSetUp ]
    public async Task CreateDatabaseAsync()
    {
        await SqlServerContainerFixture.CreateDatabaseAsync( "SaveChangesSafeTests" );

        _connectionString = SqlServerContainerFixture.ConnectionString( "SaveChangesSafeTests" );
    }


    // ---- Moved from WriteResultTests (repository *AndSave) ----

    [ Test ]
    public void Add_ThenSave_SetsTheNewKey()
    {
        using var context = NewContext();
        var       widget  = new Widget { Name = "Fig" };

        context.Widgets.Add( widget );


        var result = context.SaveChangesSafe();


        Assert.Multiple( () =>
        {
            Assert.That( result.IsSuccess, Is.True );
            Assert.That( widget.Id, Is.GreaterThan( 0 ) );
            Assert.That( CountNamed( "Fig" ), Is.EqualTo( 1 ) );
        } );
    }

    [ Test ]
    public async Task AddRange_ThenSaveAsync_ReturnsRowsWritten()
    {
        await using var context = NewContext();

        context.Widgets.AddRange( new Widget { Name = "Grape" }, new Widget { Name = "Grape" } );


        var result = await context.SaveChangesSafeAsync();


        Assert.Multiple( () =>
        {
            Assert.That( result.IsSuccess, Is.True );
            Assert.That( result.Result, Is.EqualTo( 2 ) );
        } );
    }

    [ Test ]
    public void Update_ThenSave_ReturnsRowsWritten()
    {
        var id = Seed( "Kiwi" );

        using var context = NewContext();
        var       widget  = context.Widgets.Single( w => w.Id == id );
        widget.Name = "Kiwi2";
        context.Widgets.Update( widget );


        var result = context.SaveChangesSafe();


        Assert.Multiple( () =>
        {
            Assert.That( result.Result, Is.EqualTo( 1 ) );
            Assert.That( CountNamed( "Kiwi2" ), Is.EqualTo( 1 ) );
        } );
    }

    [ Test ]
    public void Update_MissingRow_ReturnsTheConcurrencyError()
    {
        using var context = NewContext();

        context.Widgets.Update( new Widget { Id = int.MaxValue, Name = "ghost" } );


        var result = context.SaveChangesSafe();


        Assert.Multiple( () =>
        {
            Assert.That( result.IsFailure, Is.True );
            Assert.That( result.Errors.Single().Code, Is.EqualTo( nameof( EfExceptions.ConcurrencyException ) ) );
        } );
    }

    [ Test ]
    public void UpdateRange_ThenSave_ReturnsRowsWritten()
    {
        var first  = Seed( "Lemon" );
        var second = Seed( "Lemon" );

        using var context = NewContext();
        var       widgets = context.Widgets.Where( w => w.Id == first || w.Id == second ).ToList();
        widgets.ForEach( w => w.Name = "Lemon2" );
        context.Widgets.UpdateRange( widgets );


        var result = context.SaveChangesSafe();


        Assert.That( result.Result, Is.EqualTo( 2 ) );
    }

    [ Test ]
    public void Remove_ThenSave_ReturnsRowsWritten()
    {
        var id = Seed( "Mango" );

        using var context = NewContext();

        context.Widgets.Remove( context.Widgets.Single( w => w.Id == id ) );


        var result = context.SaveChangesSafe();


        Assert.Multiple( () =>
        {
            Assert.That( result.Result, Is.EqualTo( 1 ) );
            Assert.That( CountNamed( "Mango" ), Is.Zero );
        } );
    }


    // ---- SaveChangesSafe itself ----


    [ Test ]
    public async Task SaveChangesSafeAsync_ReturnsRowsWritten()
    {
        await using var context = NewContext();

        context.Widgets.AddRange( new Widget { Name = "save-a" }, new Widget { Name = "save-b" } );


        var result = await context.SaveChangesSafeAsync();


        Assert.Multiple( () =>
        {
            Assert.That( result.IsSuccess, Is.True );
            Assert.That( result.Result, Is.EqualTo( 2 ) );
        } );
    }

    [ Test ]
    public void SaveChangesSafe_Sync_ReturnsRowsWritten()
    {
        using var context = NewContext();

        context.Widgets.Add( new Widget { Name = "save-sync" } );


        var result = context.SaveChangesSafe();


        Assert.That( result.Result, Is.EqualTo( 1 ) );
    }

    [ Test ]
    public async Task SaveChangesSafeAsync_NullInRequiredColumn_IsClassifiedByTheProvider()
    {
        await using var context = NewContext();

        context.Widgets.Add( new Widget { Name = null! } );


        var result = await context.SaveChangesSafeAsync();


        Assert.That( result.Errors.Single().Code, Is.EqualTo( nameof( DbUpdateExceptions.RequiredFieldMissing ) ) );
    }

    [ Test ]
    public void SaveChangesSafe_WithoutProvider_IsUnknown()
    {
        using var context = new TestDbContext( new DbContextOptionsBuilder<TestDbContext>().UseSqlServer( _connectionString ).Options );

        context.Widgets.Add( new Widget { Name = null! } );


        var result = context.SaveChangesSafe();


        Assert.That( result.Errors.Single().Code, Is.EqualTo( nameof( Error.Unknown ) ) );
    }

    [ Test ]
    public async Task SaveChangesSafeAsync_Cancelled_Throws()
    {
        await using var context = NewContext();
        using var       cancel  = new CancellationTokenSource();
        await cancel.CancelAsync();

        context.Widgets.Add( new Widget { Name = "save-cancelled" } );


        Assert.That( () => context.SaveChangesSafeAsync( cancel.Token ), Throws.InstanceOf<OperationCanceledException>() );
    }

    [ Test ]
    public void SaveChangesSafe_NullContext_Throws()
        => Assert.That( () => ( (DbContext) null! ).SaveChangesSafe(), Throws.ArgumentNullException );


    private TestDbContext NewContext() => new( new DbContextOptionsBuilder<TestDbContext>().UseSqlServer( _connectionString ).UseEFCoreSqlServer().Options );

    private int Seed( string name )
    {
        using var context = NewContext();
        var       widget  = new Widget { Name = name };
        context.Widgets.Add( widget );
        context.SaveChanges();

        return widget.Id;
    }

    private int CountNamed( string name )
    {
        using var context = NewContext();

        return context.Widgets.Count( w => w.Name == name );
    }
}
