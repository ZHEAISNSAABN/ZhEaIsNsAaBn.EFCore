using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace ZhEaIsNsAaBn.EFCore.SqlServer;

/// <summary>
/// Adds the SQL Server handlers (<see cref="IDbErrorClassifier"/>, <see cref="IStoredProcedureExecutor"/>,
/// <see cref="IModelDefaultsProvider"/>) to one context's internal service provider. Contexts without it get none.
/// </summary>
internal sealed class SqlServerEFCoreOptionsExtension : IDbContextOptionsExtension
{
    public SqlServerEFCoreOptionsExtension() => Info = new ExtensionInfo( this );


    public DbContextOptionsExtensionInfo Info { get; }


    public void ApplyServices( IServiceCollection services )
    {
        services.AddSingleton<IDbErrorClassifier>( SqlServerDbErrorClassifier.Instance );
        services.AddSingleton<IStoredProcedureExecutor, SqlServerStoredProcedureExecutor>();
        services.AddSingleton<IModelDefaultsProvider, SqlServerModelDefaults>();
    }

    public void Validate( IDbContextOptions options ) { }


    private sealed class ExtensionInfo( IDbContextOptionsExtension extension ) : DbContextOptionsExtensionInfo( extension )
    {
        public override bool IsDatabaseProvider => false;

        public override string LogFragment => "using ZhEaIsNsAaBn.EFCore.SqlServer ";

        public override int GetServiceProviderHashCode() => 0;

        public override bool ShouldUseSameServiceProvider( DbContextOptionsExtensionInfo other ) => other is ExtensionInfo;

        public override void PopulateDebugInfo( IDictionary<string, string> debugInfo )
        {
            ArgumentNullException.ThrowIfNull( debugInfo );

            debugInfo[ "ZhEaIsNsAaBn:SqlServerEFCore" ] = "1";
        }
    }
}
