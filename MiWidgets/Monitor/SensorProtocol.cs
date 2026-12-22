using System.Text.Json;
using System.Text.Json.Serialization;

namespace MiWidgets.Monitor;

// Shared by MiWidgets (client) and MiWidgets.Sensors (the elevated helper, which links this file).
// One JSON object per line over a named pipe that only the current user can open.
//
// helper → app:  hello (status), tree (hardware and sensors), v (values, in tree order)
// app → helper:  config (interval, driver, categories), reset (min/max), bye

public sealed class SensorDto
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>LibreHardwareMonitor's SensorType name ("Temperature", "Load"…).</summary>
    public string Type { get; set; } = "";
    public int Index { get; set; }
    /// <summary>The (sub-)hardware the sensor belongs to, e.g. the Super I/O chip under the mainboard.</summary>
    public string Hardware { get; set; } = "";
    public bool Hidden { get; set; }
}

public sealed class HardwareDto
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>LibreHardwareMonitor's HardwareType name ("Cpu", "GpuNvidia"…).</summary>
    public string Type { get; set; } = "";
    /// <summary>A network adapter that is not a real card (VPN, Hyper-V…).</summary>
    public bool Virtual { get; set; }
    public List<SensorDto> Sensors { get; set; } = new();
}

public sealed class SensorMessage
{
    /// <summary>"hello", "tree", "v", "config", "reset", "bye".</summary>
    public string T { get; set; } = "";

    // hello
    public bool Elevated { get; set; }
    public string? Driver { get; set; }
    public bool DriverOk { get; set; }
    public string? Error { get; set; }

    // tree
    public List<HardwareDto>? Hw { get; set; }

    // v: one value per sensor, in the order of the last tree (null: no reading); min and max since the helper started
    public float?[]? V { get; set; }
    public float?[]? Min { get; set; }
    public float?[]? Max { get; set; }

    // config
    public int IntervalMs { get; set; }
    /// <summary>"", "PawnIo" or "Hawk". Only used when the helper starts.</summary>
    public string? WantedDriver { get; set; }
    public Dictionary<string, bool>? Categories { get; set; }
}

public static class SensorProtocol
{
    public const int Version = 1;

    /// <summary>One pipe per Windows user, so another account cannot talk to this user's helper.</summary>
    public static string PipeName(string userSid) => "MiWidgets.Sensors." + userSid;

    /// <summary>Scheduled task that starts the helper elevated without a UAC prompt.</summary>
    public const string TaskName = "MiWidgets Sensores";

    public static readonly string[] CategoryNames =
        ["Cpu", "Gpu", "Memory", "Motherboard", "Storage", "Network", "Controller", "Psu", "Battery"];

    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault,
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
    };

    public static string Serialize(SensorMessage m) => JsonSerializer.Serialize(m, Json);
    public static SensorMessage? Parse(string line) => JsonSerializer.Deserialize<SensorMessage>(line, Json);
}
