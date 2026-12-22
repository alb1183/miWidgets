using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows;

namespace MiWidgets.Calc;

/// <summary>
/// Currency rates for the calculator: the European Central Bank reference rates from Frankfurter
/// (no key, nothing about the user is sent), units of each currency per euro. Cached in
/// %LOCALAPPDATA%\MiWidgets\cambios.json; refreshed when older than 12 hours and someone needs them.
/// </summary>
static class Rates
{
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };
    static string FilePath => Path.Combine(AppConfig.Dir, "cambios.json");
    static bool _loading;
    static DateTime _lastTry = DateTime.MinValue;
    static bool _loadedDisk;

    static Rates() => Http.DefaultRequestHeaders.UserAgent.ParseAdd("MiWidgets/1.0");

    /// <summary>Code → units per euro; null until loaded.</summary>
    public static Dictionary<string, double>? Current { get; private set; }
    /// <summary>The day the ECB published them.</summary>
    public static string Day { get; private set; } = "";
    static DateTime _fetched;

    /// <summary>Raised on the UI thread when new rates arrive (or loading failed).</summary>
    public static event Action? Changed;

    public static bool Failed { get; private set; }

    /// <summary>Preview: fixed rates, no network.</summary>
    public static void UseForPreview()
    {
        Current = new(StringComparer.OrdinalIgnoreCase) { ["EUR"] = 1, ["USD"] = 1.08, ["GBP"] = 0.84, ["JPY"] = 162, ["CHF"] = 0.94 };
        Day = "2026-12-18";
        _fetched = DateTime.Now;
        _loadedDisk = true;
    }

    /// <summary>Loads from disk and, if old or missing, from the internet in the background.</summary>
    public static void Ensure()
    {
        if (!_loadedDisk)
        {
            _loadedDisk = true;
            try
            {
                if (File.Exists(FilePath))
                {
                    var json = JsonNode.Parse(File.ReadAllText(FilePath))!;
                    Read(json);
                    _fetched = json["fetched"]?.GetValue<DateTime>() ?? DateTime.MinValue;
                }
            }
            catch (Exception ex) { Log.Write("rates_cache_failed " + ex.Message); }
        }
        if (App.PreviewMode || _loading) return;
        if (Current != null && DateTime.Now - _fetched < TimeSpan.FromHours(12)) return;
        if (DateTime.Now - _lastTry < TimeSpan.FromMinutes(2)) return;
        _loading = true;
        _lastTry = DateTime.Now;
        _ = Fetch();
    }

    static void Read(JsonNode json)
    {
        var rates = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase) { ["EUR"] = 1 };
        foreach (var (code, value) in json["rates"]!.AsObject())
            if (value != null) rates[code] = value.GetValue<double>();
        Current = rates;
        Day = json["date"]?.GetValue<string>() ?? "";
    }

    static async Task Fetch()
    {
        try
        {
            string text;
            try { text = await Http.GetStringAsync("https://api.frankfurter.dev/v1/latest"); }
            catch (Exception) { text = await Http.GetStringAsync("https://api.frankfurter.app/latest"); }
            var json = JsonNode.Parse(text)!;
            Read(json);
            _fetched = DateTime.Now;
            Failed = false;
            json["fetched"] = _fetched;
            Directory.CreateDirectory(AppConfig.Dir);
            await File.WriteAllTextAsync(FilePath, json.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex)
        {
            Failed = Current == null;
            Log.Write("rates_fetch_failed " + ex.Message);
        }
        finally
        {
            _loading = false;
            Application.Current?.Dispatcher.BeginInvoke(() => Changed?.Invoke());
        }
    }
}
