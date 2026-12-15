using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using NUnit.Framework;
using ZhEaIsNsAaBn.EFCore.Tests.TestDb;
using ZhEaIsNsAaBn.Utilities;

namespace ZhEaIsNsAaBn.EFCore.Tests.Integration;

/// The <see cref="DbContext"/> transaction extensions: <c>ExecuteInTransactionAsync</c> and <c>Begin</c> / <c>Commit</c> / <c>RollbackTransactionSafe[Async]</c>.
[ TestFixture ]
[ Category( "Integration" ) ]
[ NonParallelizable ]
public class TransactionTests
{
    private string _connectionString = null!;


    [ OneTimeSetUp ]
    public async Task CreateDatabaseAsync()
    {
        await SqlServerContainerFixture.CreateDatabaseAsync( "TransactionTests" );

        _connectionString = SqlServerContainerFixture.ConnectionString( "TransactionTests" );
    }

    [ SetUp ]
    public async Task ClearAsync()
    {
        await using var context = NewContext();

        await context.Widgets.ExecuteDeleteAsync();
    }


    [ Test ]
    public async Task BeginCommitAsync_SavesInsideTheTransaction()
    {
        await using var context = NewContext();


        var begun = await context.BeginTransactionSafeAsync();
        context.Widgets.Add( new Widget { Name = "committed" } );
        await context.SaveChangesSafeAsync();
        var committed = await context.CommitTransactionSafeAsync();


        Assert.Multiple( () =>
        {
            Assert.That( begun.IsSuccess && committed.IsSuccess );
            Assert.That( context.Database.CurrentTransaction, Is.Null );
            Assert.That( CountInNewContext( "committed" ), Is.EqualTo( 1 ) );
        } );
    }

    [ Test ]
    public void BeginCommit_Sync_SavesInsideTheTransaction()
    {
        using var context = NewContext();


        context.BeginTransactionSafe();
        context.Widgets.Add( new Widget { Name = "committed-sync" } );
        context.SaveChangesSafe();
        var committed = context.CommitTransactionSafe();


        Assert.Multiple( () =>
        {
            Assert.That( committed.IsSuccess );
            Assert.That( CountInNewContext( "committed-sync" ), Is.EqualTo( 1 ) );
        } );
    }

    [ Test ]
    public void BeginRollback_Sync_DiscardsTheSave()
    {
        using var context = NewContext();


        context.BeginTransactionSafe();
        context.Widgets.Add( new Widget { Name = "rolled-back" } );
        context.SaveChangesSafe();
        var rolledBack = context.RollbackTransactionSafe();


        Assert.Multiple( () =>
        {
            Assert.That( rolledBack.IsSuccess );
            Assert.That( CountInNewContext( "rolled-back" ), Is.Zero );
        } );
    }

    [ Test ]
    public async Task RollbackAsync_DiscardsTheSave()
    {
        await using var context = NewContext();


        await context.BeginTransactionSafeAsync();
        context.Widgets.Add( new Widget { Name = "rolled-back-async" } );
        await context.SaveChangesSafeAsync();
        var rolledBack = await context.RollbackTransactionSafeAsync();


        Assert.Multiple( () =>
        {
            Assert.That( rolledBack.IsSuccess );
            Assert.That( CountInNewContext( "rolled-back-async" ), Is.Zero );
        } );
    }

    [ Test ]
    public async Task BeginTransactionSafe_DefaultIsReadCommitted_AndIsolationCanBeSet()
    {
        await using var context = NewContext();


        await context.BeginTransactionSafeAsync();
        var defaultLevel = context.Database.CurrentTransaction!.GetDbTransaction().IsolationLevel;
        await context.RollbackTransactionSafeAsync();

        context.BeginTransactionSafe( IsolationLevel.Serializable );
        var chosenLevel = context.Database.CurrentTransaction!.GetDbTransaction().IsolationLevel;
        context.RollbackTransactionSafe();


        Assert.Multiple( () =>
        {
            Assert.That( defaultLevel, Is.EqualTo( IsolationLevel.ReadCommitted ) );
            Assert.That( chosenLevel, Is.EqualTo( IsolationLevel.Serializable ) );
        } );
    }

