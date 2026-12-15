# Changelog

## 0.9.0
- LinqKit dependency removed: `FilterAnyOrNone`'s OR combination is an internal predicate combiner now (shared parameter, exact-instance rebinding). No public API change; core dependencies are EF Relational, Domain, LayerResponse and ViewModels.
- `BaseIdentityDbContext` moved to the new opt-in ZhEaIsNsAaBn.EFCore.Identity package; the core package no longer depends on ASP.NET Core Identity. The conventions pipeline is now public as `modelBuilder.ApplyModelConventions(...)` for contexts that cannot derive from `BaseDbContext<T>`.
- First release.
- Model conventions are configurable, not forced: override `Conventions` with a `ModelConventions` (per-convention toggles, decimal precision/scale and StatusUser length values, `Default` / `None` presets). Not overriding keeps the full default set. `EnumsAsText` / `UlongAsText` replace the old `ConfigureEnumsProperties` / `ConfigureUlongProperties` methods and now run after the assembly configurations.
- PhoneNumber support is not in this package: it is the opt-in ZhEaIsNsAaBn.EFCore.PhoneNumbers package, so core carries no libphonenumber dependency.
- Extracted from the private ZhEaIsNsAaBn.Libraries.V1 line and adapted to the published ZhEaIsNsAaBn packages (Domain, LayerResponse, AspNetCore.ExceptionHandlers): errors carry one English message, with English/Arabic texts as localizable resources keyed by error code.
