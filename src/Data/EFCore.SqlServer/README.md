# ZhEaIsNsAaBn.EFCore.SqlServer
SQL Server provider: SQL error classification, parameterised stored procedures and model defaults for **ZhEaIsNsAaBn.EFCore**, set **per `DbContext`**.

## Install
```
dotnet add package ZhEaIsNsAaBn.EFCore.SqlServer
```

## Quick start
```csharp
services.AddEFCore()
        .WithDbContext<AppDbContext>( o => o.UseSqlServer( connectionString ) )
        .WithSqlServer()                 // applies to AppDbContext (the most recent WithDbContext)
        .AsFactoryPool( 8 )
        .WithDbContext<ReportsDbContext>( o => o.UseSqlServer( reportsConnectionString ) )   // no provider handlers
        .Build();
```
`WithSqlServer()` only records; `Build()` adds the handlers to that context's options in every mode. They live in the context's own EF service provider, so other contexts are not affected.

Without the Core builder:
```csharp
services.AddDbContext<AppDbContext>( o => o.UseSqlServer( connectionString ).UseEFCoreSqlServer() );
```

## What it adds
| Core contract | SQL Server implementation |
|---|---|
| `IDbErrorClassifier` | `SqlServerDbErrorClassifier`: `DbUpdateException` / `SqlException` -> `Error` by SQL error number (unique 2627/2601, FK 547, null 515, too long 8152, deadlock 1205, timeout -2, ...) |
| `IStoredProcedureExecutor` | `EXEC [schema].[proc] @A = @A, ...` with one `SqlParameter` per key (`null` -> `DBNull`), optional `@CmdType`, `@retVal` output for `OperateFromSql`; names validated |
| `IModelDefaultsProvider` | `CreatedDate` default `(getdate())`, Guid keys `NEWSEQUENTIALID()` |

## Error texts and localization
Classified errors carry a stable `Error.Code` and an English `Error.Message`. The built-in texts (English + Arabic) ship as resources keyed by code; register them with error localization so a classified error answers in the request culture:
```csharp
services.AddErrorLocalization( o => o
    .AddResources( DatabaseErrorTexts.ResourceManager )   // ZhEaIsNsAaBn.EFCore
    .AddResources( SqlErrorTexts.ResourceManager ) );     // this package
```
App sources registered before these win, so any text can be overridden per app. Without localization, the English message is used as-is.

## Features
- **`WithSqlServer()`** on the Core builder (primary) and **`UseEFCoreSqlServer()`** on `DbContextOptionsBuilder` (and the typed builder; `WithSqlServer()` delegates to it).
- **`Classify( DbUpdateException )`, `Classify( SqlException )`** extensions and **`SqlExceptions`** errors. `Error.AdditionalData` holds the error number, message, procedure, line, and the database and user names - **never the connection string, password or token**.
- **`SqlServerParameters.GetSqlParameters`** - builds the `EXEC` text and parameters by hand.

## Targets
`net8.0` (EF Core 9) and `net10.0` (EF Core 10). The `net8.0` asset is a compatibility target for apps still on .NET 8; it leaves when they do, in a major version.

## Dependencies
- `Microsoft.Data.SqlClient` - SQL error numbers, parameters
- `ZhEaIsNsAaBn.EFCore` - the contracts
