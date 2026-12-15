# ZhEaIsNsAaBn.EFCore
EF Core building blocks: base `DbContext`s, fluent registration, **`DbContext` extensions that return `LayerResponse`** (save, transactions, tracked reads, stored procedures), auditing and soft delete (interceptor + audited bulk operations), value converters and the classified error ladder. **No repository or unit-of-work classes**: the `DbContext` is the unit of work and `DbSet` the repository. **Provider-neutral**: SQL Server behaviour comes from **ZhEaIsNsAaBn.EFCore.SqlServer**.

## Install
```
dotnet add package ZhEaIsNsAaBn.EFCore
dotnet add package ZhEaIsNsAaBn.EFCore.SqlServer   # SQL Server: error classification, stored procedures, defaults
dotnet add package ZhEaIsNsAaBn.EFCore.PhoneNumbers   # optional: PhoneNumber columns (libphonenumber)
dotnet add package ZhEaIsNsAaBn.EFCore.Identity       # optional: ASP.NET Core Identity base contexts
```

## Quick start
```csharp
services.AddEFCore()
        .WithDbContext<AppDbContext>( o => o.UseSqlServer( connectionString ) )
        .WithSqlServer()                          // provider handlers for this context (ZhEaIsNsAaBn.EFCore.SqlServer)
        .AsFactoryPool()                          // or AsScoped() (default) / AsCustom( lifetime )
        .Build();                                 // every services.Add* call happens here

public sealed class AppDbContext( DbContextOptions<AppDbContext> options ) : BaseDbContext<AppDbContext>( options, typeof( AppDbContext ).Assembly )
{
    public override void CustomConfiguration( ModelBuilder modelBuilder ) { /* model configuration */ }
}

// in an app service that gets AppDbContext injected
_dbContext.Orders.Add( order );
LayerResponse<int> saved = await _dbContext.SaveChangesSafeAsync( cancellationToken );   // rows written, or the classified error

LayerResponse<Order?> tracked = await _dbContext.GetTrackingAsync<Order>( id, cancellationToken );
```
Reads by criteria go through plain EF Core (`Set<T>().AsNoTracking()...`). Apps may still write their own domain repositories on `DbContext` and register them with plain DI (`services.AddScoped<IOrderRepository, OrderRepository>()`).

## Saving
- **`dbContext.SaveChangesSafe()` / `SaveChangesSafeAsync( ct )`** -> `LayerResponse<int>`: every pending change in one batch; `ConcurrencyException`, the provider's error (duplicate key, required field, ...) or `Unknown`. Cancellation propagates.
- Write with EF Core itself (`Add`, `Update`, `Remove`, `AddRange`, ...), then save once.

## Transactions
```csharp
var result = await dbContext.ExecuteInTransactionAsync( async ct =>
{
    dbContext.Orders.Add( order );
    dbContext.Stock.Update( item );

    return await dbContext.SaveChangesSafeAsync( ct );
}, IsolationLevel.ReadCommitted, cancellationToken );   // commits only on success, rolls back otherwise
```
- `ExecuteInTransactionAsync` runs through the execution strategy, so it works with `EnableRetryOnFailure`; the work may run again on a transient failure, so keep it repeatable.
- `BeginTransactionSafe[Async]` / `CommitTransactionSafe[Async]` / `RollbackTransactionSafe[Async]` for manual control (not with a retrying strategy). Default isolation: **`ReadCommitted`**.
- All return `LayerResponse`; misuse returns `TransactionAlreadyStarted` / `NoActiveTransaction`.

