namespace ZhEaIsNsAaBn.EFCore.SqlServer;

/// <summary>
/// SQL Server <see cref="IDbErrorClassifier"/>: concurrency conflicts, failed saves and <see cref="SqlException"/>s by error number.
/// Registered per context by <c>UseEFCoreSqlServer()</c>; also usable directly where no context is at hand (e.g. an
/// ASP.NET Core exception handler).
/// </summary>
public sealed class SqlServerDbErrorClassifier : IDbErrorClassifier
{
    private SqlServerDbErrorClassifier() { }


    /// <summary>The shared, stateless instance.</summary>
    public static SqlServerDbErrorClassifier Instance { get; } = new();


    /// <inheritdoc />
    public Error? Classify( Exception exception )
        => exception switch
               {
                   DbUpdateConcurrencyException concurrency => concurrency.Classify(),
                   DbUpdateException update                 => update.Classify(),
                   SqlException sql                         => sql.Classify(),
                   _                                        => null
               };
}
