namespace ZhEaIsNsAaBn.EFCore;

/// <summary>
/// Runs stored procedures for <see cref="DbContextReadExtensions.GetFromSql{TEntity}"/> and
/// <see cref="DbContextReadExtensions.OperateFromSql(DbContext, string, int?, Dictionary{object, object}[])"/>. Supplied per <see cref="DbContext"/> by a provider package
/// (e.g. <c>options.UseEFCoreSqlServer()</c>). Every value travels as a parameter; names are validated identifiers.
/// </summary>
public interface IStoredProcedureExecutor
{
    /// <summary>Runs <paramref name="storedName"/> and maps the rows to <typeparamref name="TEntity"/> (no tracking).</summary>
    /// <typeparam name="TEntity">A type in the model (usually keyless).</typeparam>
    /// <param name="dbContext">The context.</param>
    /// <param name="storedName">The procedure name; a constant, never user input.</param>
    /// <param name="cmdType">The <c>CmdType</c> value; <see langword="null"/> to leave it out.</param>
    /// <param name="parameters">The procedure parameters; keys are names.</param>
    /// <returns>The rows.</returns>
    /// <exception cref="ArgumentException"><paramref name="storedName"/> or a parameter name isn't a valid identifier.</exception>
    IReadOnlyList<TEntity> GetFromSql< TEntity >( DbContext dbContext, string storedName, int? cmdType, Dictionary<object, object>[] parameters )
        where TEntity : class;

    /// <summary>Async version of <see cref="GetFromSql{TEntity}"/>.</summary>
    /// <typeparam name="TEntity">A type in the model (usually keyless).</typeparam>
    /// <param name="dbContext">The context.</param>
    /// <param name="storedName">The procedure name; a constant, never user input.</param>
    /// <param name="cmdType">The <c>CmdType</c> value; <see langword="null"/> to leave it out.</param>
    /// <param name="parameters">The procedure parameters; keys are names.</param>
    /// <param name="cancellationToken">Token to cancel the query.</param>
    /// <returns>The rows.</returns>
    /// <exception cref="ArgumentException"><paramref name="storedName"/> or a parameter name isn't a valid identifier.</exception>
    Task<IReadOnlyList<TEntity>> GetFromSqlAsync< TEntity >(
        DbContext dbContext, string storedName, int? cmdType, Dictionary<object, object>[] parameters, CancellationToken cancellationToken
    )
        where TEntity : class;

    /// <summary>Runs <paramref name="storedName"/> as a command and returns its <c>retVal</c> output (0 when it is <c>NULL</c>).</summary>
    /// <param name="dbContext">The context.</param>
    /// <param name="storedName">The procedure name; a constant, never user input.</param>
    /// <param name="cmdType">The <c>CmdType</c> value; <see langword="null"/> to leave it out.</param>
    /// <param name="parameters">The procedure parameters; keys are names (<c>retVal</c> is reserved).</param>
    /// <returns>The <c>retVal</c> value.</returns>
    /// <exception cref="ArgumentException"><paramref name="storedName"/> or a parameter name isn't a valid identifier.</exception>
    int OperateFromSql( DbContext dbContext, string storedName, int? cmdType, Dictionary<object, object>[] parameters );

    /// <summary>Async version of <see cref="OperateFromSql"/>.</summary>
    /// <param name="dbContext">The context.</param>
    /// <param name="storedName">The procedure name; a constant, never user input.</param>
    /// <param name="cmdType">The <c>CmdType</c> value; <see langword="null"/> to leave it out.</param>
    /// <param name="parameters">The procedure parameters; keys are names (<c>retVal</c> is reserved).</param>
    /// <param name="cancellationToken">Token to cancel the call.</param>
    /// <returns>The <c>retVal</c> value.</returns>
    /// <exception cref="ArgumentException"><paramref name="storedName"/> or a parameter name isn't a valid identifier.</exception>
    Task<int> OperateFromSqlAsync( DbContext dbContext, string storedName, int? cmdType, Dictionary<object, object>[] parameters, CancellationToken cancellationToken );
}