## Auditing and soft delete
```csharp
services.AddSingleton<ICurrentUserProvider<int>, HttpUserProvider>();   // singleton, reads IHttpContextAccessor

services.AddEFCore()
        .WithDbContext<AppDbContext>( o => o.UseSqlServer( connectionString ) )
        .WithSqlServer()
        .WithAuditing<int>( o => o.SystemUser( 1, "system" ).HardDelete<AuditLog>() )   // o.TimeProvider = ... for tests
        .WithSoftDeleteFilter()
        .AsFactoryPool()
        .Build();
```
| On `SaveChanges` | Stamps | Never |
|---|---|---|
| **Added** | `CreatedDate`, `CreatedById`, `CreatedByUser` | - |
| **Modified** | `UpdatedDate`, `UpdatedById`, `UpdatedByUser` | writes the created fields, the soft-delete flag or the deleted fields - a disconnected `Update( entity )` can't reset them, and **an update never brings a soft-deleted row back** |
| **Deleted** | soft delete: flag + `DeletedDate`, `DeletedById`, `DeletedByUser` (row stays, **owned entities kept unchanged**); **edits made before `Remove()` are saved too** (not the created fields) | - when the type has no flag or is `HardDelete<T>()`: a real delete |

- **Fields** come from the Domain interfaces (`IBaseTrackableEntity`, `IBaseTransactionEntity<TId>`, `IDeletableEntity<TId>`) **or** the Domain attributes (`[CreatedDate]`, `[SoftDeleteFlag]`, ...; an attribute wins). Entities with neither are left alone.
- **User:** `ICurrentUserProvider<TId>` (`Id`, `Name`; no name -> the key's text); no user / none registered -> `SystemUser( id, name )` (required). **Without a user, a creator the app already set is kept** on insert (`CreatedById` / `CreatedByUser` non-default, e.g. a background job; an id without a name gets the id's text); `Updated*` / `Deleted*` are always the system user then. **Time:** `TimeProvider.GetLocalNow().DateTime` (default `TimeProvider.System`), **always** - `CreatedDate` too, even when the column has a database default (`getdate()`).
- **Pooling:** with `AsFactoryPool()` the interceptor is created once and shared by every pooled context, so `ICurrentUserProvider<TId>` **must be a singleton reading ambient state**. Scoped / custom contexts get a new interceptor per scope.
- **Per context:** only contexts with `WithAuditing` are audited; **`BaseDbContext` does not stamp `UpdatedDate` itself** (one place only).
- **`WithSoftDeleteFilter()`**: every root entity with a flag gets the query filter `!flag` (joined with an existing filter; on EF 10 a named filter `ZhEaIsNsAaBn.SoftDelete` unless the type already has an unnamed one). `IgnoreQueryFilters()` shows deleted rows.
- Without the builder: `options.UseAuditing<int>( o => o.SystemUser( 1, "system" ), currentUser ).UseSoftDeleteFilter()`.
- `ConfigureDbContextOptions( ( serviceProvider, options ) => ... )` is the hook behind it: the request scope for scoped contexts, the root provider for the pool.

