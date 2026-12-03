using Microsoft.AspNetCore.Http.Extensions;

namespace CarDealer.Web.Services;

/// <summary>Model for the admin search / sort / page size bar.</summary>
public record ListToolbarModel(string? Search, int Total, string Noun, string Placeholder,
    IReadOnlyList<(string Value, string Label)> SortOptions, int PageSize);

public record PagerModel(int Page, int TotalPages, int FirstItem = 0, int LastItem = 0, int Total = 0);

public static class QueryLinks
{
    /// <summary>The current address with some query values changed (null removes one).</summary>
    public static string WithQuery(this HttpRequest request, params (string Key, string? Value)[] changes)
    {
        var values = request.Query.ToDictionary(q => q.Key, q => q.Value.ToString(), StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in changes)
        {
            if (string.IsNullOrEmpty(value))
                values.Remove(key);
            else
                values[key] = value;
        }
        var qb = new QueryBuilder(values.Where(v => !string.IsNullOrEmpty(v.Value)).Select(v => new KeyValuePair<string, string>(v.Key, v.Value)));
        return request.PathBase + request.Path + qb.ToQueryString();
    }
}
