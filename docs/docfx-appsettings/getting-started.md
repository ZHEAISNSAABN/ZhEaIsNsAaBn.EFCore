# Getting started

## Per-environment values
Bind the `EnvironmentSettings` section once at startup into `EnvironmentHelper.Settings`. A value that differs per environment is an `EnvironmentBaseSettings` with `Dev`, `UAT` and `Production` slots; `GetValue()` picks by the bound flags and falls back to UAT when none is set - the safe middle, never production by accident.

```csharp
using ZhEaIsNsAaBn.APPSettings;

EnvironmentHelper.Settings = configuration.GetSection( EnvironmentSettings.SettingName ).Get<EnvironmentSettings>();

var apiUrl = new EnvironmentBaseSettings { Dev = "https://dev", UAT = "https://uat", Production = "https://api" }.GetValue();
```

## Which environment am I in?
`EnvironmentSettings.IsDevelopment` starts as `true` when `ASPNETCORE_ENVIRONMENT` (or `DOTNET_ENVIRONMENT`) is `Development`, same precedence as ASP.NET Core; values bound from configuration override it. Development is checked before production.

## What this package is not
No EF Core, no ASP.NET Core, no dependencies at all - plain settings types any .NET app can bind.
