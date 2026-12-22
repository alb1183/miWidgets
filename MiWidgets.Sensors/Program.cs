using System.Diagnostics;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using LibreHardwareMonitor.Hardware;
using LibreHardwareMonitor.KernelDriver;
using MiWidgets.Monitor;
using PawnIoDriver = LibreHardwareMonitor.KernelDriver.PawnIo.PawnIo;

namespace MiWidgets.Sensors;

/// <summary>
/// MiWidgets.Sensors.exe
///   --serve         read the sensors and serve them on the user's pipe (what MiWidgets starts)
///   --install-task  create the scheduled task that starts "--serve" elevated (run elevated, once)
///   --remove-task   delete it (run elevated)
/// </summary>
static class Program
{
    static int Main(string[] args)
    {
        try
        {
            if (args.Contains("--install-task")) return Elevation.Install();
            if (args.Contains("--remove-task")) return Elevation.Remove();
            if (args.Contains("--serve")) return Server.Run();
            return 2;
        }
        catch (Exception ex)
        {
            Log.Write("fatal " + ex);
            return 1;
        }
    }
}

static class Log
{
    static readonly object Lock = new();
    static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MiWidgets");

    public static void Write(string line)
    {
        try
        {
            lock (Lock)
            {
                Directory.CreateDirectory(Dir);
                var path = Path.Combine(Dir, "sensors-log.txt");
                if (File.Exists(path) && new FileInfo(path).Length > 256 * 1024) File.Move(path, path + ".old", true);
                File.AppendAllText(path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {line}{Environment.NewLine}");
            }
        }
        catch { }
    }
}

/// <summary>Serves one MiWidgets at a time; quits when nobody has been connected for a while.</summary>
static class Server
{
    static readonly TimeSpan FirstWait = TimeSpan.FromSeconds(30), IdleWait = TimeSpan.FromSeconds(15);

    public static int Run()
    {
        var user = WindowsIdentity.GetCurrent().User!;
        using var mutex = new Mutex(true, "MiWidgets.Sensors." + user.Value, out bool first);
        if (!first) { Log.Write("already_running"); return 0; }

        bool elevated = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
        Log.Write($"serve elevated={elevated} pid={Environment.ProcessId}");
        using var reader = new SensorReader(elevated);

        // only this Windows user may open the pipe (elevated or not: same SID)
        var security = new PipeSecurity();
        security.AddAccessRule(new PipeAccessRule(user, PipeAccessRights.ReadWrite | PipeAccessRights.CreateNewInstance, AccessControlType.Allow));

        var wait = FirstWait;
        while (true)
        {
            using var pipe = NamedPipeServerStreamAcl.Create(SensorProtocol.PipeName(user.Value), PipeDirection.InOut, 1,
                PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 0, 0, security);
            using (var cts = new CancellationTokenSource(wait))
            {
                try { pipe.WaitForConnectionAsync(cts.Token).GetAwaiter().GetResult(); }
                catch (OperationCanceledException)
                {
                    Log.Write("idle_exit");
                    return 0;
                }
            }
            Log.Write("client_connected");
            bool bye = new Session(pipe, reader).Run();
            Log.Write(bye ? "client_bye" : "client_gone");
            if (bye) return 0;
            wait = IdleWait;
        }
    }
}

/// <summary>One connected MiWidgets: commands in on a thread, readings out on this one.</summary>
sealed class Session(NamedPipeServerStream pipe, SensorReader reader)
{
    readonly object _write = new();
    readonly AutoResetEvent _wake = new(false);
    volatile bool _open = true, _bye;
    StreamWriter? _out;

    public bool Run()
    {
        _out = new StreamWriter(pipe, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
        var input = new Thread(ReadCommands) { IsBackground = true, Name = "commands" };
        input.Start();

        // give MiWidgets a moment to send its config (the driver must be chosen before opening)
        reader.ConfigReceived.WaitOne(TimeSpan.FromSeconds(3));
        reader.EnsureOpen();
        Send(reader.Hello());

        string sentTree = "";
        while (_open)
        {
            try
            {
                reader.Update();
                var (tree, signature) = reader.Tree();
                if (signature != sentTree)
                {
                    Send(new SensorMessage { T = "tree", Hw = tree });
                    sentTree = signature;
                }
                Send(reader.Values());
            }
            catch (IOException) { break; }
            catch (ObjectDisposedException) { break; }
            catch (Exception ex) { Log.Write("update_failed " + ex.Message); }
            _wake.WaitOne(reader.IntervalMs);
        }
        _open = false;
        return _bye;
    }

    void Send(SensorMessage m)
    {
        lock (_write) _out!.WriteLine(SensorProtocol.Serialize(m));
    }

    void ReadCommands()
    {
        try
        {
            using var input = new StreamReader(pipe, new UTF8Encoding(false));
            while (_open && input.ReadLine() is { } line)
            {
                // lines are small; anything else is not MiWidgets
                if (line.Length > 8192) break;
                SensorMessage? m;
                try { m = SensorProtocol.Parse(line); } catch { continue; }
                switch (m?.T)
                {
                    case "config": reader.Apply(m); break;
                    case "reset": reader.ResetMinMax(); break;
                    case "bye": _bye = true; _open = false; break;
                }
                _wake.Set();
            }
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException) { }
        _open = false;
        _wake.Set();
    }
}

/// <summary>The library's <see cref="Computer"/>, opened once per helper process.</summary>
sealed class SensorReader(bool elevated) : IDisposable
{
    readonly Computer _computer = new();
    readonly object _lock = new();
    readonly UpdateVisitor _visitor = new();
    List<ISensor> _order = new();
    HashSet<string>? _physicalNics;
    bool _opened;
    string _wantedDriver = "";
    string _driverName = "";
    bool _driverOk;

