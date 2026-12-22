using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Security.Principal;
using System.Text;
using System.Windows;
using System.Windows.Threading;

namespace MiWidgets.Monitor;

/// <summary>
/// The hardware monitor inside MiWidgets: starts MiWidgets.Sensors.exe (elevated through the
/// scheduled task when it exists, otherwise without elevation), reads its messages and keeps the
/// sensor views for the monitor window and the widget. Also owns which sensors the widget shows.
/// Nothing starts until the window or the widget needs it.
/// </summary>
static class SensorHub
{
    static MonitorConfig? _cfg;
    static Dispatcher Ui => Application.Current.Dispatcher;

    public static MonitorConfig Config => _cfg ??= MonitorConfig.Load();

    public static List<HardwareView> Hardware { get; } = new();
    public static Dictionary<string, SensorView> Sensors { get; } = new();

    /// <summary>Hardware or sensors appeared or went away (UI thread).</summary>
    public static event Action? StructureChanged;
    /// <summary>New values arrived (UI thread).</summary>
    public static event Action? Updated;
    /// <summary>Connected, disconnected, elevated… (UI thread).</summary>
    public static event Action? StatusChanged;
    /// <summary>The widget's sensor list changed (UI thread).</summary>
    public static event Action? WidgetChanged;

    // ---- status ----

    public static bool Connected { get; private set; }
    public static bool Elevated { get; private set; }
    public static string DriverName { get; private set; } = "";
    public static bool DriverOk { get; private set; }
    /// <summary>Why there is no data, in Spanish, or null.</summary>
    public static string? Problem { get; private set; }
    public static bool HasData => Sensors.Count > 0;

    public static void Save()
    {
        if (App.PreviewMode || _cfg == null) return;
        try { _cfg.Save(); }
        catch (Exception ex) { Log.Write("monitor_save_failed " + ex.Message); }
    }

    static MonitorWindow? _window;

    public static void OpenWindow()
    {
        if (_window == null)
        {
            _window = new MonitorWindow();
            _window.Closed += (_, _) => _window = null;
        }
        _window.Show();
        if (_window.WindowState == WindowState.Minimized) _window.WindowState = WindowState.Normal;
        _window.Activate();
    }

    internal static MonitorWindow? Window => _window;

    // ================= helper process =================

    static string HelperPath => Path.Combine(AppContext.BaseDirectory, "MiWidgets.Sensors.exe");
    static string PipeName => SensorProtocol.PipeName(WindowsIdentity.GetCurrent().User!.Value);

    static Thread? _thread;
    static volatile bool _running;
    static NamedPipeClientStream? _pipe;
    static StreamWriter? _out;
    static readonly object _writeLock = new();

    /// <summary>Connects to the helper (starting it if needed). Safe to call often.</summary>
    public static void Start()
    {
        if (_running || App.PreviewMode) return;
        _running = true;
        _thread = new Thread(Loop) { IsBackground = true, Name = "sensor hub" };
        _thread.Start();
    }

    /// <summary>On exit: tells the helper to quit (it also quits by itself when MiWidgets goes away).</summary>
    public static void Stop()
    {
        _window?.Close();
        if (!_running) return;
        _running = false;
        Send(new SensorMessage { T = "bye" });
        try { _pipe?.Dispose(); } catch { }
        Save();
    }

    /// <summary>The helper restarts (to switch driver, or to come back elevated).</summary>
    public static void RestartHelper()
    {
        Send(new SensorMessage { T = "bye" });
        // the loop sees the pipe close and starts it again
    }

