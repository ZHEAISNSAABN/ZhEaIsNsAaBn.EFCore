using System.Net;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using ZhEaIsNsAaBn.AspNetCore.APIResponses;

namespace ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers.EFCore.Tests.Integration;

/// Answers 418 for anything. Recorded after the database handler: a 418 proves the database handler passed the exception on.
public sealed class CatchAllProbe : IExceptionHandler
{
    public const int Status = StatusCodes.Status418ImATeapot;


    public async ValueTask<bool> TryHandleAsync( HttpContext httpContext, Exception exception, CancellationToken cancellationToken )
    {
        ArgumentNullException.ThrowIfNull( httpContext );

        httpContext.Response.StatusCode = Status;
        await httpContext.Response.WriteAsync( """{"errors":[{"code":"Probe"}]}""", cancellationToken );

        return true;
    }
}

/// Shared HTTP helpers.
internal static class Answer
{
    /// The status and first error code for <paramref name="exception"/>.
    public static async Task<(int Status, string? Code)> ForAsync( Exception exception, Func<IExceptionHandlersBuilder, IExceptionHandlersBuilder>? handlers )
    {
        await using var app = await TestApp.StartAsync( exception, handlers: handlers );

        var (status, body) = await app.GetAsync();

        return ( status, TestApp.Json( body ).GetProperty( "errors" )[ 0 ].GetProperty( "code" ).GetString() );
    }

    public static IExceptionHandlersBuilder DatabaseThenProbe( IExceptionHandlersBuilder builder ) => builder.WithDatabaseHandler().WithHandler<CatchAllProbe>();

    public static IExceptionHandlersBuilder Database( IExceptionHandlersBuilder builder ) => builder.WithDatabaseHandler();
}

/// Without a database: concurrency, DbUpdateException without a classifier / entries / live context, and the handler left out.
[ TestFixture ]
public class DatabaseHandlerTests
{
    private static readonly DbContextOptions<ItemsDbContext> _noProvider   = new DbContextOptionsBuilder<ItemsDbContext>().UseSqlServer( "Server=.;Database=x" ).Options;
    private static readonly DbContextOptions<ItemsDbContext> _withProvider = new DbContextOptionsBuilder<ItemsDbContext>().UseSqlServer( "Server=.;Database=x" ).UseEFCoreSqlServer().Options;


    [ Test ]
    public async Task Concurrency_WithDatabaseHandler_Is409()
    {
        var (status, code) = await Answer.ForAsync( new DbUpdateConcurrencyException( "row changed" ), Answer.DatabaseThenProbe );

        Assert.Multiple( () =>
        {
            Assert.That( status, Is.EqualTo( (int) HttpStatusCode.Conflict ) );
            Assert.That( code, Is.EqualTo( "ConcurrencyException" ) );
        } );
    }

    [ Test ]
    public async Task Concurrency_WithoutDatabaseHandler_FallbackAnswers500Unknown()
    {
        var (status, code) = await Answer.ForAsync( new DbUpdateConcurrencyException( "row changed" ), handlers: null );

        Assert.Multiple( () =>
        {
            Assert.That( status, Is.EqualTo( 500 ) );
            Assert.That( code, Is.EqualTo( "Unknown" ) );
        } );
    }

    [ Test ]
    public async Task Concurrency_AppMapping_Wins()
    {
        await using var app = await TestApp.StartAsync( new DbUpdateConcurrencyException( "row changed" ),
                                                        services => services.AddAPIResponses( s => s.MapCode( "ConcurrencyException", HttpStatusCode.PreconditionFailed ) ),
                                                        Answer.Database );

        Assert.That( ( await app.GetAsync() ).Status, Is.EqualTo( (int) HttpStatusCode.PreconditionFailed ) );
    }

    [ Test ]
    public async Task DbUpdate_WithoutEntries_HandledAsUnknown()
    {
        var (status, code) = await Answer.ForAsync( new DbUpdateException( "save failed" ), Answer.DatabaseThenProbe );

        Assert.Multiple( () =>
        {
            Assert.That( status, Is.EqualTo( 500 ) );
            Assert.That( code, Is.EqualTo( "Unknown" ) );
        } );
    }

    [ Test ]
    public async Task DbUpdate_ContextWithoutClassifier_HandledAsUnknown()
    {
        await using var context = new ItemsDbContext( _noProvider );

        var (status, code) = await Answer.ForAsync( WithEntry( context ), Answer.DatabaseThenProbe );

        Assert.Multiple( () =>
        {
            Assert.That( status, Is.EqualTo( 500 ) );
            Assert.That( code, Is.EqualTo( "Unknown" ) );
        } );
    }

    [ Test ]
    public async Task DbUpdate_ContextAlreadyDisposed_HandledAsUnknown_NotThrown()
    {
        var context   = new ItemsDbContext( _withProvider );
        var exception = WithEntry( context );

        await context.DisposeAsync();

        var (status, code) = await Answer.ForAsync( exception, Answer.DatabaseThenProbe );

        Assert.Multiple( () =>
        {
            Assert.That( status, Is.EqualTo( 500 ) );
            Assert.That( code, Is.EqualTo( "Unknown" ) );
        } );
    }

