namespace ZhEaIsNsAaBn.EFCore.SqlServer;

/// <summary>SQL Server <see cref="IStoredProcedureExecutor"/>: <c>EXEC [schema].[proc] @A = @A, ...</c> with every value as a <see cref="SqlParameter"/>.</summary>
[ System.Diagnostics.CodeAnalysis.SuppressMessage( "Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Instantiated by DI through AddSingleton<IStoredProcedureExecutor, SqlServerStoredProcedureExecutor>()." ) ]
internal sealed class SqlServerStoredProcedureExecutor : IStoredProcedureExecutor
{
    public IReadOnlyList<TEntity> GetFromSql< TEntity >( DbContext dbContext, string storedName, int? cmdType, Dictionary<object, object>[] parameters )
        where TEntity : class
    {
        ArgumentNullException.ThrowIfNull( dbContext );

        var (sql, sqlParameters) = SqlServerParameters.StoredProcedureCommand( storedName, cmdType, parameters );


        return dbContext.Set<TEntity>().FromSqlRaw( sql, sqlParameters ).AsNoTracking().ToList();
    }

    public async Task<IReadOnlyList<TEntity>> GetFromSqlAsync< TEntity >(
            DbContext dbContext, string storedName, int? cmdType, Dictionary<object, object>[] parameters, CancellationToken cancellationToken
        )
        where TEntity : class
    {
        ArgumentNullException.ThrowIfNull( dbContext );

        var (sql, sqlParameters) = SqlServerParameters.StoredProcedureCommand( storedName, cmdType, parameters );


        return await dbContext.Set<TEntity>().FromSqlRaw( sql, sqlParameters ).AsNoTracking().ToListAsync( cancellationToken ).ConfigureAwait( false );
    }

    public int OperateFromSql( DbContext dbContext, string storedName, int? cmdType, Dictionary<object, object>[] parameters )
    {
        ArgumentNullException.ThrowIfNull( dbContext );

        var output           = RetValParameter();
        var (sql, arguments) = SqlServerParameters.StoredProcedureCommand( storedName, cmdType, parameters, output );


        dbContext.Database.ExecuteSqlRaw( sql, arguments );


        return output.Value is int value ? value : 0;
    }

    public async Task<int> OperateFromSqlAsync( DbContext dbContext, string storedName, int? cmdType, Dictionary<object, object>[] parameters, CancellationToken cancellationToken )
    {
        ArgumentNullException.ThrowIfNull( dbContext );

        var output           = RetValParameter();
        var (sql, arguments) = SqlServerParameters.StoredProcedureCommand( storedName, cmdType, parameters, output );


        await dbContext.Database.ExecuteSqlRawAsync( sql, arguments, cancellationToken ).ConfigureAwait( false );


        return output.Value is int value ? value : 0;
    }


    private static SqlParameter RetValParameter() => new() { ParameterName = "@retVal", DbType = DbType.Int32, Direction = ParameterDirection.Output };
}
