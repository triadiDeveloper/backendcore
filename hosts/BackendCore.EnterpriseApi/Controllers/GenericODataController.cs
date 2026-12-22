using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Routing.Controllers;
using BackendCore.Application.Common;
using System.Text.Json;

namespace BackendCore.EnterpriseApi.Controllers;

public abstract class GenericODataController<TRead> : ODataController
{
    protected static (int Offset, int Limit, string? Search, IReadOnlySet<string>? Select, bool Count) ReadBoundedQuery(HttpRequest request,
        IReadOnlySet<string> allowedFilterFields)
    {
        foreach (var key in request.Query.Keys.Where(k => k.StartsWith('$')))
        {
            if (key is not ("$filter" or "$top" or "$skip" or "$select" or "$count"))
                throw new BadHttpRequestException($"OData option '{key}' is not allowed.");
        }

        var top = ParseNonNegative(request.Query["$top"], 50, 200, "$top");
        var skip = ParseNonNegative(request.Query["$skip"], 0, int.MaxValue, "$skip");
        var filter = request.Query["$filter"].ToString();
        var search = string.IsNullOrWhiteSpace(filter) ? null : ParseContainsFilter(filter, allowedFilterFields);
        IReadOnlySet<string>? select = null;
        if (request.Query.TryGetValue("$select", out var selectValue) && !string.IsNullOrWhiteSpace(selectValue))
        {
            var fields = selectValue.ToString().Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length == 0 || fields.Length > 20 || fields.Any(field => !allowedFilterFields.Contains(field)))
                throw new BadHttpRequestException("OData option '$select' contains a field that is not allowed.");
            select = fields.ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        var count = string.Equals(request.Query["$count"], "true", StringComparison.OrdinalIgnoreCase);
        return (skip, top, search, select, count);
    }

    protected static object PageResponse<T>(Page<T> page, IReadOnlySet<string>? select, bool count)
    {
        var items = page.Items.Select(item =>
        {
            var element = JsonSerializer.SerializeToElement(item);
            if (select is null) return (object)element;
            var properties = element.EnumerateObject()
                .Where(property => select.Contains(property.Name))
                .ToDictionary(property => property.Name, property => property.Value);
            return (object)properties;
        }).ToArray();
        var response = new Dictionary<string, object?> { ["value"] = items };
        if (count) response["@odata.count"] = page.Total;
        return response;
    }

    private static int ParseNonNegative(string? value, int fallback, int maximum, string name)
    {
        if (string.IsNullOrWhiteSpace(value)) return fallback;
        if (!int.TryParse(value, out var parsed) || parsed < 0 || parsed > maximum)
            throw new BadHttpRequestException($"OData option '{name}' is invalid or exceeds the allowed bound.");
        return parsed;
    }

    private static string ParseContainsFilter(string filter, IReadOnlySet<string> allowedFields)
    {
        const string prefix = "contains(";
        if (!filter.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || !filter.EndsWith(')'))
            throw new BadHttpRequestException("Only contains(Field,'value') filters are allowed.");
        var body = filter[prefix.Length..^1];
        var comma = body.IndexOf(',');
        if (comma <= 0) throw new BadHttpRequestException("Invalid OData $filter.");
        var field = body[..comma].Trim();
        var value = body[(comma + 1)..].Trim();
        if (!allowedFields.Contains(field) || value.Length < 2 || value[0] != '\'' || value[^1] != '\'')
            throw new BadHttpRequestException("OData filter field or value is not allowed.");
        return value[1..^1].Replace("''", "'", StringComparison.Ordinal);
    }
}
