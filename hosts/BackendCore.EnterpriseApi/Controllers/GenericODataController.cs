using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Routing.Controllers;

namespace BackendCore.EnterpriseApi.Controllers;

public abstract class GenericODataController<TRead> : ODataController
{
    protected static (int Offset, int Limit, string? Search) ReadBoundedQuery(HttpRequest request,
        IReadOnlySet<string> allowedFilterFields)
    {
        foreach (var key in request.Query.Keys.Where(k => k.StartsWith('$')))
        {
            if (key is not ("$filter" or "$top" or "$skip"))
                throw new BadHttpRequestException($"OData option '{key}' is not allowed.");
        }

        var top = ParseNonNegative(request.Query["$top"], 50, 200, "$top");
        var skip = ParseNonNegative(request.Query["$skip"], 0, int.MaxValue, "$skip");
        var filter = request.Query["$filter"].ToString();
        var search = string.IsNullOrWhiteSpace(filter) ? null : ParseContainsFilter(filter, allowedFilterFields);
        return (skip, top, search);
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