    public ManualResetEvent ConfigReceived { get; } = new(false);
    public int IntervalMs { get; private set; } = 1000;

    public void Apply(SensorMessage m)
    {
        IntervalMs = Math.Clamp(m.IntervalMs, 250, 60000);
        if (m.WantedDriver is { } d && d is "" or "PawnIo" or "Hawk") _wantedDriver = d;
        var c = m.Categories ?? new();
        bool On(string name) => c.GetValueOrDefault(name, true);
        lock (_lock)
        {
            _computer.IsCpuEnabled = On("Cpu");
            _computer.IsGpuEnabled = On("Gpu");
            _computer.IsMemoryEnabled = On("Memory");
            _computer.IsMotherboardEnabled = On("Motherboard");
            _computer.IsStorageEnabled = On("Storage");
            _computer.IsNetworkEnabled = On("Network");
            _computer.IsControllerEnabled = On("Controller");
            _computer.IsPsuEnabled = On("Psu");
            _computer.IsBatteryEnabled = On("Battery");
        }
        ConfigReceived.Set();
    }

    public void EnsureOpen()
    {
        lock (_lock)
        {
            if (_opened) return;
            _opened = true;
            try
            {
                HardwareDriver.Kind = Enum.TryParse(_wantedDriver, true, out HardwareDriverKind kind) ? kind
                    : PawnInstalled() ? HardwareDriverKind.PawnIo : HardwareDriverKind.Hawk;
                if (!ConfigReceived.WaitOne(0))
                    _computer.IsCpuEnabled = _computer.IsGpuEnabled = _computer.IsMemoryEnabled = _computer.IsMotherboardEnabled =
                        _computer.IsStorageEnabled = _computer.IsNetworkEnabled = _computer.IsControllerEnabled =
                        _computer.IsPsuEnabled = _computer.IsBatteryEnabled = true;
                _computer.Open();
                _driverName = HardwareDriver.Kind == HardwareDriverKind.PawnIo ? "PawnIO" : "HAWK";
                // the library keeps the open state internal: without elevation (or PawnIO) the driver cannot open
                _driverOk = elevated && (HardwareDriver.Kind != HardwareDriverKind.PawnIo || PawnInstalled());
                Log.Write($"open driver={_driverName} driver_ok={_driverOk} hardware={_computer.Hardware.Count}");
            }
            catch (Exception ex)
            {
                Log.Write("open_failed " + ex);
            }
        }
    }

    static bool PawnInstalled()
    {
        try { return PawnIoDriver.IsInstalled; } catch { return false; }
    }

    public SensorMessage Hello() => new()
    {
        T = "hello", Elevated = elevated, Driver = _driverName, DriverOk = _driverOk,
    };

    public void Update()
    {
        lock (_lock) _computer.Accept(_visitor);
    }

    public void ResetMinMax()
    {
        lock (_lock)
            foreach (var s in _order) { s.ResetMin(); s.ResetMax(); }
    }

    /// <summary>The hardware tree, and a signature to tell whether it changed since the last one sent.</summary>
    public (List<HardwareDto> tree, string signature) Tree()
    {
        lock (_lock)
        {
            var sig = new StringBuilder();
            var tree = new List<HardwareDto>();
            var order = new List<ISensor>();
            foreach (var hw in _computer.Hardware)
            {
                var dto = new HardwareDto
                {
                    Id = hw.Identifier.ToString(), Name = hw.Name, Type = hw.HardwareType.ToString(),
                    Virtual = hw.HardwareType == HardwareType.Network && IsVirtualNic(hw),
                };
                void Collect(IHardware h)
                {
                    sig.Append(h.Identifier).Append(':').Append(h.Sensors.Length).Append(';');
                    foreach (var s in h.Sensors)
                    {
                        s.ValuesTimeWindow = TimeSpan.Zero; // MiWidgets keeps its own short history
                        order.Add(s);
                        dto.Sensors.Add(new SensorDto
                        {
                            Id = s.Identifier.ToString(), Name = s.Name, Type = s.SensorType.ToString(), Index = s.Index,
                            Hardware = s.Hardware.Name, Hidden = s.IsDefaultHidden,
                        });
                    }
                    foreach (var sub in h.SubHardware) Collect(sub);
                }
                Collect(hw);
                tree.Add(dto);
            }
            _order = order;
            return (tree, sig.ToString());
        }
    }

