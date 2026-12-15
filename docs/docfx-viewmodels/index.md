# ZhEaIsNsAaBn.ViewModels
Shared models for .NET apps: `PagedResult<T>`, `OrderDirection` and per-environment settings. Zero dependencies.

## Install
```
dotnet add package ZhEaIsNsAaBn.ViewModels
```

## Quick start
```csharp
using ZhEaIsNsAaBn.ViewModels;

// Startup: bind the "EnvironmentSettings" section once
EnvironmentHelper.Settings = configuration.GetSection( EnvironmentSettings.SettingName ).Get<EnvironmentSettings>();

var apiUrl = new EnvironmentBaseSettings { Dev = "https://dev", UAT = "https://uat", Production = "https://api" }.GetValue();
```

## Configuration
| Key | Default | Description |
|---|---|---|
| `EnvironmentSettings:IsDevelopment` | `true` if `ASPNETCORE_ENVIRONMENT` / `DOTNET_ENVIRONMENT` is `Development`, else `false` | Use the `Dev` values |
| `EnvironmentSettings:IsProduction` | `false` | Use the `Production` values (when not development) |

## Features
- **`PagedResult<T>`** - page number, size, totals and items; `HasNextPage`. In the `Microsoft.EntityFrameworkCore` namespace.
- **`OrderDirection`** - `None`, `Ascending`, `Descending`. In the `Microsoft.EntityFrameworkCore` namespace.
- **`EnvironmentSettings`**, **`EnvironmentBaseSettings`**, **`EnvironmentHelper.GetValue`** - pick a value per environment; UAT when none is set.

## Targets
`net8.0` and `net10.0`. The `net8.0` asset is a compatibility target for apps still on .NET 8; it leaves when they do, in a major version.

## Dependencies
- None.
