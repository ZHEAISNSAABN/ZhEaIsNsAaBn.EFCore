# Getting started

## Turn phone support on
Install the package, then one line in model configuration - `CustomConfiguration` on a `BaseDbContext`, or `OnModelCreating` on a plain `DbContext`:
```csharp
public override void CustomConfiguration( ModelBuilder modelBuilder )
    => modelBuilder.ConfigurePhoneNumberProperties();
```
Every `PhoneNumber` property is stored as E.164 text (`+966501234567`); nullable properties read empty text as `null`. ZhEaIsNsAaBn.EFCore itself carries no libphonenumber dependency - this package is the opt-in, and it works on any `DbContext`, with or without the core package.

## Numbers stored in national format
By default, stored text must be international, with a leading `+`. If existing rows hold national-format numbers, name their region:
```csharp
modelBuilder.ConfigurePhoneNumberProperties( "SA" );   // 0501234567 reads as +966501234567
```
Writes are always E.164. The region is converter state, not model state, so changing it produces no migration diff - it only changes how stored national-format text is read.

## If you forget the call
A model with `PhoneNumber` properties and no converter fails to build (`PhoneNumber` has no key). That failure is the reminder: add the package reference and the one line above.
