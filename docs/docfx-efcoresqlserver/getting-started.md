# Getting started

## Add the provider to a context
```csharp
services.AddEFCore()
        .WithDbContext<AppDbContext>( o => o.UseSqlServer( connectionString ) )
        .WithSqlServer()
        .Build();
```
Without the builder: `o.UseSqlServer( connectionString ).UseEFCoreSqlServer()`.

## What changes
- **Classification:** a duplicate key, a foreign-key conflict, a deadlock or a timeout becomes a stable `Error` code (`UniqueConstraintViolation`, `ForeignKey`, `DeadlockVictim`, `RequestTimeout`, ...) instead of a raw `SqlException`. `AdditionalData` carries the number, message, procedure, line, database and user - never the connection string.
- **Stored procedures:** `GetFromSqlAsync<T>` / `OperateFromSqlAsync` build a parameterised `EXEC [schema].[proc] @A = @A, ...`; only validated names enter the SQL text, every value travels as a `SqlParameter`.
- **Model defaults:** `CreatedDate` defaults to `(getdate())`, Guid keys to `NEWSEQUENTIALID()`.

## Localize the error texts
Register `SqlErrorTexts.ResourceManager` (with `DatabaseErrorTexts.ResourceManager` from the core package) with `AddErrorLocalization`. English and Arabic ship in the box, keyed by error code.
