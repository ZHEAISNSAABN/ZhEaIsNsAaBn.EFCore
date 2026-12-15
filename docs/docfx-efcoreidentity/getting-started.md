# Getting started

## Use the Identity base context
Install the package and derive from `BaseIdentityDbContext<...>` instead of `IdentityDbContext<...>`:
```csharp
public sealed class AppDbContext( DbContextOptions<AppDbContext> options )
    : BaseIdentityDbContext<AppDbContext, IdentityUser>( options, typeof( AppDbContext ).Assembly )
{
    public DbSet<Order> Orders => Set<Order>();

    public override void CustomConfiguration( ModelBuilder modelBuilder ) { /* model configuration */ }
}
```
Registration is the core builder, unchanged - `AddEFCore().WithDbContext<AppDbContext>( ... )` - plus the usual `AddIdentity` / `AddEntityFrameworkStores<AppDbContext>()` from ASP.NET Core Identity itself.

## Conventions
The shared conventions apply exactly as on `BaseDbContext<T>`: required `CreatedDate`, decimal precision 18 / scale 2, restrict-delete foreign keys, provider database defaults. They are configurable, not forced - override `Conventions`:
```csharp
protected override ModelConventions Conventions => new() { DecimalPrecision = false, EnumsAsText = true };
```
Not overriding keeps the full default set. ZhEaIsNsAaBn.EFCore itself carries no Identity dependency - this package is the opt-in.