    [ Test ]
    public async Task BeginTwice_OrCommitWithoutBegin_ReturnsErrors()
    {
        await using var context = NewContext();


        var commitWithout   = await context.CommitTransactionSafeAsync();
        var rollbackWithout = context.RollbackTransactionSafe();
        await context.BeginTransactionSafeAsync();
        var second      = context.BeginTransactionSafe();
        var secondAsync = await context.BeginTransactionSafeAsync();
        var work        = await context.ExecuteInTransactionAsync( _ => Task.FromResult( LayerResponse.Success() ) );
        await context.RollbackTransactionSafeAsync();


        Assert.Multiple( () =>
        {
            Assert.That( commitWithout.Errors.Single().Code, Is.EqualTo( nameof( EfExceptions.NoActiveTransaction ) ) );
            Assert.That( rollbackWithout.Errors.Single().Code, Is.EqualTo( nameof( EfExceptions.NoActiveTransaction ) ) );
            Assert.That( second.Errors.Single().Code, Is.EqualTo( nameof( EfExceptions.TransactionAlreadyStarted ) ) );
            Assert.That( secondAsync.Errors.Single().Code, Is.EqualTo( nameof( EfExceptions.TransactionAlreadyStarted ) ) );
            Assert.That( work.Errors.Single().Code, Is.EqualTo( nameof( EfExceptions.TransactionAlreadyStarted ) ) );
        } );
    }

    [ Test ]
    public async Task ExecuteInTransactionAsync_Success_Commits()
    {
        await using var context = NewContext();


        var result = await context.ExecuteInTransactionAsync( async ct =>
        {
            context.Widgets.Add( new Widget { Name = "work-ok" } );

            return await context.SaveChangesSafeAsync( ct );
        } );


        Assert.Multiple( () =>
        {
            Assert.That( result.IsSuccess );
            Assert.That( CountInNewContext( "work-ok" ), Is.EqualTo( 1 ) );
        } );
    }

    [ Test ]
    public async Task ExecuteInTransactionAsync_WorkReturnsError_RollsBackAndReturnsIt()
    {
        await using var context = NewContext();
        var             refused = new Error( "Refused", null, "Refused" );


        var result = await context.ExecuteInTransactionAsync( async ct =>
        {
            context.Widgets.Add( new Widget { Name = "work-refused" } );
            await context.SaveChangesSafeAsync( ct );

            return refused;
        } );


        Assert.Multiple( () =>
        {
            Assert.That( result.Errors.Single(), Is.EqualTo( refused ) );
            Assert.That( CountInNewContext( "work-refused" ), Is.Zero );
        } );
    }

    [ Test ]
    public async Task ExecuteInTransactionAsync_WorkThrows_RollsBackAndReturnsError()
    {
        await using var context = NewContext();


        var result = await context.ExecuteInTransactionAsync( async ct =>
        {
            context.Widgets.Add( new Widget { Name = "work-throws" } );
            await context.SaveChangesAsync( ct );

            throw new InvalidOperationException( "boom" );
        } );


        Assert.Multiple( () =>
        {
            Assert.That( result.IsFailure );
            Assert.That( context.Database.CurrentTransaction, Is.Null );
            Assert.That( CountInNewContext( "work-throws" ), Is.Zero );
        } );
    }

    [ Test ]
    public async Task ExecuteInTransactionAsync_WithRetryOnFailure_Commits()
    {
        var             options = new DbContextOptionsBuilder<TestDbContext>().UseSqlServer( _connectionString, o => o.EnableRetryOnFailure() ).UseEFCoreSqlServer().Options;
        await using var context = new TestDbContext( options );


        var result = await context.ExecuteInTransactionAsync( async ct =>
        {
            context.Widgets.Add( new Widget { Name = "work-retry" } );
            await context.SaveChangesAsync( ct );

            return LayerResponse.Success();
        }, IsolationLevel.Serializable );


        Assert.Multiple( () =>
        {
            Assert.That( result.IsSuccess, Is.True, () => string.Join( "; ", result.Errors.Select( e => e.Message ) ) );
            Assert.That( CountInNewContext( "work-retry" ), Is.EqualTo( 1 ) );
        } );
    }

    [ Test ]
    public async Task ExecuteInTransactionAsync_Cancelled_Throws()
    {
        await using var context = NewContext();
        using var       cancel  = new CancellationTokenSource();
        await cancel.CancelAsync();


        Assert.That( () => context.ExecuteInTransactionAsync( _ => Task.FromResult( LayerResponse.Success() ), cancellationToken: cancel.Token ),
                     Throws.InstanceOf<OperationCanceledException>() );
    }

    [ Test ]
    public void ExecuteInTransactionAsync_NullWork_Throws()
    {
        using var context = NewContext();

        Assert.That( () => context.ExecuteInTransactionAsync( null! ), Throws.ArgumentNullException );
    }


    private TestDbContext NewContext() => new( new DbContextOptionsBuilder<TestDbContext>().UseSqlServer( _connectionString ).UseEFCoreSqlServer().Options );

    private int CountInNewContext( string name )
    {
        using var context = NewContext();

        return context.Widgets.Count( w => w.Name == name );
    }
}
