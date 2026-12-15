# Getting started

## 1. Register the context
```csharp
services.AddEFCore()
        .WithDbContext<AppDbContext>( o => o.UseSqlServer( connectionString ) )
        .WithSqlServer()          // provider handlers for this context
        .AsFactoryPool()          // or AsScoped() (default)
        .Build();
```
`With*` calls only record; `Build()` performs every `services.Add*`. Provider handlers (`WithSqlServer()`) apply to the most recent `WithDbContext<T>()` and live in that context's own EF service provider, so two contexts can use different providers.

## 2. Derive from a base context
`BaseDbContext<T>` (or `BaseIdentityDbContext<...>` from the ZhEaIsNsAaBn.EFCore.Identity package) applies the shared conventions: required `CreatedDate`, decimal precision, restrict-delete foreign keys, provider database defaults. `OnModelCreating` is sealed; override `CustomConfiguration`. The conventions are configurable, not forced - override `Conventions` with a `ModelConventions` to turn any of them off (or the opt-in `EnumsAsText` / `UlongAsText` on); not overriding keeps the full default set. `PhoneNumber` columns are opt-in through the ZhEaIsNsAaBn.EFCore.PhoneNumbers package.

## 3. Save and read with results, not exceptions
`SaveChangesSafeAsync`, `GetTrackingAsync`, `ExecuteInTransactionAsync`, `GetFromSqlAsync` return `LayerResponse`: success with a value, or the classified `Error` (stable code, English message, additional data). Cancellation always propagates.

## 4. Turn on auditing and soft delete
`WithAuditing<TId>( o => o.SystemUser( 1, "system" ) )` stamps created/updated/deleted fields from `ICurrentUserProvider<TId>`; `WithSoftDeleteFilter()` hides soft-deleted rows behind a query filter. Bulk `ExecuteUpdate`/`ExecuteDelete` go through `AuditedExecuteUpdateAsync` / `AuditedExecuteDeleteAsync` / `RestoreAsync` for the same rules.

## 5. Localize the error texts
Register `DatabaseErrorTexts.ResourceManager` (and `SqlErrorTexts.ResourceManager` from the SQL Server package) with `AddErrorLocalization` so classified errors answer in the request culture. English and Arabic ship in the box, keyed by error code.

## What this package is not
No repository or unit-of-work classes - the `DbContext` is the unit of work. No database driver - provider packages supply classification, stored procedures and model defaults per context.
