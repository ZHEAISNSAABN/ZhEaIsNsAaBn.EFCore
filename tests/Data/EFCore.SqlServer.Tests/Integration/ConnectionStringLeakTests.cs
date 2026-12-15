using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using ZhEaIsNsAaBn.EFCore;
using ZhEaIsNsAaBn.EFCore.SqlServer.Tests.TestDb;
using ZhEaIsNsAaBn.Utilities;

namespace ZhEaIsNsAaBn.EFCore.SqlServer.Tests.Integration;

/// A connection string in <see cref="Exception.Data"/> must never reach <c>Error.AdditionalData</c>; only the database and user names do.
[ TestFixture ]
[ Category( "Integration" ) ]
[ NonParallelizable ]
public class ConnectionStringLeakTests
{
    private const string Password    = "S3cret!Pa55";
    private const string SqlAuth     = "Server=db01;Database=Orders;User ID=app_user;Password=" + Password + ";TrustServerCertificate=true";
    private const string Integrated  = "Server=db01;Database=Orders;Integrated Security=true";
    private const string AccessToken = "Server=db01;Database=Orders;Authentication=ActiveDirectoryManagedIdentity";

    private static readonly string[] _sqlKeys  = [ "Number", "Message", "Procedure", "LineNumber" ];
    private static readonly string[] _allKeys  = [ .. _sqlKeys, "Database", "User" ];

    private SqlException _sqlException = null!;


    [ OneTimeSetUp ]
    public async Task RaiseSqlExceptionAsync()
    {
        var options = new DbContextOptionsBuilder<GadgetDbContext>().UseSqlServer( SqlServerContainerFixture.ConnectionString( "master" ) ).Options;

        await using var context = new GadgetDbContext( options );


        try { await context.Database.ExecuteSqlRawAsync( "RAISERROR( N'boom', 16, 1 )" ); }
        catch ( SqlException ex ) { _sqlException = ex; }


        Assert.That( _sqlException, Is.Not.Null );
    }


    [ TestCase( SqlAuth, "app_user" ) ]
    [ TestCase( Integrated, "Integrated Security" ) ]
    [ TestCase( AccessToken, "ActiveDirectoryManagedIdentity" ) ]
    public void Classify_ConnectionStringInData_KeepsOnlyDatabaseAndUser( string connectionString, string user )
    {
        var data = Classify( connectionString ).AdditionalData;


        Assert.Multiple( () =>
        {
            Assert.That( data.Keys, Is.EquivalentTo( _allKeys ) );
            Assert.That( data[ "Database" ], Is.EqualTo( "Orders" ) );
            Assert.That( data[ "User" ], Is.EqualTo( user ) );
            Assert.That( data[ "Number" ], Is.EqualTo( 50000 ) );
            Assert.That( data[ "Message" ], Is.EqualTo( "boom" ) );
        } );
    }

    [ TestCase( SqlAuth ) ]
    [ TestCase( Integrated ) ]
    [ TestCase( AccessToken ) ]
    public void Classify_ConnectionStringInData_NoTraceInValuesOrJson( string connectionString )
    {
        var error = Classify( connectionString );
        var json  = JsonSerializer.Serialize( error.AdditionalData );
        var text  = string.Join( "|", error.AdditionalData.Values.Select( v => v?.ToString() ) );


        Assert.Multiple( () =>
        {
            Assert.That( json, Does.Not.Contain( Password ) );
            Assert.That( text, Does.Not.Contain( Password ) );
            Assert.That( json, Does.Not.Contain( "db01" ) );
            Assert.That( text, Does.Not.Contain( connectionString ) );
            Assert.That( error.AdditionalData.Keys, Has.None.Contains( "Connection" ) );
        } );
    }

    [ Test ]
    public void SafeExecution_DbUpdateExceptionWithConnectionString_NoTraceInAdditionalData()
    {
        var update = WithConnectionString( SqlAuth );


        var result = SafeExecution.ExecuteSafe<int>( () => throw update, SqlServerDbErrorClassifier.Instance );


        var json = JsonSerializer.Serialize( result.Errors.Single().AdditionalData );

        Assert.Multiple( () =>
        {
            Assert.That( result.IsSuccess, Is.False );
            Assert.That( json, Does.Not.Contain( Password ) );
            Assert.That( json, Does.Contain( "Orders" ) );
        } );
    }

    [ Test ]
    public void Classify_ConnectionStringWithoutAnyUser_HasOnlyTheDatabase()
    {
        var data = Classify( "Server=db01;Database=Orders" ).AdditionalData;

        Assert.That( (data.Keys.Except( _sqlKeys, StringComparer.Ordinal ).Single(), data[ "Database" ]), Is.EqualTo( ("Database", (object) "Orders") ) );
    }

    [ Test ]
    public void Classify_NoConnectionString_HasNoDatabaseOrUser()
    {
        var data = new DbUpdateException( "save failed", _sqlException ).Classify().AdditionalData;


        Assert.That( data.Keys, Is.EquivalentTo( _sqlKeys ) );
    }


    private Error Classify( string connectionString ) => WithConnectionString( connectionString ).Classify();

    private DbUpdateException WithConnectionString( string connectionString )
    {
        var update = new DbUpdateException( "save failed", _sqlException );

        update.Data[ "ConnectionString" ] = connectionString;


        return update;
    }
}
