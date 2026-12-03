using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace CarDealer.Core.Lists;

/// <summary>Sort keys and page sizes shared by the admin list pages (?sort=name_desc&amp;pageSize=25&amp;page=2).</summary>
public static class ListSort
{
    public const string Default = "";
    public const string NameAsc = "name";
    public const string NameDesc = "name_desc";
    public const string IdAsc = "id";
    public const string IdDesc = "id_desc";
    public const string Newest = "newest";
    public const string Oldest = "oldest";
    public const string LastLogin = "login";
    public const string PriceAsc = "price";
    public const string PriceDesc = "price_desc";
    public const string Updated = "updated";

    public static readonly int[] PageSizes = [10, 15, 25, 50, 100];

    public static int NormalizePageSize(int? size, int fallback = 15) =>
        size is int s && PageSizes.Contains(s) ? s : fallback;

    public static string Normalize(string? sort) => (sort ?? "").Trim().ToLowerInvariant();

    /// <summary>Lists with a display order: name / id ordering, otherwise <paramref name="fallback"/>.</summary>
    public static IQueryable<T> SortBy<T, TName>(this IQueryable<T> q, string? sort,
        Expression<Func<T, TName>> name, Expression<Func<T, int>> id, Func<IQueryable<T>, IQueryable<T>> fallback) =>
        Normalize(sort) switch
        {
            NameAsc => q.OrderBy(name).ThenBy(id),
            NameDesc => q.OrderByDescending(name).ThenByDescending(id),
            IdAsc => q.OrderBy(id),
            IdDesc => q.OrderByDescending(id),
            _ => fallback(q)
        };

    public static IReadOnlyList<(string Value, string Label)> OrderedOptions(string defaultLabel = "Display order") =>
    [
        (Default, defaultLabel), (NameAsc, "Name A–Z"), (NameDesc, "Name Z–A"), (IdAsc, "ID (oldest first)"), (IdDesc, "ID (newest first)")
    ];

    public static readonly IReadOnlyList<(string Value, string Label)> PeopleOptions =
    [
        (Default, "Newest first"), (Oldest, "Oldest first"), (NameAsc, "Name A–Z"), (NameDesc, "Name Z–A"), (LastLogin, "Last sign-in")
    ];

    public static readonly IReadOnlyList<(string Value, string Label)> CarOptions =
    [
        (Default, "Recently changed"), (Newest, "Newest added"), (Oldest, "Oldest added"), (NameAsc, "Name A–Z"), (NameDesc, "Name Z–A"),
        (PriceAsc, "Price: low to high"), (PriceDesc, "Price: high to low"), (IdAsc, "ID (oldest first)"), (IdDesc, "ID (newest first)")
    ];

    public static readonly IReadOnlyList<(string Value, string Label)> EnquiryOptions =
    [
        (Default, "Newest first"), (Oldest, "Oldest first"), (NameAsc, "Name A–Z"), (NameDesc, "Name Z–A")
    ];
}

public class PagedList<T>
{
    public IReadOnlyList<T> Items { get; init; } = [];
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 15;
    public int TotalCount { get; init; }
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    public int FirstItemIndex => TotalCount == 0 ? 0 : (Page - 1) * PageSize + 1;
    public int LastItemIndex => Math.Min(Page * PageSize, TotalCount);

    /// <summary>Counts, then reads one page. A page past the end shows the last page.</summary>
    public static async Task<PagedList<T>> CreateAsync(IQueryable<T> query, int page, int pageSize, CancellationToken ct = default)
    {
        var total = await query.CountAsync(ct);
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, pages);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedList<T> { Items = items, Page = page, PageSize = pageSize, TotalCount = total };
    }
}

/// <summary>Body of the drag-and-drop ordering requests: ids in their new order, starting at <see cref="Offset"/> (for page 2+).</summary>
public class ReorderRequest
{
    public List<int> Ids { get; set; } = [];
    public int Offset { get; set; }
}

public static class DisplayOrder
{
    /// <summary>
    /// Applies a drag-and-drop order from one page of a list sorted by display order. <paramref name="ids"/> are the rows on
    /// that page in their new order, starting at position <paramref name="offset"/>. Nothing changes if the ids aren't
    /// exactly that page's rows (someone else changed the list meanwhile). Returns true when the order was saved.
    /// </summary>
    public static bool Apply<T>(IReadOnlyList<T> allInOrder, IReadOnlyList<int> ids, int offset, Func<T, int> id, Action<T, int> setOrder)
    {
        offset = Math.Clamp(offset, 0, allInOrder.Count);
        var moved = ids.Distinct().Select(i => allInOrder.FirstOrDefault(x => id(x) == i)).OfType<T>().ToList();
        var segment = allInOrder.Skip(offset).Take(moved.Count).ToList();
        if (moved.Count == 0 || !segment.Select(id).OrderBy(x => x).SequenceEqual(moved.Select(id).OrderBy(x => x)))
            return false;
        var reordered = allInOrder.Take(offset).Concat(moved).Concat(allInOrder.Skip(offset + moved.Count)).ToList();
        for (var i = 0; i < reordered.Count; i++)
            setOrder(reordered[i], i + 1);
        return true;
    }
}
