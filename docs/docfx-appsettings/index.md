# ZhEaIsNsAaBn.APPSettings
Application settings building blocks for .NET apps. First content: **per-environment values** - a setting with a `Dev`, `UAT` and `Production` slot, picked by the bound `EnvironmentSettings` and falling back to UAT when no environment is set (the safe middle, never production by accident). Zero dependencies.

## Install
```
dotnet add package ZhEaIsNsAaBn.APPSettings
```

## Quick start
```csharp
using ZhEaIsNsAaBn.APPSettings;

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
- **`EnvironmentSettings`** - which environment the app runs in; bind it from the `EnvironmentSettings` configuration section.
- **`EnvironmentBaseSettings`** - one setting with a value per environment.
- **`EnvironmentHelper.GetValue`** - picks the current environment's value; UAT when none is set.

## Targets
`net8.0` and `net10.0`. The `net8.0` asset is a compatibility target for apps still on .NET 8; it leaves when they do, in a major version.

## Dependencies
- None.
