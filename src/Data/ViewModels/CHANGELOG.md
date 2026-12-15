# Changelog

## 0.9.0
- `EnvironmentSettings`, `EnvironmentBaseSettings` and `EnvironmentHelper` moved to the new ZhEaIsNsAaBn.APPSettings package (namespace `ZhEaIsNsAaBn.APPSettings`). ViewModels keeps `PagedResult<T>` and `OrderDirection`.
- First release.
- Extracted from the private ZhEaIsNsAaBn.Libraries.V1 line and adapted to the published ZhEaIsNsAaBn packages (Domain, LayerResponse, AspNetCore.ExceptionHandlers): errors carry one English message, with English/Arabic texts as localizable resources keyed by error code.
