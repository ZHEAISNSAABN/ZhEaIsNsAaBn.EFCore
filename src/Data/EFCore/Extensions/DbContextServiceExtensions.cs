using Microsoft.EntityFrameworkCore.Infrastructure;
using ZhEaIsNsAaBn.EFCore;

// ReSharper disable once CheckNamespace
namespace Microsoft.EntityFrameworkCore;

/// <summary>
/// Reads the provider handlers registered for one <see cref="DbContext"/> through an <c>IDbContextOptionsExtension</c> (e.g.
/// <c>UseEFCoreSqlServer()</c>). They live in the context's internal service provider, so each context can use a different
/// provider; they are never resolved from the app's DI container.
/// </summary>
public static class DbContextServiceExtensions
{
    /// <summary>The context's error classifier.</summary>
    /// <param name="dbContext">The context.</param>
    /// <returns>The classifier, or <see langword="null"/> when no provider registered one.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="dbContext"/> is <see langword="null"/>.</exception>
    public static IDbErrorClassifier? GetDbErrorClassifier( this DbContext dbContext ) => Find<IDbErrorClassifier>( dbContext );

    /// <summary>The context's stored-procedure executor.</summary>
    /// <param name="dbContext">The context.</param>
    /// <returns>The executor, or <see langword="null"/> when no provider registered one.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="dbContext"/> is <see langword="null"/>.</exception>
    public static IStoredProcedureExecutor? GetStoredProcedureExecutor( this DbContext dbContext ) => Find<IStoredProcedureExecutor>( dbContext );

    /// <summary>The context's model defaults.</summary>
    /// <param name="dbContext">The context.</param>
    /// <returns>The defaults, or <see langword="null"/> when no provider registered them.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="dbContext"/> is <see langword="null"/>.</exception>
    public static IModelDefaultsProvider? GetModelDefaultsProvider( this DbContext dbContext ) => Find<IModelDefaultsProvider>( dbContext );


    /// <summary>The executor, or a clear <see cref="InvalidOperationException"/>.</summary>
    internal static IStoredProcedureExecutor RequireStoredProcedureExecutor( this DbContext dbContext )
        => dbContext.GetStoredProcedureExecutor()
           ?? throw new InvalidOperationException( $"No stored-procedure executor is registered for {dbContext.GetType().Name}. Add a provider to its options, "
                                                   + "e.g. options.UseSqlServer( connectionString ).UseEFCoreSqlServer() (ZhEaIsNsAaBn.EFCore.SqlServer)." );

    private static T? Find< T >( DbContext dbContext )
        where T : class
    {
        ArgumentNullException.ThrowIfNull( dbContext );

        return dbContext.GetInfrastructure().GetService<T>();
    }
}
