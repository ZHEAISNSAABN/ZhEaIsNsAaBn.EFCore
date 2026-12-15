# ZhEaIsNsAaBn.EFCore
EF Core building blocks for .NET: base `DbContext`s, fluent registration, `DbContext` extensions that return `LayerResponse` (save, transactions, tracked reads, stored procedures), auditing and soft delete, value converters and a classified database-error ladder - provider-neutral, with SQL Server as the first provider package. No repository or unit-of-work classes: the `DbContext` is the unit of work and `DbSet` the repository.

## Packages
| Package | What it is | Docs |
|---|---|---|
| `ZhEaIsNsAaBn.APPSettings` | Application settings: per-environment values picked by the bound `EnvironmentSettings`. Zero dependencies. | [APPSettings](https://hassanragai.dev/Documentations/EFCore/APPSettings/) |
| `ZhEaIsNsAaBn.ViewModels` | Shared models: `PagedResult<T>`, `OrderDirection`. Zero dependencies. | [ViewModels](https://hassanragai.dev/Documentations/EFCore/ViewModels/) |
| `ZhEaIsNsAaBn.EFCore` | The provider-neutral core: base contexts, builder, extensions, auditing, soft delete, error ladder. | [EFCore](https://hassanragai.dev/Documentations/EFCore/EFCore/) |
| `ZhEaIsNsAaBn.EFCore.Identity` | Opt-in ASP.NET Core Identity base `DbContext`s with the shared conventions. Core stays Identity-free. | [EFCore.Identity](https://hassanragai.dev/Documentations/EFCore/EFCore.Identity/) |
| `ZhEaIsNsAaBn.EFCore.PhoneNumbers` | Opt-in `PhoneNumber` columns as E.164 text (libphonenumber), configurable default region. Core stays libphonenumber-free. | [EFCore.PhoneNumbers](https://hassanragai.dev/Documentations/EFCore/EFCore.PhoneNumbers/) |
| `ZhEaIsNsAaBn.EFCore.SqlServer` | SQL Server provider: error classification, stored procedures, model defaults, per `DbContext`. | [EFCore.SqlServer](https://hassanragai.dev/Documentations/EFCore/EFCore.SqlServer/) |
| `ZhEaIsNsAaBn.AspNetCore.ExceptionHandlers.EFCore` | Database exceptions as the `BaseResponse` envelope, classified by the failing context. | [ExceptionHandlers.EFCore](https://hassanragai.dev/Documentations/EFCore/ExceptionHandlers.EFCore/) |

## Install
```
dotnet add package ZhEaIsNsAaBn.EFCore
dotnet add package ZhEaIsNsAaBn.EFCore.SqlServer
dotnet add package ZhEaIsNsAaBn.EFCore.PhoneNumbers   # optional: PhoneNumber columns
dotnet add package ZhEaIsNsAaBn.EFCore.Identity       # optional: ASP.NET Core Identity base contexts
```

## Quick start
```csharp
services.AddEFCore()
        .WithDbContext<AppDbContext>( o => o.UseSqlServer( connectionString ) )
        .WithSqlServer()                          // provider handlers for this context
        .AsFactoryPool()                          // or AsScoped() (default) / AsCustom( lifetime )
        .Build();                                 // every services.Add* call happens here

// in an app service that gets AppDbContext injected
_dbContext.Orders.Add( order );
LayerResponse<int> saved = await _dbContext.SaveChangesSafeAsync( cancellationToken );   // rows written, or the classified error
```

## Targets
`net8.0` (EF Core 9) and `net10.0` (EF Core 10) for every package. The `net8.0` asset is a compatibility target for apps still on .NET 8; it leaves when they do, in a major version.

## Branches
`Dev` (default) -> `UAT` -> `Prod`. Dev/UAT publish prereleases to GitHub Packages; Prod publishes to nuget.org.

## License
MIT. See [LICENSE](LICENSE).
