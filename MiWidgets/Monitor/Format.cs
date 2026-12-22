using System.Globalization;
using System.Windows.Media;

namespace MiWidgets.Monitor;

/// <summary>LibreHardwareMonitor's SensorType, by name (the main app does not load the library).</summary>
public enum SensorType
{
    Unknown, Voltage, Current, Power, Clock, Temperature, Load, Frequency, Fan, Flow, Control, Level, Factor,
    Data, Throughput, TimeSpan, Timing, Energy, Noise, Conductivity, Humidity,
}

/// <summary>LibreHardwareMonitor's HardwareType, by name.</summary>
public enum HardwareType
{
    Unknown, Motherboard, SuperIO, Cpu, Memory, GpuNvidia, GpuAmd, GpuIntel, Storage, Network, Cooler,
    EmbeddedController, Psu, Battery, PowerMonitor,
}

/// <summary>Names (translated), icons, colours and value text for sensor and hardware types (copied from MiMonitor).</summary>
static class Format
{
    // Segoe Fluent Icons (checked against the font: tools/ has no list, see README).
    public const string IconCpu = "\uE950", IconRam = "\uE964", IconGpu = "\uE7F4", IconBoard = "\uE977",
        IconDrive = "\uEDA2", IconNet = "\uE839", IconChip = "\uEEA1", IconBolt = "\uE945", IconBattery = "\uEBA7",
        IconGauge = "\uEC4A", IconGears = "\uE9F5", IconPulse = "\uE9D9", IconThermo = "\uE9CA";

    /// <summary>Display order of sensor groups.</summary>
    public static readonly SensorType[] Order =
    {
        SensorType.Temperature, SensorType.Load, SensorType.Clock, SensorType.Power, SensorType.Fan, SensorType.Control,
        SensorType.Voltage, SensorType.Current, SensorType.Energy, SensorType.Data, SensorType.Throughput,
        SensorType.Level, SensorType.Frequency, SensorType.Factor, SensorType.Flow, SensorType.Timing,
        SensorType.TimeSpan, SensorType.Noise, SensorType.Humidity, SensorType.Conductivity,
    };

    public static string TypeName(SensorType t) => t switch
    {
        SensorType.Voltage => L.T("Voltajes"),
        SensorType.Current => L.T("Corrientes"),
        SensorType.Power => L.T("Potencia"),
        SensorType.Clock => L.T("Relojes"),
        SensorType.Temperature => L.T("Temperaturas"),
        SensorType.Load => L.T("Carga"),
        SensorType.Frequency => L.T("Frecuencias"),
        SensorType.Fan => L.T("Ventiladores"),
        SensorType.Flow => L.T("Caudal"),
        SensorType.Control => L.T("Control de ventiladores"),
        SensorType.Level => L.T("Niveles"),
        SensorType.Factor => L.T("Factores"),
        SensorType.Data => L.T("Datos"),
        SensorType.Throughput => L.T("Transferencia"),
        SensorType.TimeSpan => TimeWord,
        SensorType.Timing => L.T("Latencias"),
        SensorType.Energy => L.T("Energía"),
        SensorType.Noise => L.T("Ruido"),
        SensorType.Conductivity => L.T("Conductividad"),
        SensorType.Humidity => L.T("Humedad"),
        _ => t.ToString(),
    };

    public static string TypeSingular(SensorType t) => t switch
    {
        SensorType.Voltage => L.T("Voltaje"),
        SensorType.Current => L.T("Corriente"),
        SensorType.Power => L.T("Potencia"),
        SensorType.Clock => L.T("Reloj"),
        SensorType.Temperature => L.T("Temperatura"),
        SensorType.Load => L.T("Carga"),
        SensorType.Frequency => L.T("Frecuencia"),
        SensorType.Fan => L.T("Ventilador"),
        SensorType.Flow => L.T("Caudal"),
        SensorType.Control => L.T("Control"),
        SensorType.Level => L.T("Nivel"),
        SensorType.Factor => L.T("Factor"),
        SensorType.Data => L.T("Datos"),
        SensorType.Throughput => L.T("Transferencia"),
        SensorType.TimeSpan => TimeWord,
        SensorType.Timing => L.T("Latencia"),
        SensorType.Energy => L.T("Energía"),
        SensorType.Noise => L.T("Ruido"),
        SensorType.Conductivity => L.T("Conductividad"),
        SensorType.Humidity => L.T("Humedad"),
        _ => t.ToString(),
    };

