using System.IO;
using System.Windows;

namespace MiWidgets;

public partial class App : Application
{
    const string MutexName = "MiWidgets.SingleInstance";
    const string ShowEventName = "MiWidgets.Show";

    static Mutex? _mutex;
    static EventWaitHandle? _showEvent;
    static AppConfig _cfg = new();
    static WidgetManager? _widgets;
    static Tray? _tray;
    static MainWindow? _main;

    public static bool Exiting { get; private set; }

    /// <summary>A widget was added or removed (for windows that offer "Añadir widget").</summary>
    public static event Action? WidgetsChanged;

    public static bool HasWidget(WidgetKind kind) => _widgets?.CountOf(kind) > 0;

    /// <summary>Puts a widget of this kind on the desktop if there is none; with <paramref name="locate"/>, makes it blink.</summary>
    public static void EnsureWidget(WidgetKind kind, bool locate = false)
    {
        if (_widgets == null) return;
        var state = _widgets.States.FirstOrDefault(s => s.Kind == kind.Id) ?? _widgets.Add(kind);
        if (locate && state != null) _widgets.Locate(state);
    }
    /// <summary>--preview: never write the user's config.</summary>
    public static bool PreviewMode { get; set; }

    public static void SaveConfig()
    {
        if (PreviewMode) return;
        try { _cfg.Save(); }
        catch (Exception ex) { Log.Write("config_save_failed " + ex.Message); }
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // before any window or text is built; `--lang en` overrides it (previews and checks)
        int lang = Array.IndexOf(e.Args, "--lang");
        L.Init(lang >= 0 && lang + 1 < e.Args.Length ? e.Args[lang + 1] : AppConfig.Load().Language);
        Themes.Apply(null);
        DispatcherUnhandledException += (_, ex) =>
        {
            Log.Write("unhandled " + ex.Exception);
            ex.Handled = true;
        };

        int check = Array.IndexOf(e.Args, "--agenda-check");
        if (check >= 0 && check + 1 < e.Args.Length)
        {
            PreviewMode = true;
            var file = e.Args[check + 1];
            Dispatcher.InvokeAsync(async () =>
            {
                System.IO.File.WriteAllText(file, await Agenda.AgendaHub.Check());
                Shutdown();
            });
            return;
        }

        int mediaCheck = Array.IndexOf(e.Args, "--media-check");
        if (mediaCheck >= 0 && mediaCheck + 1 < e.Args.Length)
        {
            PreviewMode = true;
            var file = e.Args[mediaCheck + 1];
            Dispatcher.InvokeAsync(async () =>
            {
                System.IO.File.WriteAllText(file, await Media.MediaHub.Check());
                Shutdown();
            });
            return;
        }

        // `--calc-check in.txt out.txt`: evaluates every line of in.txt (after loading the currency rates)
        int calcCheck = Array.IndexOf(e.Args, "--calc-check");
        if (calcCheck >= 0 && calcCheck + 2 < e.Args.Length)
        {
            var input = e.Args[calcCheck + 1];
            var output = e.Args[calcCheck + 2];
            void Finish()
            {
                var head = $"cambios: {(Calc.Rates.Current == null ? "no" : Calc.Rates.Current.Count + " monedas del " + Calc.Rates.Day)}\n";
                System.IO.File.WriteAllText(output, head + Calc.Calculator.Check(System.IO.File.ReadAllLines(input)));
                Shutdown();
            }
            Calc.Rates.Changed += Finish;
            Calc.Rates.Ensure();
            if (Calc.Rates.Current != null) { Calc.Rates.Changed -= Finish; Finish(); }
            return;
        }

        int preview = Array.IndexOf(e.Args, "--preview");
        if (preview >= 0)
        {
            Preview.Run(preview + 1 < e.Args.Length ? e.Args[preview + 1] : ".");
            return;
        }

        _mutex = new Mutex(true, MutexName, out bool first);
        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        if (!first)
        {
            _showEvent.Set(); // the running copy opens its window
            Shutdown();
            return;
        }
        new Thread(() =>
        {
            while (_showEvent.WaitOne())
                Dispatcher.BeginInvoke(() => _main?.ShowAndActivate());
        }) { IsBackground = true }.Start();

        _cfg = AppConfig.Load();
        Themes.Apply(_cfg.Theme);
        _widgets = new WidgetManager(_cfg);
        _widgets.Changed += () => WidgetsChanged?.Invoke();
        _main = new MainWindow(_cfg, _widgets);
        MainWindow = _main;
        _tray = new Tray { WidgetsHidden = () => _widgets.Hidden };
        _tray.OpenMain += () => _main.ShowAndActivate();
        _tray.OpenGallery += () => _main.ShowAndActivate("gallery");
        _tray.ToggleWidgets += () => _widgets.Hidden = !_widgets.Hidden;
        _tray.OpenSoundboard += Sounds.Soundboard.Open;
        _tray.StopSounds += Sounds.Soundboard.StopAll;
        _tray.OpenMonitor += Monitor.SensorHub.OpenWindow;
        _widgets.OpenMainRequested += page => _main.ShowAndActivate(page);

        _widgets.Start();
        // with no widgets yet there is nothing on screen: open the window so the user sees the app
        bool minimized = _cfg.StartMinimized || e.Args.Contains("--autostart");
        if (!minimized || _cfg.Widgets.Count == 0) _main.Show();
        Log.Write($"start widgets={_cfg.Widgets.Count} args={string.Join(' ', e.Args)}");
    }

    /// <summary>Starts a new copy of the app and closes this one (after changing the language).</summary>
    public static void Restart()
    {
        if (PreviewMode || Exiting) return;
        var path = Environment.ProcessPath;
        if (path == null) return;
        var psi = new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = false };
        // `dotnet MiWidgets.dll` while developing
        if (Path.GetFileNameWithoutExtension(path).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
            psi.ArgumentList.Add(typeof(App).Assembly.Location);
        Quit();
        // the new copy must not find this one running
        try { _mutex?.ReleaseMutex(); } catch { }
        _mutex?.Dispose();
        _mutex = null;
        try { System.Diagnostics.Process.Start(psi); }
        catch (Exception ex) { Log.Write("restart_failed " + ex.Message); }
    }

    public static void Quit()
    {
        if (Exiting) return;
        Exiting = true;
        _main?.RememberPlacement();
        _widgets?.CloseAll();
        Sounds.Soundboard.Shutdown();
        Monitor.SensorHub.Stop();
        Agenda.AgendaHub.Stop();
        SaveConfig();
        _main?.Close();
        _tray?.Dispose();
        Current.Shutdown();
    }
}
