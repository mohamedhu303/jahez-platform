namespace Jahez.Application.DTOs.Common;

/// Paginated result wrapper
/// Used for endpoints that return lists with pagination
/// <typeparam name="T">Type of items in the list</typeparam>
public class PaginatedResult<T>
{
    /// List of items for current page
    public List<T> Items { get; set; } = new();

    /// Current page number (1-based)
    public int PageNumber { get; set; }

    /// Number of items per page
    public int PageSize { get; set; }

    /// Total number of items across all pages
    public int TotalCount { get; set; }

    /// Total number of pages
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);

    /// Has previous page?
    public bool HasPreviousPage => PageNumber > 1;

    /// Has next page?
    public bool HasNextPage => PageNumber < TotalPages;

    /// Create paginated result
    public static PaginatedResult<T> Create(List<T> items, int pageNumber, int pageSize, int totalCount)
    {
        return new PaginatedResult<T>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }
}