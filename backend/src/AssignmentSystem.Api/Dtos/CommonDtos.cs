namespace AssignmentSystem.Api.Dtos;

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}

/// <summary>Query-string paging, clamped to sane bounds by <see cref="Normalized"/>.</summary>
public class PageQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;

    public (int Page, int PageSize) Normalized()
    {
        var page = Page < 1 ? 1 : Page;
        var size = PageSize is < 1 or > 100 ? 20 : PageSize;
        return (page, size);
    }
}
