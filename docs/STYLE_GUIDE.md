# Style guide

This project adopts the Generalized Style Guide v2.3.3.

The full ZhEaIsNsAaBn style guide lives with the Essentials packages
(https://github.com/ZHEAISNSAABN/ZhEaIsNsAaBn.Essentials/blob/Dev/docs/STYLE_GUIDE.md)
and applies here unchanged: naming, formatting (spaced parentheses, aligned
assignments), the error ladder (S6), test naming (S8), and the ASCII-only rule
for code. This file records only what is specific to this repository.

## Repository specifics
- **Error texts in resources.** A classified database error is built with its
  code, type and English message in code; the localizable texts live in
  `DatabaseErrors.resx` / `SqlErrors.resx` (English) and the `.ar.resx`
  satellites (Arabic), keyed by `Error.Code`. Adding an error means adding its
  code to both resource files in the same change.
- **Provider neutrality.** `ZhEaIsNsAaBn.EFCore` never references a database
  driver. Provider behaviour enters through the per-`DbContext` contracts
  (`IDbErrorClassifier`, `IStoredProcedureExecutor`, `IModelDefaultsProvider`)
  implemented by provider packages.
- **One API for both EF lines.** Where EF 9 and EF 10 differ (for example
  `ExecuteUpdate` setters), the public surface stays one shape and the
  difference is absorbed inside, behind `#if NET8_0` / `#if NET10_0_OR_GREATER`.
- **Integration tests** run against a real SQL Server container with a pinned
  image tag, in `Integration/` namespaces, separate from the unit tests.
