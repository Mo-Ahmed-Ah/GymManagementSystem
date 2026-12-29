namespace GymManagementSystem.BLL.Common;

/// <summary>
/// One page of a list, with just enough information for the view to draw a pager
/// without asking the database for the whole table.
/// </summary>
public sealed class PagedList<T>
{
    public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 12;
    public int TotalCount { get; init; }
    public string? Search { get; init; }
    public string? Filter { get; init; }

    public int TotalPages => PageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
    public int FirstOnPage => TotalCount == 0 ? 0 : ((Page - 1) * PageSize) + 1;
    public int LastOnPage => Math.Min(Page * PageSize, TotalCount);
}
