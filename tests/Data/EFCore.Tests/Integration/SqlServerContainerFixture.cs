using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Testcontainers.MsSql;
using ZhEaIsNsAaBn.EFCore.Tests.TestDb;

namespace ZhEaIsNsAaBn.EFCore.Tests.Integration;

/// Starts one SQL Server container (Docker) for every test in this namespace.
[ SetUpFixture ]
public sealed class SqlServerContainerFixture
{
    private static MsSqlContainer? _container;


    [ OneTimeSetUp ]
    public async Task StartAsync()
    {
        _container = new MsSqlBuilder( "mcr.microsoft.com/mssql/server:2022-CU14-ubuntu-22.04" ).Build();

        await _container.StartAsync();
    }

    [ OneTimeTearDown ]
    public async Task StopAsync()
    {
        if ( _container is not null ) { await _container.DisposeAsync(); }
    }


    /// Connection string for <paramref name="database"/> on the running container.
    /// <c>ConnectRetryCount = 0</c>: SqlClient 7 retries "cannot open database" (4060) after 10 s, and EF Core 9 (net8.0) probes
    /// a database that doesn't exist yet in every EnsureDeleted/EnsureCreated, so each test paid 10 s on net8.0 only.
    public static string ConnectionString( string database )
        => new SqlConnectionStringBuilder( ( _container ?? throw new InvalidOperationException( "The SQL Server container is not running." ) ).GetConnectionString() )
               {
                   InitialCatalog    = database,
                   ConnectRetryCount = 0
               }.ConnectionString;

    /// Options for a fresh <see cref="TestDbContext"/> database named <paramref name="database"/> (dropped and re-created).
    public static async Task<DbContextOptions<TestDbContext>> CreateDatabaseAsync( string database )
    {
        var options = new DbContextOptionsBuilder<TestDbContext>().UseSqlServer( ConnectionString( database ) ).UseEFCoreSqlServer().Options;


        await using var context = new TestDbContext( options );
        await context.Database.EnsureDeletedAsync();
        await context.Database.EnsureCreatedAsync();


        return options;
    }
}
