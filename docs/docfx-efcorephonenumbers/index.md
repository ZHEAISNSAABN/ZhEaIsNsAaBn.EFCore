# ZhEaIsNsAaBn.EFCore.PhoneNumbers
Opt-in `PhoneNumber` columns for EF Core: libphonenumber `PhoneNumber` properties stored as **E.164 text** (`+966501234567`), with a **configurable default region** for numbers stored in national format. This is a separate package on purpose: **ZhEaIsNsAaBn.EFCore does not depend on libphonenumber**, so an app without phone columns never carries it - its version floor, its audit surface, or its release cadence.

## Install
```
dotnet add package ZhEaIsNsAaBn.EFCore.PhoneNumbers
```

## Quick start
One line in model configuration - `CustomConfiguration` on a `BaseDbContext`, or `OnModelCreating` on a plain `DbContext`:
```csharp
public override void CustomConfiguration( ModelBuilder modelBuilder )
    => modelBuilder.ConfigurePhoneNumberProperties();          // stored text must be international (+...)
    // modelBuilder.ConfigurePhoneNumberProperties( "SA" );    // national-format text reads as Saudi numbers
```
Every `PhoneNumber` property gets `PhoneNumberConverter`, every nullable one `NullablePhoneNumberConverter` (empty text reads as `null`), and the `PhoneNumber` type itself is ignored as an entity. The types live in the `ZhEaIsNsAaBn.EFCore` namespace, so no extra `using` beyond the core one.

**Forgetting the call is loud, not silent:** a model with `PhoneNumber` properties and no converter fails to build (`PhoneNumber` has no key), instead of mapping to a wrong schema.

## Default region
`defaultRegion` is an ISO 3166-1 alpha-2 code (`SA`, `EG`, `US`, ...) used only when reading stored text **without** a country code. The default, `null`, means stored text must be in international format with a leading `+` - the same rule the non-nullable converter always had. Writes are always E.164, whatever the region.

The region is converter state, not model state: **changing it produces no migration diff**. It is fixed per context type, though - EF Core caches the model per type, so one context type cannot serve two regions. It only changes how existing national-format text is read, so set it before the first row in national format is read back, or migrate the stored text to E.164 instead.

## Using the converters directly
```csharp
modelBuilder.Entity<Contact>()
            .Property( c => c.Mobile )
            .HasConversion( new PhoneNumberConverter( "SA" ) );
```
Both converters take the same `defaultRegion` constructor parameter. It is required - pass `null` for international-only - because EF Core clones a converter through a parameterless constructor when one exists, which would silently drop the region.

## Targets
`net8.0` (EF Core 9) and `net10.0` (EF Core 10). The `net8.0` asset is a compatibility target for apps still on .NET 8; it leaves when they do, in a major version.

## Dependencies
- `Microsoft.EntityFrameworkCore.Relational` - the model builder and value converters (no database driver)
- `libphonenumber-csharp` - parsing and E.164 formatting

No dependency on ZhEaIsNsAaBn.EFCore: the convention works on any `DbContext`.
