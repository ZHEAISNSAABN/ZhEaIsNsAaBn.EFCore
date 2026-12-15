# ZhEaIsNsAaBn.ViewModels
Shared models for .NET apps: `PagedResult<T>` and `OrderDirection`. Zero dependencies. Per-environment settings live in **ZhEaIsNsAaBn.APPSettings**.

## Install
```
dotnet add package ZhEaIsNsAaBn.ViewModels
```

## Quick start
```csharp
var page = new PagedResult<Order> { PageNumber = 1, PageSize = 20, TotalCount = 57, TotalPages = 3, Items = orders };
var hasMore = page.HasNextPage;
```
`ZhEaIsNsAaBn.EFCore`'s `GetPaged[Async]` produces `PagedResult<T>` from any query; any code can build one by hand.

## Features
- **`PagedResult<T>`** - page number, size, totals and items; `HasNextPage`. In the `Microsoft.EntityFrameworkCore` namespace.
- **`OrderDirection`** - `None`, `Ascending`, `Descending`. In the `Microsoft.EntityFrameworkCore` namespace.

## Targets
`net8.0` and `net10.0`. The `net8.0` asset is a compatibility target for apps still on .NET 8; it leaves when they do, in a major version.

## Dependencies
- None.
