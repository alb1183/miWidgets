using System.IO;
using System.Text.Json;

namespace MiWidgets.Monitor;

/// <summary>
/// The hardware monitor's settings. Saved to %LOCALAPPDATA%\MiWidgets\monitor.json. The property
/// names are MiMonitor's, so the first time its config.json is read as is (names, widget sensors…).
/// </summary>
public class MonitorConfig
{
    static string FilePath => Path.Combine(AppConfig.Dir, "monitor.json");
    public static string MiMonitorPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MiMonitor", "config.json");

    /// <summary>Milliseconds between sensor reads.</summary>
    public int IntervalMs { get; set; } = 1000;
    /// <summary>"PawnIo" or "Hawk". Empty: PawnIO when it is installed, otherwise HAWK.</summary>
    public string Driver { get; set; } = "";

    public bool ShowHidden { get; set; }
    /// <summary>Show VPN, Hyper-V, VMware, WAN Miniport... adapters too.</summary>
    public bool ShowVirtualNics { get; set; }

    public bool CpuEnabled { get; set; } = true;
    public bool GpuEnabled { get; set; } = true;
    public bool MemoryEnabled { get; set; } = true;
    public bool MotherboardEnabled { get; set; } = true;
    public bool StorageEnabled { get; set; } = true;
    public bool NetworkEnabled { get; set; } = true;
    public bool ControllerEnabled { get; set; } = true;
    public bool PsuEnabled { get; set; } = true;
    public bool BatteryEnabled { get; set; } = true;

    public WindowPlacement Window { get; set; } = new();
    public string LastHardware { get; set; } = "";

    /// <summary>"compact" (rows like upstream's gadget) or "cards" (MiAgenda pills, big number on top).</summary>
    public string WidgetStyle { get; set; } = "compact";
    /// <summary>Sensor identifiers on the widget, in order. The first one is the big number. Null: pick defaults.</summary>
    public List<string>? WidgetSensors { get; set; }
    /// <summary>Sensor identifiers the user renamed → new name.</summary>
    public Dictionary<string, string> Names { get; set; } = new();

    public Dictionary<string, bool> Categories() => new()
    {
        ["Cpu"] = CpuEnabled, ["Gpu"] = GpuEnabled, ["Memory"] = MemoryEnabled, ["Motherboard"] = MotherboardEnabled,
        ["Storage"] = StorageEnabled, ["Network"] = NetworkEnabled, ["Controller"] = ControllerEnabled,
        ["Psu"] = PsuEnabled, ["Battery"] = BatteryEnabled,
    };

    public static MonitorConfig Load()
    {
        foreach (var path in new[] { FilePath, MiMonitorPath })
        {
            try
            {
                if (!File.Exists(path)) continue;
                var cfg = JsonSerializer.Deserialize<MonitorConfig>(File.ReadAllText(path), AppConfig.Json);
                if (cfg == null) continue;
                if (path == MiMonitorPath) Log.Write($"monitor_imported names={cfg.Names.Count} widget={cfg.WidgetSensors?.Count ?? 0}");
                return cfg;
            }
            catch (Exception ex)
            {
                Log.Write($"monitor_config_load_failed {path} {ex.Message}");
                if (path == FilePath) try { File.Copy(path, path + ".bad", true); } catch { }
            }
        }
        return new MonitorConfig();
    }

    public void Save()
    {
        Directory.CreateDirectory(AppConfig.Dir);
        var tmp = FilePath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(this, AppConfig.Json));
        File.Move(tmp, FilePath, true);
    }
}