    // "Tiempo" is also the Weather widget's name (key "Tiempo" = "Weather"), so it is translated here.
    static string TimeWord => L.Lang switch { "en" => "Time", "fr" => "Durée", _ => "Tiempo" };

    public static string TypeIcon(SensorType t) => t switch
    {
        SensorType.Temperature or SensorType.Humidity => IconThermo,
        SensorType.Load or SensorType.Control or SensorType.Level => IconGauge,
        SensorType.Clock or SensorType.Timing => "\uE916",
        SensorType.Power or SensorType.Energy or SensorType.Current => IconBolt,
        SensorType.Fan => "\uE72C",
        SensorType.Data => "\uE9F9",
        SensorType.Throughput => "\uE896",
        SensorType.TimeSpan => "\uE81C",
        SensorType.Noise => "\uE7F5",
        SensorType.Factor or SensorType.Flow => "\uE9D2",
        _ => IconPulse,
    };

    /// <summary>
    /// Colour of a sensor type. Used like the calendar colours in MiAgenda: the widget pills are
    /// tinted with it, the main window uses it for the sparkline.
    /// </summary>
    public static Color TypeColor(SensorType t) => t switch
    {
        SensorType.Temperature or SensorType.Humidity => Rgb(0xE39A62), // orange (coral is kept for "hot")
        SensorType.Load or SensorType.Control or SensorType.Level => Rgb(0x5B9BE6), // blue
        SensorType.Clock or SensorType.Frequency or SensorType.Timing => Rgb(0x9B87F5), // violet
        SensorType.Power or SensorType.Energy or SensorType.Current => Rgb(0xD9B85C), // gold
        SensorType.Fan or SensorType.Flow => Rgb(0x56B6D6), // cyan
        SensorType.Voltage => Rgb(0x4FC1A6), // teal
        SensorType.Data or SensorType.Throughput => Rgb(0x7CC46C), // green
        _ => Rgb(0xA8A29A),
    };

    /// <summary>MiAgenda's coral ("Ahora", today): a value over its limit.</summary>
    public static readonly Color Hot = Rgb(0xE8806F);

    public static string HardwareIcon(HardwareType t) => t switch
    {
        HardwareType.Cpu => IconCpu,
        HardwareType.Memory => IconRam,
        HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel => IconGpu,
        HardwareType.Motherboard => IconBoard,
        HardwareType.SuperIO or HardwareType.EmbeddedController => IconChip,
        HardwareType.Storage => IconDrive,
        HardwareType.Network => IconNet,
        HardwareType.Cooler => IconGears,
        HardwareType.Psu => IconBolt,
        HardwareType.Battery => IconBattery,
        HardwareType.PowerMonitor => IconGauge,
        _ => IconChip,
    };

    /// <summary>Order of hardware in the side bar.</summary>
    public static int HardwareRank(HardwareType t) => t switch
    {
        HardwareType.Cpu => 0,
        HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel => 1,
        HardwareType.Memory => 2,
        HardwareType.Motherboard => 3,
        HardwareType.Storage => 4,
        HardwareType.Network => 5,
        _ => 6,
    };

    public static SensorType ParseSensor(string name) => Enum.TryParse(name, out SensorType t) ? t : SensorType.Unknown;
    public static HardwareType ParseHardware(string name) => Enum.TryParse(name, out HardwareType t) ? t : HardwareType.Unknown;

