namespace TruckFlow.Models;

public class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 15;
    public int Total { get; init; }

    public int TotalPages => Total <= 0 ? 1 : (int)Math.Ceiling((double)Total / PageSize);
    public bool HasPrev => Page > 1;
    public bool HasNext => Page < TotalPages;
    public int FirstItem => Total == 0 ? 0 : (Page - 1) * PageSize + 1;
    public int LastItem => Math.Min(Page * PageSize, Total);

    public static PagedResult<T> Create(IEnumerable<T> source, int page, int pageSize = 15)
    {
        var all = source as ICollection<T> ?? source.ToList();
        var total = all.Count;
        page = Math.Max(1, page);
        var items = all.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return new PagedResult<T> { Items = items, Page = page, PageSize = pageSize, Total = total };
    }
}

public class PagerModel
{
    public int Page { get; init; }
    public int TotalPages { get; init; }
    public string Action { get; init; } = "Index";
    public string? Controller { get; init; }
    public Dictionary<string, string> Route { get; init; } = new();
}
