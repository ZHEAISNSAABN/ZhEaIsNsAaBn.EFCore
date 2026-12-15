using System.Reflection;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using ZhEaIsNsAaBn.EFCore.Tests.TestDb;

namespace ZhEaIsNsAaBn.EFCore.Tests;

/// A cancelled wait must never release a lock it didn't take (STYLE_GUIDE S3: acquire before try).
[ TestFixture ]
public class LockTests
{
    private static readonly DbContextOptions<TestDbContext> _options = new DbContextOptionsBuilder<TestDbContext>().UseSqlServer( "Server=unused" ).Options;


    [ Test ]
    public async Task DbContextProvider_WaiterCancelledWhileLockHeld_OnlyOneCallerCreatesTheSharedContext()
    {
        var factory  = new BlockingFactory();
        var provider = new DbContextProvider<TestDbContext>( factory );


        var first = provider.GetDbContextAsync();                         // takes the lock, waits in the factory
        await factory.Entered.Task;

        using var cancel  = new CancellationTokenSource();
        var       waiter  = provider.GetDbContextAsync( cancellationToken: cancel.Token );
        await cancel.CancelAsync();
        Assert.That( async () => await waiter, Throws.InstanceOf<OperationCanceledException>() );

        var third = provider.GetDbContextAsync();                         // must wait for the first caller, not enter
        await Task.Delay( 100 );
        factory.Release( new TestDbContext( _options ) );


        var contexts = await Task.WhenAll( first, third );


        Assert.Multiple( () =>
        {
            Assert.That( factory.Calls, Is.EqualTo( 1 ), "only one caller was inside the lock" );
            Assert.That( contexts[ 1 ], Is.SameAs( contexts[ 0 ] ) );
        } );
    }

    [ Test ]
    public void ReadWithLockExtensions_AreGone()
        => Assert.That( typeof( IDbContextProvider<> ).Assembly.GetType( "Microsoft.EntityFrameworkCore.DbContextReadWithLockExtensions" ), Is.Null );

    [ Test ]
    public void DbContextProvider_Lock_AllowsOneHolder()
    {
        using var provider = new DbContextProvider<TestDbContext>( new BlockingFactory() );
        var       gate     = (SemaphoreSlim) typeof( DbContextProvider<TestDbContext> ).GetField( "_getDbContextLock", BindingFlags.Instance | BindingFlags.NonPublic )!
                                                                                     .GetValue( provider )!;

        gate.Wait();


        Assert.That( () => gate.Release( 2 ), Throws.InstanceOf<SemaphoreFullException>(), "the lock is new( 1, 1 )" );
    }


    private sealed class BlockingFactory : IDbContextFactory<TestDbContext>
    {
        private readonly TaskCompletionSource<TestDbContext> _context = new( TaskCreationOptions.RunContinuationsAsynchronously );
        private          int                                 _calls;

        public TaskCompletionSource Entered { get; } = new( TaskCreationOptions.RunContinuationsAsynchronously );

        public int Calls => _calls;

        public TestDbContext CreateDbContext() => throw new NotSupportedException();

        public Task<TestDbContext> CreateDbContextAsync( CancellationToken cancellationToken = default )
        {
            Interlocked.Increment( ref _calls );
            Entered.TrySetResult();

            return _context.Task;
        }

        public void Release( TestDbContext context ) => _context.SetResult( context );
    }
}