    public static Color Rgb(int rgb) => Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);

    /// <summary>`amount` of colour and the rest of other (theme.mix in MiAgenda).</summary>
    public static Color Mix(Color colour, Color other, double amount) => Color.FromRgb(
        (byte)Math.Round(other.R + (colour.R - other.R) * amount),
        (byte)Math.Round(other.G + (colour.G - other.G) * amount),
        (byte)Math.Round(other.B + (colour.B - other.B) * amount));

    /// <summary>Value with its unit, e.g. "54,3 °C", "3,2 GB", "12 %".</summary>
    public static string Value(SensorType t, float? value, string name = "")
    {
        if (value is not float v || float.IsNaN(v)) return "–";
        return t switch
        {
            SensorType.Voltage => N(v, 3) + " V",
            SensorType.Current => N(v, 2) + " A",
            SensorType.Clock => v >= 10000 ? N(v / 1000, 2) + " GHz" : N(v, 0) + " MHz",
            SensorType.Load or SensorType.Control or SensorType.Level => N(v, 1) + " %",
            SensorType.Temperature => N(v, 1) + " °C",
            SensorType.Fan => N(v, 0) + " RPM",
            SensorType.Flow => N(v, 1) + " L/h",
            SensorType.Power => N(v, v >= 100 ? 0 : 1) + " W",
            SensorType.Data => Scaled(v, "B"),
            SensorType.Factor => N(v, 3),
            SensorType.Frequency => N(v, 1) + " Hz",
            SensorType.Throughput => name == "Connection Speed" ? Bits(v) : Scaled(v, "B/s"),
            SensorType.TimeSpan => Duration(v),
            SensorType.Timing => N(v, 3) + " ns",
            SensorType.Energy => N(v, 0) + " mWh",
            SensorType.Noise => N(v, 0) + " dBA",
            SensorType.Conductivity => N(v, 1) + " µS/cm",
            SensorType.Humidity => N(v, 0) + " %",
            _ => N(v, 1),
        };
    }

    /// <summary>Short value for the widget header, e.g. "54" with unit "°C".</summary>
    public static (string number, string unit) Split(SensorType t, float? value)
    {
        var text = Value(t, value);
        int space = text.IndexOf(' ');
        if (space < 0) return (text, "");
        var number = text[..space];
        // the big number reads better without the decimal: 54 °C, 37 %
        if (t is SensorType.Temperature or SensorType.Load or SensorType.Control or SensorType.Level or SensorType.Humidity
            && value is float v)
            number = N(v, 0);
        return (number, text[(space + 1)..]);
    }

    static string N(double v, int decimals) => v.ToString("N" + decimals, L.Culture);

    /// <summary>Data and throughput sensors report bytes; scaled from KB up, as upstream does.</summary>
    static string Scaled(double v, string unit)
    {
        const double K = 1024, M = K * K, G = M * K, T = G * K;
        if (v < M) return N(v / K, 1) + " K" + unit;
        if (v < G) return N(v / M, 1) + " M" + unit;
        if (v < T) return N(v / G, 1) + " G" + unit;
        return N(v / T, 2) + " T" + unit;
    }

    /// <summary>"Connection Speed" is in bits per second.</summary>
    static string Bits(double v) => v switch
    {
        >= 1e9 => N(v / 1e9, v % 1e9 == 0 ? 0 : 1) + " Gbps",
        >= 1e6 => N(v / 1e6, 0) + " Mbps",
        _ => N(v / 1e3, 0) + " Kbps",
    };

    static string Duration(float seconds)
    {
        var s = TimeSpan.FromSeconds(seconds);
        return s.TotalDays >= 1 ? $"{(int)s.TotalDays} d {s.Hours} h" : s.TotalHours >= 1 ? $"{(int)s.TotalHours} h {s.Minutes} min" : $"{s.Minutes} min {s.Seconds} s";
    }

    /// <summary>A value is "hot" (drawn in coral on the widget, like "Ahora" in MiAgenda).</summary>
    public static bool IsHot(SensorType t, float? value) => value is float v && t switch
    {
        SensorType.Temperature => v >= 80,
        SensorType.Load => v >= 90,
        _ => false,
    };
}
