namespace TaskBoard.Api.Requests;

public class TaskQueryParameters
{
    public const int MaxPageSize = 50;

    public int? PageNumber { get; set; }

    public int? PageSize { get; set; }

    public bool? IsDone { get; set; }

    public string? Search { get; set; }

    public string? SortBy { get; set; }

    public string? SortDirection { get; set; }

    public Dictionary<string, string[]> Validate()
    {
        var errors = new Dictionary<string, string[]>();

        if (PageNumber < 1)
        {
            errors["pageNumber"] = ["Page number must be at least 1."];
        }

        if (PageSize is < 1 or > MaxPageSize)
        {
            errors["pageSize"] = [$"Page size must be between 1 and {MaxPageSize}."];
        }

        if (GetNormalizedSortBy() is not ("id" or "title" or "isdone" or "duedate"))
        {
            errors["sortBy"] = ["Sort by must be one of: id, title, isDone, dueDate."];
        }

        var normalizedSortDirection = GetNormalizedSortDirection();
        if (normalizedSortDirection is not ("asc" or "desc"))
        {
            errors["sortDirection"] = ["Sort direction must be asc or desc."];
        }

        return errors;
    }

    public string? GetNormalizedSearch() =>
        string.IsNullOrWhiteSpace(Search) ? null : Search.Trim();

    public string GetNormalizedSortBy() =>
        string.IsNullOrWhiteSpace(SortBy) ? "id" : SortBy.Trim().ToLowerInvariant();

    public string GetNormalizedSortDirection() =>
        string.IsNullOrWhiteSpace(SortDirection) ? "asc" : SortDirection.Trim().ToLowerInvariant();

    public int GetPageNumber() => PageNumber ?? 1;

    public int GetPageSize() => PageSize ?? 10;

    public bool IsSortDescending() =>
        GetNormalizedSortDirection().Equals("desc", StringComparison.OrdinalIgnoreCase);
}
