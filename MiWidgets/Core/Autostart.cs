using Microsoft.Win32;

namespace MiWidgets;

/// <summary>
/// "Iniciar con Windows" with the user's Run key. MiWidgets runs without elevation, so (unlike
/// MiMonitor) it needs no scheduled task.
/// </summary>
static class Autostart
{
    const string Key = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string Name = "MiWidgets";

    /// <summary>The published MiWidgets.exe; null when running as `dotnet MiWidgets.dll`.</summary>
    static string? Exe =>
        Environment.ProcessPath is { } p && p.EndsWith("MiWidgets.exe", StringComparison.OrdinalIgnoreCase) ? p : null;

    public static bool Available => Exe != null;

    public static bool Enabled
    {
        get
        {
            using var k = Registry.CurrentUser.OpenSubKey(Key);
            return k?.GetValue(Name) is string;
        }
        set
        {
            using var k = Registry.CurrentUser.CreateSubKey(Key);
            if (value)
            {
                var exe = Exe ?? throw new InvalidOperationException(L.T("Solo se puede activar desde MiWidgets.exe."));
                k.SetValue(Name, $"\"{exe}\" --autostart");
            }
            else k.DeleteValue(Name, false);
        }
    }
}
