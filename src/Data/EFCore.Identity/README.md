# ZhEaIsNsAaBn.EFCore.Identity
Opt-in ASP.NET Core Identity base `DbContext`s for **ZhEaIsNsAaBn.EFCore**: `BaseIdentityDbContext<...>` (all generic variants) with the same shared model conventions and sealed `OnModelCreating` as `BaseDbContext<T>`. This is a separate package on purpose: **ZhEaIsNsAaBn.EFCore does not depend on ASP.NET Core Identity**, so an app without Identity never carries `Microsoft.AspNetCore.Identity.EntityFrameworkCore` - its version floor or its audit surface.

## Install
```
dotnet add package ZhEaIsNsAaBn.EFCore.Identity
```
Installing it brings ZhEaIsNsAaBn.EFCore with it.

## Quick start
```csharp
public sealed class AppDbContext( DbContextOptions<AppDbContext> options )
    : BaseIdentityDbContext<AppDbContext, IdentityUser>( options, typeof( AppDbContext ).Assembly )
{
    public override void CustomConfiguration( ModelBuilder modelBuilder ) { /* model configuration */ }
}
```
The types live in the `ZhEaIsNsAaBn.EFCore` namespace, so no extra `using` beyond the core one. `OnModelCreating` is sealed: the shared conventions run around `CustomConfiguration` and the assembly configurations, then the Identity model. The conventions are configurable, not forced - override `Conventions` with a `ModelConventions` to turn any of them off (or the opt-in `EnumsAsText` / `UlongAsText` on); not overriding keeps the full default set. Audit fields come from `WithAuditing<TId>()`, exactly as with `BaseDbContext<T>`.

## Targets
`net8.0` (EF Core 9) and `net10.0` (EF Core 10). The `net8.0` asset is a compatibility target for apps still on .NET 8; it leaves when they do, in a major version.

## Dependencies
- `ZhEaIsNsAaBn.EFCore` - the shared conventions (`ModelConventions`, `ApplyModelConventions`) and the rest of the core
- `Microsoft.AspNetCore.Identity.EntityFrameworkCore` - `IdentityDbContext<...>`
