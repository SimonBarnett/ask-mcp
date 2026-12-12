using System.Diagnostics;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace AskAgent;

static class Program
{
    const string AskMcpUrl = "https://ask-mcp.ntsa.uk/mcp";
    const string Webhook = "https://bob.ntsa.uk/bob/v1/ask";

    static async Task<int> Main()
    {
        SetConsoleIcon();
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        var weights = LoadWeights();
        RegisterMcps(weights.Urls);
        var busy = false;
        while (true)
        {
            if (busy)
            {
                await Task.Delay(TimeSpan.FromSeconds(2));
                continue;
            }
            var row = await ReadOldest(http);
            if (row == null)
            {
                await Task.Delay(TimeSpan.FromMinutes(1));
                continue;
            }
            busy = true;
            try
            {
                RunTurn(weights, row);
                await Close(http, row.Id);
            }
            finally
            {
                busy = false;
            }
        }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    static extern uint ExtractIconEx(string file, int index, out IntPtr large, out IntPtr small, uint count);

    [DllImport("kernel32.dll")]
    static extern IntPtr GetConsoleWindow();

    [DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

    static void SetConsoleIcon()
    {
        var ico = Path.Combine(AppContext.BaseDirectory, "ask.ico");
        if (!File.Exists(ico))
        {
            return;
        }
        ExtractIconEx(ico, 0, out var large, out var small, 1);
        var hwnd = GetConsoleWindow();
        if (hwnd == IntPtr.Zero)
        {
            return;
        }
        const uint WM_SETICON = 0x0080;
        if (small != IntPtr.Zero)
        {
            SendMessage(hwnd, WM_SETICON, IntPtr.Zero, small);
        }
        if (large != IntPtr.Zero)
        {
            SendMessage(hwnd, WM_SETICON, new IntPtr(1), large);
        }
    }

    static Weights LoadWeights()
    {
        var cli = Path.Combine(AppContext.BaseDirectory, "agentbase-cli.exe");
        if (!File.Exists(cli))
        {
            cli = "agentbase-cli";
        }
        try
        {
            var start = new ProcessStartInfo(cli, "Ask")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
            };
            using var proc = Process.Start(start);
            if (proc != null)
            {
                var json = proc.StandardOutput.ReadToEnd();
                proc.WaitForExit(15000);
                if (proc.ExitCode == 0)
                {
                    return Weights.Parse(json);
                }
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("agentBase: " + ex.Message);
        }
        return new Weights("", new Dictionary<string, string> { ["ask-mcp"] = AskMcpUrl });
    }

    static void RegisterMcps(IReadOnlyDictionary<string, string> urls)
    {
        var all = new Dictionary<string, string>(urls, StringComparer.OrdinalIgnoreCase)
        {
            ["ask-mcp"] = urls.TryGetValue("ask-mcp", out var url) && url.Length > 0 ? url : AskMcpUrl,
        };
        foreach (var pair in all)
        {
            if (pair.Value.Length == 0)
            {
                continue;
            }
            try
            {
                Process.Start(new ProcessStartInfo("grok", "mcp add --transport http " + pair.Key + " " + pair.Value)
                {
                    UseShellExecute = false,
                })?.WaitForExit(20000);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("mcp " + pair.Key + ": " + ex.Message);
            }
        }
    }

    static async Task<OpenCall?> ReadOldest(HttpClient http)
    {
        using var response = await http.GetAsync(Webhook);
        if (response.StatusCode == System.Net.HttpStatusCode.NoContent)
        {
            return null;
        }
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        return new OpenCall(
            root.GetProperty("id").GetInt64(),
            Text(root, "url"),
            Text(root, "sc"),
            Text(root, "user"));
    }

    static void RunTurn(Weights weights, OpenCall row)
    {
        var prompt = "Process this one Priority service call. Use priority-mcp for Priority data. "
            + "Use ask-mcp for the support-call procedure. url=" + row.Url
            + " sc=" + row.Sc + " user=" + row.User + " id=" + row.Id;
        var args = new StringBuilder();
        if (weights.Model.Length > 0)
        {
            args.Append("--model ").Append(weights.Model).Append(' ');
        }
        args.Append("-p ").Append(JsonSerializer.Serialize(prompt));
        var start = new ProcessStartInfo("grok", args.ToString()) { UseShellExecute = false };
        using var proc = Process.Start(start);
        proc?.WaitForExit();
    }

    static async Task Close(HttpClient http, long id)
    {
        var body = new StringContent("{\"id\":" + id + "}", Encoding.UTF8, "application/json");
        using var response = await http.PostAsync(Webhook + "/close", body);
        response.EnsureSuccessStatusCode();
    }

    static string Text(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? ""
            : "";
}

sealed record OpenCall(long Id, string Url, string Sc, string User);

sealed class Weights
{
    public string Model { get; }
    public Dictionary<string, string> Urls { get; }

    public Weights(string model, Dictionary<string, string> urls)
    {
        Model = model;
        Urls = urls;
    }

    public static Weights Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var model = root.TryGetProperty("model", out var modelEl) ? modelEl.GetString() ?? "" : "";
        var urls = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (root.TryGetProperty("mcpUrls", out var map) && map.ValueKind == JsonValueKind.Object)
        {
            foreach (var pair in map.EnumerateObject())
            {
                urls[pair.Name] = pair.Value.GetString() ?? "";
            }
        }
        return new Weights(model, urls);
    }
}
