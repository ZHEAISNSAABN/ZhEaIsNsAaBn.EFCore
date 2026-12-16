// ReSharper disable once CheckNamespace
namespace Microsoft.EntityFrameworkCore;

/// <summary>One page of query results plus the paging totals.</summary>
/// <typeparam name="T">The item type.</typeparam>
public class PagedResult< T >
    where T : class
{
    /// <summary>The 1-based page number.</summary>
    public int PageNumber { get; set; }

    /// <summary>The number of items per page.</summary>
    public int PageSize { get; set; }

    /// <summary>The number of items across all pages.</summary>
    public int TotalCount { get; set; }

    /// <summary>The number of pages.</summary>
    public int TotalPages { get; set; }

    /// <summary>The items on this page. Default: empty.</summary>
    public IList<T> Items { get; init; } = [];

    /// <summary>Whether a page follows this one.</summary>
    public bool HasNextPage => PageNumber < TotalPages;
}
