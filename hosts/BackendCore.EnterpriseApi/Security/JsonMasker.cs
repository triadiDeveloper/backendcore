using System.Text.Json;
using System.Text.Json.Nodes;

namespace BackendCore.EnterpriseApi.Security;

public static class JsonMasker
{
    private static readonly HashSet<string> SensitiveNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "password", "secret", "token", "accesstoken", "refreshtoken", "clientsecret",
        "authorization", "credential", "otp", "recoverycode"
    };

    public static JsonNode? Mask(JsonNode? node)
    {
        if (node is JsonObject obj)
        {
            foreach (var property in obj.ToList())
                obj[property.Key] = SensitiveNames.Contains(property.Key) ? "***MASKED***" : Mask(property.Value);
            return obj;
        }
        if (node is JsonArray array)
        {
            foreach (var item in array) Mask(item);
            return array;
        }
        return node;
    }

    public static JsonNode? Mask(object value, JsonSerializerOptions? options = null) =>
        Mask(JsonSerializer.SerializeToNode(value, options));
}
