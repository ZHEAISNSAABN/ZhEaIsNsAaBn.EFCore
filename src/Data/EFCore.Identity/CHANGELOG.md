# Changelog

## 0.9.0
- First release.
- `BaseIdentityDbContext` (all generic variants), extracted from ZhEaIsNsAaBn.EFCore into its own opt-in package so the core package carries no ASP.NET Core Identity dependency. Namespace unchanged (`ZhEaIsNsAaBn.EFCore`): existing code only adds the package reference.
