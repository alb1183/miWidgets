using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace MiWidgets;

public class WindowPlacement
{
    public double X { get; set; } = double.NaN;
    public double Y { get; set; } = double.NaN;
    public double Width { get; set; }
    public double Height { get; set; }
    public bool Maximized { get; set; }
}

/// <summary>One widget on the desktop. A kind can be placed several times; each copy has its own state.</summary>
public class WidgetState
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..10];
    /// <summary><see cref="WidgetKind.Id"/>, e.g. "clock".</summary>
    public string Kind { get; set; } = "";
    public double X { get; set; } = double.NaN;
    public double Y { get; set; } = double.NaN;
    /// <summary>0: the kind's default size. Height only counts for resizable kinds.</summary>
    public double Width { get; set; }
    public double Height { get; set; }
    public bool Topmost { get; set; }
    /// <summary>The widget's own options (e.g. "seconds": true, "text": "…").</summary>
    public JsonObject Settings { get; set; } = new();
}

/// <summary>Everything that survives a restart. Saved to %LOCALAPPDATA%\MiWidgets\config.json.</summary>
public class AppConfig
{
    public static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MiWidgets");
    static string FilePath => Path.Combine(Dir, "config.json");

    // NumberHandling: window and widget positions are NaN until first placed
    internal static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true, AllowTrailingCommas = true,
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public bool StartMinimized { get; set; }
    /// <summary>Closing the main window leaves the app in the tray (with the widgets).</summary>
    public bool CloseToTray { get; set; } = true;
    /// <summary>Widgets cannot be dragged (avoids moving them by accident).</summary>
    public bool LockWidgets { get; set; }
    /// <summary>All widgets hidden from the tray menu, without removing them.</summary>
    public bool WidgetsHidden { get; set; }
    /// <summary>Opacity of every widget card, 0.5–1 (MiAgenda uses 0.85).</summary>
    public double WidgetOpacity { get; set; } = 0.85;
    /// <summary><see cref="ThemeDef.Id"/> of the look of windows and widgets.</summary>
    public string Theme { get; set; } = "noche";
    /// <summary>Interface language: "es", "en", "fr", or "" to follow Windows (see <see cref="L"/>).</summary>
    public string Language { get; set; } = "";

    public WindowPlacement Window { get; set; } = new();
    public string LastPage { get; set; } = "gallery";

    public List<WidgetState> Widgets { get; set; } = new();

    public static AppConfig Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(FilePath), Json) ?? new AppConfig();
        }
        catch (Exception ex)
        {
            Log.Write("config_load_failed " + ex.Message);
            try { File.Copy(FilePath, FilePath + ".bad", true); } catch { }
        }
        return new AppConfig();
    }

    public void Save()
    {
        Directory.CreateDirectory(Dir);
        var tmp = FilePath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(this, Json));
        File.Move(tmp, FilePath, true);
    }
}

static class Log
{
    static readonly object Lock = new();

    public static void Write(string line)
    {
        try
        {
            lock (Lock)
            {
                Directory.CreateDirectory(AppConfig.Dir);
                var path = Path.Combine(AppConfig.Dir, "log.txt");
                if (File.Exists(path) && new FileInfo(path).Length > 256 * 1024)
                    File.Move(path, path + ".old", true);
                File.AppendAllText(path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {line}{Environment.NewLine}");
            }
        }
        catch { }
    }
}