    static void Loop()
    {
        int failures = 0;
        while (_running)
        {
            try
            {
                var pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
                if (!TryConnect(pipe, 500))
                {
                    if (!Launch(out var why))
                    {
                        SetStatus(false, why);
                        pipe.Dispose();
                        Thread.Sleep(5000);
                        continue;
                    }
                    if (!TryConnect(pipe, 15000))
                    {
                        pipe.Dispose();
                        failures++;
                        // the task may be broken (moved exe…): after a failure, start it without elevation
                        _forceUnelevated = failures >= 1;
                        SetStatus(false, L.T("El lector de sensores no responde. Reintentando…"));
                        Thread.Sleep(2000);
                        continue;
                    }
                }
                failures = 0;
                _pipe = pipe;
                lock (_writeLock) _out = new StreamWriter(pipe, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
                SendConfig();
                using var input = new StreamReader(pipe, new UTF8Encoding(false));
                while (_running && input.ReadLine() is { } line)
                {
                    SensorMessage? m;
                    try { m = SensorProtocol.Parse(line); } catch { continue; }
                    if (m != null) Ui.BeginInvoke(() => Handle(m));
                }
            }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException or InvalidOperationException) { }
            catch (Exception ex) { Log.Write("sensor_hub_failed " + ex); }
            lock (_writeLock) _out = null;
            try { _pipe?.Dispose(); } catch { }
            _pipe = null;
            if (!_running) break;
            SetStatus(false, null);
            Thread.Sleep(1000);
        }
    }

    static bool TryConnect(NamedPipeClientStream pipe, int ms)
    {
        try { pipe.Connect(ms); return true; }
        catch (TimeoutException) { return false; }
        catch (IOException) { return false; }
    }

    static volatile bool _forceUnelevated;

    /// <summary>Starts the helper: through the task (elevated, no prompt) when it is set up, otherwise as is.</summary>
    static bool Launch(out string? why)
    {
        why = null;
        if (!File.Exists(HelperPath))
        {
            why = L.T("No se encuentra MiWidgets.Sensors.exe junto a MiWidgets.exe.");
            return false;
        }
        try
        {
            if (!_forceUnelevated && TaskInstalled())
            {
                if (Schtasks($"/Run /TN \"{SensorProtocol.TaskName}\"", out _) == 0) return true;
                Log.Write("task_run_failed");
            }
            Process.Start(new ProcessStartInfo(HelperPath, "--serve") { UseShellExecute = false, CreateNoWindow = true });
            return true;
        }
        catch (Exception ex)
        {
            why = L.F("No se pudo iniciar el lector de sensores: {0}", ex.Message);
            Log.Write("helper_start_failed " + ex.Message);
            return false;
        }
    }

