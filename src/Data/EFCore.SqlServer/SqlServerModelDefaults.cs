namespace ZhEaIsNsAaBn.EFCore.SqlServer;

/// <summary>SQL Server defaults for the base-context conventions: <c>CreatedDate</c> = <c>(getdate())</c>, Guid keys = <c>NEWSEQUENTIALID()</c>.</summary>
[ System.Diagnostics.CodeAnalysis.SuppressMessage( "Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Instantiated by DI through AddSingleton<IModelDefaultsProvider, SqlServerModelDefaults>()." ) ]
internal sealed class SqlServerModelDefaults : IModelDefaultsProvider
{
    public string? CreatedDateDefaultSql => "(getdate())";

    public string? GuidKeyDefaultSql => "NEWSEQUENTIALID()";
}
