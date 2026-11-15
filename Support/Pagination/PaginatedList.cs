using System.Collections;
using Fixora.Support.Http;
using Microsoft.AspNetCore.WebUtilities;

namespace Fixora.Support.Pagination;

public class PaginatedList<T> : IEnumerable<T>
{
    private readonly List<T> _items;

    public int CurrentPageNumber { get; }
    public int PerPageCount { get; }
    public int TotalCount { get; }

    private PaginatedList(List<T> items, int total, int page, int perPage)
    {
        _items = items;
        TotalCount = total;
        CurrentPageNumber = page;
        PerPageCount = perPage;
    }

    public static PaginatedList<T> Create(IQueryable<T> source, int perPage, int? page = null)
    {
        var current = page ?? (int.TryParse(Current.Request.Query["page"], out var p) ? p : 1);
        current = Math.Max(1, current);
        var total = source.Count();
        var items = source.Skip((current - 1) * perPage).Take(perPage).ToList();

        return new PaginatedList<T>(items, total, current, perPage);
    }

    public int Total() => TotalCount;

    public int PerPage() => PerPageCount;

    public int CurrentPage() => CurrentPageNumber;

    public int LastPage() => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PerPageCount));

    public bool HasPages() => TotalCount > PerPageCount;

    public bool OnFirstPage() => CurrentPageNumber <= 1;

    public bool HasMorePages() => CurrentPageNumber < LastPage();

    public int FirstItem() => _items.Count == 0 ? 0 : (CurrentPageNumber - 1) * PerPageCount + 1;

    public int LastItem() => _items.Count == 0 ? 0 : FirstItem() + _items.Count - 1;

    public int Count() => _items.Count;

    public bool IsEmpty() => _items.Count == 0;

    public bool IsNotEmpty() => _items.Count > 0;

    public List<T> Items() => _items;

    public string Url(int page)
    {
        var query = Current.Request.Query
            .Where(kv => kv.Key != "page")
            .ToDictionary(kv => kv.Key, kv => (string?)kv.Value.ToString());
        query["page"] = page.ToString();

        return QueryHelpers.AddQueryString(Current.Request.Path, query);
    }

    public string? PreviousPageUrl() => CurrentPageNumber > 1 ? Url(CurrentPageNumber - 1) : null;

    public string? NextPageUrl() => HasMorePages() ? Url(CurrentPageNumber + 1) : null;

    public IEnumerator<T> GetEnumerator() => _items.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
