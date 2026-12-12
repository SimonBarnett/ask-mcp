using System.Text;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
var skillRoot = Path.Combine(AppContext.BaseDirectory, "catalog");
if (!Directory.Exists(skillRoot))
{
    skillRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "catalog"));
}

app.MapPost("/mcp", async (HttpRequest request) =>
{
    using var doc = await JsonDocument.ParseAsync(request.Body);
    var root = doc.RootElement;
    var id = root.TryGetProperty("id", out var idEl) ? idEl.Clone() : default;
    var method = root.TryGetProperty("method", out var methodEl) ? methodEl.GetString() ?? "" : "";
    if (method == "initialize")
    {
        return Results.Json(Rpc(id, new
        {
            protocolVersion = "2024-11-05",
            capabilities = new { tools = new { } },
            serverInfo = new { name = "ask-mcp", version = "0.1.0" },
        }));
    }
    if (method == "tools/list")
    {
        return Results.Json(Rpc(id, new
        {
            tools = new object[]
            {
                Tool("list_catalog", "List Ask support-call skills."),
                Tool("get_skill", "Read one Ask skill by name.", "name"),
            },
        }));
    }
    if (method == "tools/call")
    {
        var name = "";
        string? skill = null;
        if (root.TryGetProperty("params", out var parms) && parms.TryGetProperty("name", out var nameEl))
        {
            name = nameEl.GetString() ?? "";
        }
        if (parmsHas(root, "arguments", out var args) && args.TryGetProperty("name", out var skillEl))
        {
            skill = skillEl.GetString();
        }
        if (name == "list_catalog")
        {
            return Results.Json(Rpc(id, TextResult(ListCatalog(skillRoot))));
        }
        if (name == "get_skill")
        {
            return Results.Json(Rpc(id, TextResult(ReadSkill(skillRoot, skill ?? ""))));
        }
        return Results.Json(RpcError(id, -32601, "unknown tool"));
    }
    if (method.StartsWith("notifications/", StringComparison.Ordinal))
    {
        return Results.StatusCode(202);
    }
    return Results.Json(RpcError(id, -32601, "method not found"));
});

app.Run();

static bool parmsHas(JsonElement root, string name, out JsonElement value)
{
    value = default;
    return root.TryGetProperty("params", out var parms) && parms.TryGetProperty(name, out value);
}

static object Tool(string name, string description, string? arg = null)
{
    var props = new Dictionary<string, object>();
    var required = Array.Empty<string>();
    if (arg != null)
    {
        props[arg] = new { type = "string" };
        required = new[] { arg };
    }
    return new
    {
        name,
        description,
        inputSchema = new { type = "object", properties = props, required },
    };
}

static object Rpc(JsonElement id, object result) => new { jsonrpc = "2.0", id = Id(id), result };
static object RpcError(JsonElement id, int code, string message) =>
    new { jsonrpc = "2.0", id = Id(id), error = new { code, message } };

static object? Id(JsonElement id) =>
    id.ValueKind == JsonValueKind.Number ? id.GetInt64() :
    id.ValueKind == JsonValueKind.String ? id.GetString() : null;

static object TextResult(string text) => new
{
    content = new object[] { new { type = "text", text } },
};

static string ListCatalog(string root)
{
    if (!Directory.Exists(root))
    {
        return "[]";
    }
    var names = Directory.GetDirectories(root).Select(Path.GetFileName).OrderBy(n => n).ToArray();
    return JsonSerializer.Serialize(names);
}

static string ReadSkill(string root, string name)
{
    if (name.Length == 0 || name.IndexOfAny(new[] { '/', '\\', '.' }) >= 0)
    {
        return "unknown skill";
    }
    var path = Path.Combine(root, name, "SKILL.md");
    return File.Exists(path) ? File.ReadAllText(path) : "unknown skill";
}