**Bulk operations** (`ExecuteUpdate` / `ExecuteDelete` bypass `SaveChanges`): same rules, same fields; pass the context the query came from (an EF query doesn't expose it). Return `LayerResponse<int>` (rows), errors through the `SafeExecution` ladder.
```csharp
await db.Orders.Where( o => o.Expired ).AuditedExecuteUpdateAsync( db, s => s.SetProperty( o => o.Status, "Closed" ) );   // + Updated*
await db.Orders.Where( o => o.Expired ).AuditedExecuteDeleteAsync( db );          // soft (skips rows already deleted) or real
await db.Orders.IgnoreQueryFilters().Where( o => o.Id == id ).RestoreAsync( db );  // clears Deleted*, stamps Updated*
```
`AuditedUpdateSetters<T>.SetProperty( property, value | valueExpression )` is one API for EF 9 (`SetPropertyCalls`) and EF 10 (`UpdateSettersBuilder`). A context without auditing, or `Restore` on a type without a flag -> `InvalidOperationException`. **`Restore` needs `IgnoreQueryFilters()`** when the filter is on (it ignores every filter - keep your own tenant condition in the `Where`).

## DbContext lifetime and parallel work
- A `DbContext` is **not thread-safe** and is never shared across threads. There is no shared lock.
- **One scoped context per request.** App services in a request share it: inject the context, or `IDbContextProvider<T>` (`GetDbContext()` returns the shared one).
- **Parallel work:** each task gets **its own context** and disposes it:
  ```csharp
  await Task.WhenAll( items.Select( async item =>
  {
      await using var own = await provider.GetDbContextAsync( singleInstance: false );   // or factory.CreateDbContextAsync()
      own.Items.Add( item );
      await own.SaveChangesSafeAsync( cancellationToken );
  } ) );
  ```
  `singleInstance: false` needs a factory: register with `AsFactoryPool()` (or register an `IDbContextFactory<T>` yourself).
- The provider disposes the shared context it created from the factory (a pooled context goes back to the pool).

## Configuration
| Builder call | Registers |
|---|---|
| `AsScoped()` (default) | `AddDbContext` scoped + scoped `IDbContextProvider<T>` |
| `AsCustom( lifetime )` | `AddDbContext` with `lifetime` + provider with the same lifetime |
| `AsFactoryPool( poolSize = 1024 )` | `AddPooledDbContextFactory` + scoped provider over the factory |
| `ConfigureDbContextOptions( o => ... )` | an extra options action for **this** context, after the `WithDbContext` one, in every mode (used by provider packages: `WithSqlServer()`) |
| `ConfigureDbContextOptions( ( sp, o ) => ... )` | same, with EF's service provider (scope, or root for the pool) |
| `WithAuditing<TId>( o => ... )` | `AuditInterceptor<TId>` on this context's options (user provider from DI); last call wins |
| `WithSoftDeleteFilter()` | the `!flag` query filter on this context's model |

## Model conventions
`BaseDbContext<T>` (and `BaseIdentityDbContext<...>` from ZhEaIsNsAaBn.EFCore.Identity) apply shared conventions around `CustomConfiguration` and the assembly configurations. **Not configuring them keeps the full default set** - the fallback. Override `Conventions` to turn conventions off, or the opt-in ones on:
```csharp
protected override ModelConventions Conventions => new() { DecimalPrecision = false, EnumsAsText = true };
// or: protected override ModelConventions Conventions => ModelConventions.None;   // everything off
```
| Convention | Default | What it does |
|---|---|---|
| `BaseEntityDefaults` | on | `CreatedDate` required + provider default SQL (`getdate()` on SQL Server) |
| `DecimalPrecision` (`DecimalPrecisionValue` / `DecimalScale`) | on, 18 / 2 | precision and scale on every `decimal` property |
| `RestrictDeleteBehaviors` | on | every foreign key deletes with `Restrict`; a configuration can still set a cascade per relationship |
| `OwnershipClientCascade` | on | an ownership key still `Restrict` after the configurations becomes `ClientCascade` (owned entity goes with its owner, database FK stays `NO ACTION`) |
| `StatusUserMaxLength` (`StatusUserMaxLengthValue`) | on, 50 | maximum length on `StatusUser` |
| `GuidKeyDefaultSql` | on | Guid keys get the provider default SQL (`NEWSEQUENTIALID()` on SQL Server); no-op without a provider package |
| `ApplyConfigurationsFromAssembly` | on | every `IEntityTypeConfiguration<T>` in the configuration assembly is applied |
| `EnumsAsText` | off | enums stored by name as Unicode text of 50 (`nvarchar(50)`) |
| `UlongAsText` | off | `ulong` stored as Unicode text of 20 (`nvarchar(20)`) |

`ModelConventions.Default` is the full set above; `ModelConventions.None` is every toggle off. The first three run before `CustomConfiguration`, the rest after the assembly configurations - so `EnumsAsText` / `UlongAsText` also cover entities a configuration introduced.

## Error texts and localization
Classified errors carry a stable `Error.Code` and an English `Error.Message`. The built-in texts (English + Arabic) ship as resources keyed by code; register them with error localization so a classified error answers in the request culture:
```csharp
services.AddErrorLocalization( o => o
    .AddResources( DatabaseErrorTexts.ResourceManager )   // this package
    .AddResources( SqlErrorTexts.ResourceManager ) );     // ZhEaIsNsAaBn.EFCore.SqlServer
```
App sources registered before these win, so any text can be overridden per app. Without localization, the English message is used as-is.

## Providers
Each context picks its provider: `.WithSqlServer()` after its `WithDbContext<T>()` (or `options.UseEFCoreSqlServer()` without the builder). Handlers live in that context's EF service provider, so two contexts can differ.

| Contract | Used by | Without a provider |
|---|---|---|
| `IDbErrorClassifier` | `SafeExecution` - every `DbContext` extension here | concurrency -> `ConcurrencyException`; anything else -> `Unknown` |
| `IStoredProcedureExecutor` | `GetFromSql[Async]`, `OperateFromSql[Async]` | `InvalidOperationException` |
| `IModelDefaultsProvider` | `CreatedDate` and Guid-key default SQL | no database default (the app sets `CreatedDate`) |

## Features
- **`BaseDbContext<T>`** (Identity: `BaseIdentityDbContext<...>` in ZhEaIsNsAaBn.EFCore.Identity) - shared model conventions (required `CreatedDate`, decimals precision 18 / scale 2, restrict-delete FKs, provider database defaults), each configurable through `Conventions` / `ModelConventions` with the full set as the fallback (audit fields: `WithAuditing`); `OnModelCreating` is sealed, override `CustomConfiguration`.
- **`PhoneNumber` columns are opt-in** - this package has no libphonenumber dependency. Add **ZhEaIsNsAaBn.EFCore.PhoneNumbers** and one line, `modelBuilder.ConfigurePhoneNumberProperties()` in `CustomConfiguration` (optional default region for national-format numbers). Without it, a model with `PhoneNumber` properties fails to build - loud, never a silent wrong mapping.
- **Saving** (`DbContextSaveExtensions`) - `SaveChangesSafe[Async]` -> `LayerResponse<int>`.
- **Transactions** (`DbContextTransactionExtensions`) - `ExecuteInTransactionAsync`, `Begin` / `Commit` / `RollbackTransactionSafe[Async]`.
- **Reads** (`DbContextReadExtensions`) - `GetTracking[Async]( id )` -> `LayerResponse<TEntity?>` (success with `null` when no row has the key); `GetPaged[Async]( page, pageSize )` on any `IQueryable<T>`, a plain LINQ operator (database errors throw).
- **Stored procedures** - `GetFromSql[Async]<T>` -> `LayerResponse<IReadOnlyList<T>>`, `OperateFromSql[Async]` -> `LayerResponse<int>`, run by the context's `IStoredProcedureExecutor` (parameterised, validated names, optional `@CmdType`); invalid names and a missing provider throw.
- **`IDbContextProvider<T>`** - the request's shared context, or a fresh one from the factory for a task.
- **Optional filters** (`QueryableExtensions`), **sorting by name** (`DataCollectionExtensions`).
- **Error ladder** - `SafeExecution.ExecuteSafe[Async]( action, classifier )`: cancellation always propagates, `DbUpdateConcurrencyException` -> `ConcurrencyException`, then `classifier?.Classify( ex ) ?? Error.Unknown( ex )`. The extensions pass `dbContext.GetDbErrorClassifier()`.

## Targets
`net8.0` (EF Core 9) and `net10.0` (EF Core 10). The `net8.0` asset is a compatibility target for apps still on .NET 8; it leaves when they do, in a major version.

## Dependencies
- `Microsoft.EntityFrameworkCore.Relational` - data access (no database driver)
- `LinqKit.Microsoft.EntityFrameworkCore` - OR filters
- `ZhEaIsNsAaBn.Domain`, `ZhEaIsNsAaBn.LayerResponse`, `ZhEaIsNsAaBn.ViewModels`
