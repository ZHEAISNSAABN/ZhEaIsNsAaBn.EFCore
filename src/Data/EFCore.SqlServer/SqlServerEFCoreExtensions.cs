using Microsoft.EntityFrameworkCore.Infrastructure;
using ZhEaIsNsAaBn.EFCore.SqlServer;

// ReSharper disable once CheckNamespace
namespace Microsoft.EntityFrameworkCore;

/// <summary>Entry point of the SQL Server provider for ZhEaIsNsAaBn.EFCore.</summary>
public static class SqlServerEFCoreExtensions
{
    /// <summary>
    /// Gives this context the SQL Server handlers: SQL error classification for the <c>SafeExecution</c> ladder, parameterised
    /// stored procedures (<c>GetFromSql</c> / <c>OperateFromSql</c>) and model defaults (<c>CreatedDate</c> = <c>getdate()</c>, Guid keys =
    /// <c>NEWSEQUENTIALID()</c>). Registered in the context's own service provider, so other contexts are not affected.
    /// </summary>
    /// <example><code>options.UseSqlServer( connectionString ).UseEFCoreSqlServer()</code></example>
    /// <param name="optionsBuilder">The context options builder.</param>
    /// <returns>The same builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="optionsBuilder"/> is <see langword="null"/>.</exception>
    public static DbContextOptionsBuilder UseEFCoreSqlServer( this DbContextOptionsBuilder optionsBuilder )
    {
        ArgumentNullException.ThrowIfNull( optionsBuilder );

        var extension = optionsBuilder.Options.FindExtension<SqlServerEFCoreOptionsExtension>() ?? new SqlServerEFCoreOptionsExtension();

        ( (IDbContextOptionsBuilderInfrastructure) optionsBuilder ).AddOrUpdateExtension( extension );


        return optionsBuilder;
    }

    /// <summary>Typed version of <see cref="UseEFCoreSqlServer(DbContextOptionsBuilder)"/>.</summary>
    /// <typeparam name="TContext">The context type.</typeparam>
    /// <param name="optionsBuilder">The context options builder.</param>
    /// <returns>The same builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="optionsBuilder"/> is <see langword="null"/>.</exception>
    public static DbContextOptionsBuilder<TContext> UseEFCoreSqlServer< TContext >( this DbContextOptionsBuilder<TContext> optionsBuilder )
        where TContext : DbContext
        => (DbContextOptionsBuilder<TContext>) ( (DbContextOptionsBuilder) optionsBuilder ).UseEFCoreSqlServer();
}
