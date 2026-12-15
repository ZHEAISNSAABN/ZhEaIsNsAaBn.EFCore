# ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers.EFCore
Maps EF Core database exceptions to the **`BaseResponse`** envelope through the failing context's **`IDbErrorClassifier`** - the same `Error` `dbContext.SaveChangesSafe[Async]()` returns, so the same HTTP status. Provider-neutral: no SqlClient, no provider package.

## Install
```
dotnet add package ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers.EFCore
```

## Quick start
```csharp
builder.Services.AddCustomExceptionHandlers()
                .WithDatabaseHandler()
                .Build();

builder.Services.AddEFCore()
                .WithDbContext<AppDbContext>( o => o.UseSqlServer( connectionString ) )
                .WithSqlServer()                 // the classifier the handler uses (ZhEaIsNsAaBn.EFCore.SqlServer)
                .Build();
```
`WithDatabaseHandler()` only records; `Build()` registers it after the built-in handlers and before the fallback.

## What it handles
| Exception | Error | Default status |
|---|---|---|
| `DbUpdateConcurrencyException` | Core `Classify()` -> `ConcurrencyException` | 409 |
| `DbUpdateException` | `Entries[0].Context.GetDbErrorClassifier()?.Classify( ex )` (e.g. `UniqueConstraintViolation` 409, `ConstraintViolation` 500) | by code |
| `DbUpdateException` - no entries, no classifier on that context, not recognised, or context already disposed | `Unknown` | 500 |
| anything else, **a bare `SqlException` included** | not handled -> next handler / fallback | - |

- The classifier comes from **the context that failed**, so two contexts with different providers each get their own classification.
- Logs once with event id 3 (`Critical`, the error code).

## Targets
`net8.0` (EF Core 9) and `net10.0` (EF Core 10). The `net8.0` asset is a compatibility target for apps still on .NET 8; it leaves when they do, in a major version.

## Dependencies
- `ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers` - builder, `BaseExceptionHandler`
- `ZhEaIsNsAaBn.EFCore` - `IDbErrorClassifier`, `GetDbErrorClassifier()`, concurrency `Classify()`