    /// <summary>The task exists and starts this copy of the helper (not one from another folder).</summary>
    public static bool TaskInstalled()
    {
        if (Schtasks($"/Query /TN \"{SensorProtocol.TaskName}\" /XML", out var xml) != 0) return false;
        return xml.Contains(System.Security.SecurityElement.Escape(HelperPath) ?? HelperPath, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Creates the task with one UAC prompt, then restarts the helper through it. False when the
    /// user said no or it failed (message in <paramref name="error"/>).
    /// </summary>
    public static bool EnableFullAccess(out string? error) => RunElevated("--install-task", out error);

    /// <summary>Deletes the task (one UAC prompt); the helper then runs without elevation.</summary>
    public static bool DisableFullAccess(out string? error) => RunElevated("--remove-task", out error);

    static bool RunElevated(string arg, out string? error)
    {
        error = null;
        try
        {
            using var p = Process.Start(new ProcessStartInfo(HelperPath, arg) { UseShellExecute = true, Verb = "runas" })!;
            p.WaitForExit();
            if (p.ExitCode != 0)
            {
                error = L.F("schtasks terminó con el código {0} (detalles en sensors-log.txt).", p.ExitCode);
                return false;
            }
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            return false; // UAC cancelled: nothing to report
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
        _forceUnelevated = false;
        RestartHelper();
        return true;
    }

    static int Schtasks(string args, out string output)
    {
        using var p = Process.Start(new ProcessStartInfo("schtasks.exe", args)
        {
            CreateNoWindow = true, UseShellExecute = false, RedirectStandardError = true, RedirectStandardOutput = true,
            StandardOutputEncoding = Encoding.UTF8,
        })!;
        output = p.StandardOutput.ReadToEnd();
        p.StandardError.ReadToEnd();
        p.WaitForExit();
        return p.ExitCode;
    }

    static void Send(SensorMessage m)
    {
        lock (_writeLock)
        {
            try { _out?.WriteLine(SensorProtocol.Serialize(m)); }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException) { }
        }
    }

    /// <summary>Interval, driver and categories to the helper (after a settings change too).</summary>
    public static void SendConfig() => Send(new SensorMessage
    {
        T = "config", IntervalMs = Config.IntervalMs, WantedDriver = Config.Driver, Categories = Config.Categories(),
    });

    public static void ResetMinMax() => Send(new SensorMessage { T = "reset" });

    static void SetStatus(bool connected, string? problem) => Ui.BeginInvoke(() =>
    {
        Connected = connected;
        Problem = problem;
        StatusChanged?.Invoke();
    });

    // ================= messages =================

    static bool _upgradeTried;
    static List<HardwareDto> _tree = new();
    /// <summary>Sensor of each value in a "v" message (null: filtered out).</summary>
    static List<SensorView?> _order = new();

    static void Handle(SensorMessage m)
    {
        switch (m.T)
        {
            case "hello":
                Connected = true;
                Problem = null;
                Elevated = m.Elevated;
                DriverName = m.Driver ?? "";
                DriverOk = m.DriverOk;
                Log.Write($"helper elevated={Elevated} driver={DriverName} ok={DriverOk}");
                StatusChanged?.Invoke();
                // a helper left from before without elevation, while the task is set up: come back elevated
                if (!Elevated && !_forceUnelevated && !_upgradeTried)
                {
                    _upgradeTried = true;
                    ThreadPool.QueueUserWorkItem(_ => { if (TaskInstalled()) RestartHelper(); });
                }
                break;
            case "tree":
                _tree = m.Hw ?? new();
                Rebuild();
                break;
            case "v":
                if (m.V == null) break;
                for (int i = 0; i < _order.Count && i < m.V.Length; i++)
                    _order[i]?.Set(m.V[i], m.Min?.ElementAtOrDefault(i), m.Max?.ElementAtOrDefault(i));
                Updated?.Invoke();
                break;
        }
    }

    /// <summary>Re-reads the last tree with the current filters, keeping the views (and history) of sensors that stay.</summary>
    public static void Rebuild()
    {
        var oldHardware = Hardware.ToDictionary(h => h.Id);
        var oldSensors = new Dictionary<string, SensorView>(Sensors);
        Hardware.Clear();
        Sensors.Clear();
        _order = new();

        var views = new List<HardwareView>();
        foreach (var dto in _tree)
        {
            bool shown = Config.ShowVirtualNics || !dto.Virtual;
            HardwareView? view = null;
            if (shown)
            {
                if (oldHardware.TryGetValue(dto.Id, out view)) view.Rebind(dto);
                else view = new HardwareView(dto);
                view.Sensors.Clear();
            }
            foreach (var s in dto.Sensors)
            {
                if (view == null || (s.Hidden && !Config.ShowHidden) || Sensors.ContainsKey(s.Id))
                {
                    _order.Add(null);
                    continue;
                }
                if (oldSensors.TryGetValue(s.Id, out var sv)) sv.Rebind(s, view);
                else sv = new SensorView(s, view);
                sv.CustomName = Config.Names.GetValueOrDefault(s.Id);
                Sensors[s.Id] = sv;
                view.Sensors.Add(sv);
                _order.Add(sv);
            }
            if (view is { Count: > 0 })
            {
                view.Changed();
                views.Add(view);
            }
        }
        Hardware.AddRange(views.OrderBy(h => h.Rank).ThenBy(h => h.Type == HardwareType.GpuNvidia ? 0 : 1).ThenBy(h => h.Name));

        if (Config.WidgetSensors == null && Sensors.Count > 0)
        {
            Config.WidgetSensors = Defaults();
            Save();
        }
        foreach (var sv in Sensors.Values) sv.OnWidget = WidgetIds.Contains(sv.Id);
        StructureChanged?.Invoke();
        WidgetChanged?.Invoke();
    }

    // ================= widget sensors =================

    public static IReadOnlyList<string> WidgetIds => Config.WidgetSensors ?? (IReadOnlyList<string>)Array.Empty<string>();
    public static bool OnWidget(SensorView s) => WidgetIds.Contains(s.Id);
    public static bool IsFeatured(SensorView s) => Shown().FirstOrDefault() == s;

    /// <summary>Widget sensors that exist right now, in order.</summary>
    public static List<SensorView> Shown() =>
        WidgetIds.Select(id => Sensors.GetValueOrDefault(id)).OfType<SensorView>().ToList();

    /// <summary>Star in the monitor window. Adding a sensor also puts the widget on the desktop if it is not there.</summary>
    public static void Toggle(SensorView s)
    {
        var list = Config.WidgetSensors ??= new List<string>();
        bool added = !list.Remove(s.Id);
        if (added) list.Add(s.Id);
        CommitWidget();
        if (added) App.EnsureWidget(HardwareWidget.Kind);
    }

    public static void Feature(SensorView s)
    {
        var list = Config.WidgetSensors ??= new List<string>();
        list.Remove(s.Id);
        list.Insert(0, s.Id);
        CommitWidget();
    }

    public static void RemoveFromWidget(SensorView s)
    {
        Config.WidgetSensors?.Remove(s.Id);
        CommitWidget();
    }

    public static void SetName(SensorView s, string? name)
    {
        if (name == null) Config.Names.Remove(s.Id);
        else Config.Names[s.Id] = name;
        s.CustomName = name;
        Save();
        WidgetChanged?.Invoke();
    }

    public static void NotifyWidget() => WidgetChanged?.Invoke();

    static void CommitWidget()
    {
        foreach (var sv in Sensors.Values) sv.OnWidget = WidgetIds.Contains(sv.Id);
        Save();
        WidgetChanged?.Invoke();
    }

    /// <summary>A useful first set: CPU and GPU temperature and load, memory load, the first drive's temperature.</summary>
    static List<string> Defaults()
    {
        var all = Hardware.SelectMany(h => h.Sensors).ToList();
        var picked = new List<string>();
        void Pick(Func<SensorView, bool> filter, params string[] names)
        {
            var candidates = all.Where(filter).ToList();
            var hit = names.Select(n => candidates.FirstOrDefault(s => s.OriginalName == n)).FirstOrDefault(s => s != null)
                      ?? (names.Length == 0 ? candidates.FirstOrDefault() : null);
            if (hit != null && !picked.Contains(hit.Id)) picked.Add(hit.Id);
        }
        bool Cpu(SensorView s) => s.Root.Type == HardwareType.Cpu;
        static bool IsGpu(HardwareType t) => t is HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel;
        // the discrete card: NVIDIA first, otherwise the GPU with the most sensors (an iGPU has fewer)
        var gpu = Hardware.Where(h => IsGpu(h.Type))
            .OrderBy(h => h.Type == HardwareType.GpuNvidia ? 0 : 1).ThenByDescending(h => h.Count).FirstOrDefault();

        Pick(s => Cpu(s) && s.Type == SensorType.Temperature, "CPU Package", "Core (Tctl/Tdie)", "Core (Tctl)", "Core Average", "Core Max");
        Pick(s => Cpu(s) && s.Type == SensorType.Load, "CPU Total");
        Pick(s => s.Root == gpu && s.Type == SensorType.Temperature, "GPU Core", "GPU Hot Spot");
        Pick(s => s.Root == gpu && s.Type == SensorType.Load, "GPU Core", "D3D 3D");
        Pick(s => s.Root.Type == HardwareType.Memory && s.Type == SensorType.Load, "Memory");
        Pick(s => s.Root.Type == HardwareType.Storage && s.Type == SensorType.Temperature, "Temperature", "Composite Temperature", "Temperature 1");
        return picked;
    }

    // ================= preview =================

    /// <summary>--preview: a made-up PC instead of the helper.</summary>
    internal static void UseForPreview(MonitorConfig cfg, List<HardwareDto> tree, Func<int, float?[]> values)
    {
        _cfg = cfg;
        _tree = tree;
        Connected = true;
        Elevated = true;
        DriverName = "PawnIO";
        DriverOk = true;
        Rebuild();
        for (int t = 0; t < 40; t++) Handle(new SensorMessage { T = "v", V = values(t), Min = values(0), Max = values(13) });
    }
}
