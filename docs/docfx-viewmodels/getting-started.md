# Getting started

## Paged results
`PagedResult<T>` is what a paged query returns: `PageNumber`, `PageSize`, `TotalCount`, `TotalPages`, `Items` and `HasNextPage`. `ZhEaIsNsAaBn.EFCore`'s `GetPaged[Async]` produces it; any query can build one by hand.

## Sort direction
`OrderDirection` (`None`, `Ascending`, `Descending`) is the shared vocabulary for sort requests, so an API, a query builder and a UI agree on the values.

## Per-environment settings
Those moved to the **ZhEaIsNsAaBn.APPSettings** package: `EnvironmentSettings`, `EnvironmentBaseSettings` and `EnvironmentHelper.GetValue`.

## What this package is not
No EF Core, no ASP.NET Core, no dependencies at all. The paging types live in the `Microsoft.EntityFrameworkCore` namespace so EF queries read naturally, but nothing here references EF Core.
