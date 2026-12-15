# Getting started

## Register the handler
```csharp
builder.Services.AddCustomExceptionHandlers()
                .WithDatabaseHandler()
                .Build();
```
`Build()` places the database handler after the built-in handlers and before the fallback.

## How classification works
A `DbUpdateException` is classified by the `IDbErrorClassifier` of **the context that failed** (`Entries[0].Context`), so contexts with different providers each get their own classification - the same `Error`, and therefore the same HTTP status, that `SaveChangesSafeAsync` would have returned. A concurrency conflict maps to `ConcurrencyException` (409). Anything unrecognised, a bare `SqlException` included, falls through to the next handler.

## Pair it with a provider
The handler is provider-neutral; classification quality comes from the provider package registered on the context, for example `WithSqlServer()` from `ZhEaIsNsAaBn.EFCore.SqlServer`.