    public SensorMessage Values()
    {
        lock (_lock)
        {
            static float? Clean(float? v) => v is float f && !float.IsNaN(f) && !float.IsInfinity(f) ? f : null;
            return new SensorMessage
            {
                T = "v",
                V = _order.Select(s => Clean(s.Value)).ToArray(),
                Min = _order.Select(s => Clean(s.Min)).ToArray(),
                Max = _order.Select(s => Clean(s.Max)).ToArray(),
            };
        }
    }

    bool IsVirtualNic(IHardware h)
    {
        _physicalNics ??= PhysicalNics() ?? new HashSet<string>();
        if (_physicalNics.Count == 0) return false; // WMI failed: hide nothing by mistake
        var guid = Uri.UnescapeDataString(h.Identifier.ToString().Split('/').Last()).ToUpperInvariant();
        return !_physicalNics.Contains(guid);
    }

    /// <summary>
    /// Interface GUIDs of real network cards (MSFT_NetAdapter.HardwareInterface, as Get-NetAdapter
    /// reports it). Win32_NetworkAdapter.PhysicalAdapter is no good: it calls VMware and TAP adapters physical.
    /// </summary>
    static HashSet<string>? PhysicalNics()
    {
        try
        {
            using var searcher = new System.Management.ManagementObjectSearcher(@"root\StandardCimv2",
                "SELECT InterfaceGuid FROM MSFT_NetAdapter WHERE HardwareInterface = TRUE");
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var o in searcher.Get())
                if (o["InterfaceGuid"] is string g) set.Add(g.ToUpperInvariant());
            return set;
        }
        catch (Exception ex)
        {
            Log.Write("nic_query_failed " + ex.Message);
            return null;
        }
    }

    public void Dispose()
    {
        try { lock (_lock) if (_opened) _computer.Close(); }
        catch (Exception ex) { Log.Write("close_failed " + ex.Message); }
    }

    sealed class UpdateVisitor : IVisitor
    {
        public void VisitComputer(IComputer computer) => computer.Traverse(this);

        public void VisitHardware(IHardware hardware)
        {
            try { hardware.Update(); }
            catch (Exception ex) { Log.Write($"hardware_update_failed {hardware.Name}: {ex.Message}"); }
            foreach (var sub in hardware.SubHardware) sub.Accept(this);
        }

        public void VisitSensor(ISensor sensor) { }
        public void VisitParameter(IParameter parameter) { }
    }
}

/// <summary>
/// The scheduled task "MiWidgets Sensores": runs "--serve" with the highest privileges, no trigger
/// (only on demand), so MiWidgets can start the helper elevated without a UAC prompt each time.
/// Creating or deleting it needs elevation; MiWidgets runs this exe with "runas" for that, once.
/// </summary>
static class Elevation
{
    public static int Install()
    {
        var exe = Environment.ProcessPath ?? throw new InvalidOperationException("ruta desconocida");
        var user = WindowsIdentity.GetCurrent().Name;
        var xml = $"""
            <?xml version="1.0" encoding="UTF-16"?>
            <Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
              <RegistrationInfo><Description>Lee los sensores de hardware para MiWidgets (temperaturas, cargas, ventiladores).</Description></RegistrationInfo>
              <Triggers />
              <Principals><Principal id="Author"><UserId>{Esc(user)}</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>
              <Settings>
                <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
                <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
                <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
                <AllowStartOnDemand>true</AllowStartOnDemand>
                <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
                <Priority>5</Priority>
              </Settings>
              <Actions Context="Author"><Exec><Command>{Esc(exe)}</Command><Arguments>--serve</Arguments></Exec></Actions>
            </Task>
            """;
        var file = Path.Combine(Path.GetTempPath(), $"MiWidgets_task_{Guid.NewGuid():N}.xml");
        try
        {
            File.WriteAllText(file, xml, Encoding.Unicode);
            int code = Schtasks($"/Create /TN \"{SensorProtocol.TaskName}\" /XML \"{file}\" /F");
            Log.Write($"task_install exit={code}");
            return code;
        }
        finally { try { File.Delete(file); } catch { } }
    }

    public static int Remove()
    {
        int code = Schtasks($"/Delete /TN \"{SensorProtocol.TaskName}\" /F");
        Log.Write($"task_remove exit={code}");
        return code;
    }

    static string Esc(string s) => System.Security.SecurityElement.Escape(s) ?? s;

    static int Schtasks(string args)
    {
        using var p = Process.Start(new ProcessStartInfo("schtasks.exe", args)
        {
            CreateNoWindow = true, UseShellExecute = false, RedirectStandardError = true, RedirectStandardOutput = true,
        })!;
        p.StandardOutput.ReadToEnd();
        var err = p.StandardError.ReadToEnd().Trim();
        p.WaitForExit();
        if (p.ExitCode != 0) Log.Write("schtasks_error " + err);
        return p.ExitCode;
    }
}
