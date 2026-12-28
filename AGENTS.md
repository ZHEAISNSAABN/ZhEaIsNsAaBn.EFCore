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
- SlopThreshold 2.9.0 adopted full x semi-smelly + the ZhEaIsNsAaBn packages
  profile (adopted 2026-12-16, upgraded 2026-12-28): contract committed (zh.json, .slopthreshold gate
  configs + profile copy), machinery local-only via scripts/install-tools.sh.

<!-- zh-hooks:start -->
## SlopThreshold agent wiring (managed by `zh hooks install` - do not edit inside these markers)

- Setup first: if `bash scripts/zh.sh doctor` fails or zh is missing, run
  `bash scripts/install-tools.sh` (installs the pinned zh and recreates the
  agent wiring), then `git config core.hooksPath .githooks`.
- Pin discipline: `requirements-tools.txt` carries the exact zh pin; the
  wiring and this block ride that pin. Never hand-edit generated wiring -
  change the pin and rerun `bash scripts/install-tools.sh`.
- After editing any file, run `bash scripts/zh.sh hook <edited-files>` and
  fix every finding before continuing. Findings carry guide rule IDs
  (ST-FMT-13 human characters, ST-SEC-15 CI config, ST-DEP package health).
- Before finishing a task, run `bash scripts/zh.sh check --diff --skip drift`.
  Local hooks are the fast loop; CI is the hard gate.
- The style guide (docs/style-guide.md or the project STYLE_GUIDE.md) is the
  source of truth; deterministic checks outrank style preferences.
- The wiring files (.claude/settings.json, .codex/hooks.json) are generated
  from the pinned zh templates and are gitignored on purpose: recreate them
  with `zh hooks install`, never hand-edit them. Personal Claude Code
  settings belong in .claude/settings.local.json.
<!-- zh-hooks:end -->