    [ Test ]
    public async Task OtherExceptions_ArePassedOn()
    {
        var (status, _) = await Answer.ForAsync( new InvalidOperationException( "boom" ), Answer.DatabaseThenProbe );

        Assert.That( status, Is.EqualTo( CatchAllProbe.Status ) );
    }


    private static DbUpdateException WithEntry( ItemsDbContext context )
        => new( "save failed", new InvalidOperationException( "inner" ), [ context.Entry( new Item { Code = "A" } ) ] );
}

/// With SQL Server (Docker): a real unique violation from a context with and without a classifier; a bare SqlException.
[ TestFixture ]
[ Category( "Integration" ) ]
[ NonParallelizable ]
public sealed class DatabaseHandlerSqlServerTests : IAsyncDisposable
{
    private ItemsDbContext    _classified         = null!;
    private ItemsDbContext    _unclassified       = null!;
    private DbUpdateException _uniqueClassified   = null!;
    private DbUpdateException _uniqueUnclassified = null!;
    private SqlException      _bareSql            = null!;


    [ OneTimeSetUp ]
    public async Task CreateFailuresAsync()
    {
        var connectionString = SqlServerContainerFixture.ConnectionString( "DatabaseHandlerTests" );

        _classified   = new ItemsDbContext( new DbContextOptionsBuilder<ItemsDbContext>().UseSqlServer( connectionString ).UseEFCoreSqlServer().Options );
        _unclassified = new ItemsDbContext( new DbContextOptionsBuilder<ItemsDbContext>().UseSqlServer( connectionString ).Options );

        await _classified.Database.EnsureCreatedAsync();
        _classified.Items.Add( new Item { Code = "A" } );
        await _classified.SaveChangesAsync();

        _uniqueClassified   = await DuplicateAsync( _classified );
        _uniqueUnclassified = await DuplicateAsync( _unclassified );
        _bareSql            = await BareSqlExceptionAsync( connectionString );
    }

    /// NUnit disposes the fixture after its last test.
    public async ValueTask DisposeAsync()
    {
        if ( _classified is not null ) { await _classified.DisposeAsync(); }
        if ( _unclassified is not null ) { await _unclassified.DisposeAsync(); }
    }


    [ Test ]
    public async Task UniqueViolation_WithDatabaseHandler_Is409()
    {
        var (status, code) = await Answer.ForAsync( _uniqueClassified, Answer.DatabaseThenProbe );

        Assert.Multiple( () =>
        {
            Assert.That( status, Is.EqualTo( (int) HttpStatusCode.Conflict ) );
            Assert.That( code, Is.EqualTo( "UniqueConstraintViolation" ) );
        } );
    }

    [ Test ]
    public async Task UniqueViolation_WithoutDatabaseHandler_FallbackAnswers500Unknown()
    {
        var (status, code) = await Answer.ForAsync( _uniqueClassified, handlers: null );

        Assert.Multiple( () =>
        {
            Assert.That( status, Is.EqualTo( 500 ) );
            Assert.That( code, Is.EqualTo( "Unknown" ) );
        } );
    }

    [ Test ]
    public async Task UniqueViolation_ContextWithoutProvider_HandledAsUnknown()
    {
        var (status, code) = await Answer.ForAsync( _uniqueUnclassified, Answer.DatabaseThenProbe );

        Assert.Multiple( () =>
        {
            Assert.That( status, Is.EqualTo( 500 ) );
            Assert.That( code, Is.EqualTo( "Unknown" ) );
        } );
    }

    [ Test ]
    public async Task BareSqlException_IsPassedOn()
    {
        var (withProbe, _) = await Answer.ForAsync( _bareSql, Answer.DatabaseThenProbe );
        var (fallback, code) = await Answer.ForAsync( _bareSql, Answer.Database );

        Assert.Multiple( () =>
        {
            Assert.That( withProbe, Is.EqualTo( CatchAllProbe.Status ), "the database handler must not handle it" );
            Assert.That( fallback, Is.EqualTo( 500 ) );
            Assert.That( code, Is.EqualTo( "Unknown" ) );
        } );
    }


    private static async Task<DbUpdateException> DuplicateAsync( ItemsDbContext context )
    {
        context.Items.Add( new Item { Code = "A" } );

        try
        {
            await context.SaveChangesAsync();
        }
        catch ( DbUpdateException exception )
        {
            return exception;
        }

        throw new AssertionException( "expected a unique violation" );
    }

    private static async Task<SqlException> BareSqlExceptionAsync( string connectionString )
    {
        await using var connection = new SqlConnection( connectionString );
        await connection.OpenAsync();
        await using var command = new SqlCommand( "SELECT * FROM NoSuchTable", connection );

        try
        {
            await command.ExecuteScalarAsync();
        }
        catch ( SqlException exception )
        {
            return exception;
        }

        throw new AssertionException( "expected a SqlException" );
    }
}
