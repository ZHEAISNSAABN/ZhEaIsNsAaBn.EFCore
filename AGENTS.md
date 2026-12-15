# AGENTS.md

Operating manual for this repository. The style rules live in
[docs/STYLE_GUIDE.md](docs/STYLE_GUIDE.md); this file is how work gets done here.

## Layout
- `src/Data/APPSettings`, `src/Data/ViewModels`, `src/Data/EFCore`,
  `src/Data/EFCore.Identity`, `src/Data/EFCore.PhoneNumbers`,
  `src/Data/EFCore.SqlServer`, `src/AspNetCore/ExceptionHandlers.EFCore` - the seven
  packages, one folder each
  (csproj, README.md, CHANGELOG.md, icon.png beside the code).
- `tests/` mirrors `src/`. Integration tests run against a real SQL Server
  (Testcontainers, pinned image) and live in `Integration/` namespaces.
- `docs/docfx-<slug>/` - one DocFX site per package, published under
  `Documentations/EFCore/<Package>/`.
- `Directory.Build.props` / `Directory.Packages.props` - shared build settings
  and every package pin. Versions are never written in a csproj.

## Branches and releases
- `Dev` is the default branch. Work lands on `Dev` through `feature/*` PRs;
  `UAT` and `Prod` are promotions of `Dev`, never direct commits.
- All seven packages version together: one train, same `VersionPrefix` in every
  csproj. A content change bumps the version and adds a CHANGELOG entry in the
  same PR.
- Dev/UAT publish prereleases to GitHub Packages; Prod publishes to nuget.org
  through trusted publishing (OIDC, no stored API key). CI decides what to
  publish from what nuget.org already has.
- Package validation runs on every pack. After a release publishes, set
  `PackageValidationBaselineVersion` so accidental binary breaks fail the pack.

## Rules
- Warnings are errors, both TFMs (`net8.0`, `net10.0`). Locked restore:
  `packages.lock.json` is committed and regenerated only with a pin change.
- Error codes and types are a client contract: never rename a code. Error texts
  live in `.resx` resources keyed by code (English neutral, Arabic satellite);
  code carries the English message only.
- No connection string, password or token ever reaches an `Error`, a log or a
  test assertion message.
- Public files are visitor-facing: no maintainer setup checklists, no repo
  variable lists, no internal process notes in READMEs or docs.
- SlopThreshold adoption (full x semi-smelly + the ZhEaIsNsAaBn packages
  profile) is pending the next SlopThreshold release; until then CI carries a
  TODO where the gate will go, and no `zh` wiring is added piecemeal.
