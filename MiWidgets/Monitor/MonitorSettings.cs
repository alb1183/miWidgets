using System.Windows;
using System.Windows.Controls;

namespace MiWidgets.Monitor;

/// <summary>The monitor's settings (MiMonitor's, minus what MiWidgets' own settings cover).</summary>
sealed class MonitorSettings
{
    static readonly (string text, int ms)[] Intervals = { (0.5.ToString(L.Culture) + " s", 500), ("1 s", 1000), ("2 s", 2000), ("5 s", 5000) };
    static readonly (string text, string value)[] Drivers =
    {
        (L.T("Automático (PawnIO si está instalado)"), ""), ("PawnIO", "PawnIo"), ("HAWK", "Hawk"),
    };

    readonly Window _w;
    readonly MonitorConfig _cfg = SensorHub.Config;
    readonly ComboBox _interval = new(), _driver = new(), _style = new();
    readonly CheckBox _hidden, _virtualNics;
    readonly List<(CheckBox box, Action<bool> set)> _hardware = new();

    public bool DriverChanged { get; private set; }
    public bool FiltersChanged { get; private set; }

    public MonitorSettings(Window owner)
    {
        var cfg = _cfg;
        _w = Ui.Dialog(owner, L.T("Ajustes del monitor"), 460);

        foreach (var (text, _) in Intervals) _interval.Items.Add(text);
        _interval.SelectedIndex = Math.Max(0, Array.FindIndex(Intervals, i => i.ms == cfg.IntervalMs));
        foreach (var (text, _) in Drivers) _driver.Items.Add(text);
        _driver.SelectedIndex = Math.Max(0, Array.FindIndex(Drivers, d => string.Equals(d.value, cfg.Driver, StringComparison.OrdinalIgnoreCase)));

        var read = new Grid { ColumnDefinitions = { new ColumnDefinition { Width = new GridLength(120) }, new ColumnDefinition { Width = new GridLength(12) }, new ColumnDefinition() } };
        var a = new StackPanel { Children = { Ui.Label(L.T("Actualizar cada")), _interval } };
        var b = new StackPanel { Children = { Ui.Label(L.T("Driver")), _driver } };
        Grid.SetColumn(b, 2);
        read.Children.Add(a);
        read.Children.Add(b);

        var hw = new Grid { ColumnDefinitions = { new ColumnDefinition(), new ColumnDefinition { Width = new GridLength(24) }, new ColumnDefinition() } };
        void Hw(string text, bool value, Action<bool> set)
        {
            var box = new CheckBox { Content = text, IsChecked = value };
            int i = _hardware.Count;
            if (i % 2 == 0) hw.RowDefinitions.Add(new RowDefinition());
            Grid.SetRow(box, i / 2);
            Grid.SetColumn(box, i % 2 == 0 ? 0 : 2);
            hw.Children.Add(box);
            _hardware.Add((box, set));
        }
        Hw(L.T("Procesador"), cfg.CpuEnabled, v => cfg.CpuEnabled = v);
        Hw(L.T("Tarjeta gráfica"), cfg.GpuEnabled, v => cfg.GpuEnabled = v);
        Hw(L.T("Memoria"), cfg.MemoryEnabled, v => cfg.MemoryEnabled = v);
        Hw(L.T("Placa base"), cfg.MotherboardEnabled, v => cfg.MotherboardEnabled = v);
        Hw(L.T("Almacenamiento"), cfg.StorageEnabled, v => cfg.StorageEnabled = v);
        Hw(L.T("Red"), cfg.NetworkEnabled, v => cfg.NetworkEnabled = v);
        Hw(L.T("Refrigeración"), cfg.ControllerEnabled, v => cfg.ControllerEnabled = v);
        Hw(L.T("Fuente de alimentación"), cfg.PsuEnabled, v => cfg.PsuEnabled = v);
        Hw(L.T("Batería"), cfg.BatteryEnabled, v => cfg.BatteryEnabled = v);

        _hidden = new CheckBox { Content = L.T("Mostrar sensores ocultos"), IsChecked = cfg.ShowHidden };
        _virtualNics = new CheckBox { Content = L.T("Mostrar adaptadores de red virtuales"), IsChecked = cfg.ShowVirtualNics };
        _style.Items.Add(L.T("Compacto (filas)"));
        _style.Items.Add(L.T("Tarjetas (número grande y pastillas)"));
        _style.SelectedIndex = cfg.WidgetStyle == "cards" ? 1 : 0;

        Ui.Chrome(_w, new StackPanel
        {
            Margin = new Thickness(20, 12, 20, 18),
            Children =
            {
                Section(L.T("LECTURA"), 0), read,
                Section(L.T("HARDWARE")), hw,
                Section(L.T("SENSORES")), _hidden, _virtualNics,
                Section(L.T("WIDGET")), Ui.Label(L.T("Estilo")), _style,
                Section(L.T("PERMISOS")), AccessRow(),
                Ui.Buttons(_w, L.T("Guardar"), Validate),
            },
        });
    }

    /// <summary>Whether the helper is started elevated through the scheduled task, and a button to change it.</summary>
    UIElement AccessRow()
    {
        bool on = SensorHub.TaskInstalled();
        var text = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap, Foreground = Ui.Res("FgDim"), FontSize = 12.5, Margin = new Thickness(0, 0, 0, 8),
            Text = on
                ? L.T("Activado: la tarea «MiWidgets Sensores» inicia el lector como administrador, sin preguntar.")
                : L.T("Sin administrador: no se leen la CPU, la placa base ni los ventiladores."),
        };
        var button = new Button { Content = on ? L.T("Quitar permisos de administrador") : L.T("Activar todos los sensores…"), HorizontalAlignment = HorizontalAlignment.Left };
        if (!on) button.Background = Ui.Res("Accent");
        button.Click += (_, _) =>
        {
            if (on)
            {
                if (!Ui.Confirm(_w, L.T("Se borrará la tarea «MiWidgets Sensores» (Windows pedirá permiso) y el lector seguirá sin administrador."),
                        L.T("Permisos"), L.T("Quitar")))
                    return;
                if (!SensorHub.DisableFullAccess(out var error) && error != null) Ui.Warn(_w, L.F("No se pudo quitar:\n{0}", error));
            }
            else MonitorWindow.AskFullAccess(_w);
            bool now = SensorHub.TaskInstalled();
            if (now == on) return;
            on = now;
            text.Text = on
                ? L.T("Activado: la tarea «MiWidgets Sensores» inicia el lector como administrador, sin preguntar.")
                : L.T("Sin administrador: no se leen la CPU, la placa base ni los ventiladores.");
            button.Content = on ? L.T("Quitar permisos de administrador") : L.T("Activar todos los sensores…");
            button.Background = on ? Ui.Res("ButtonBg") : Ui.Res("Accent");
        };
        return new StackPanel { Children = { text, button } };
    }

    static TextBlock Section(string text, double top = 18) => new()
    {
        Text = text, FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = Ui.Res("FgDim"),
        Margin = new Thickness(0, top, 0, 8),
    };

    bool Validate()
    {
        var driver = Drivers[Math.Max(0, _driver.SelectedIndex)].value;
        DriverChanged = !string.Equals(driver, _cfg.Driver, StringComparison.OrdinalIgnoreCase);
        FiltersChanged = _hidden.IsChecked == true != _cfg.ShowHidden || _virtualNics.IsChecked == true != _cfg.ShowVirtualNics;

        _cfg.IntervalMs = Intervals[Math.Max(0, _interval.SelectedIndex)].ms;
        _cfg.Driver = driver;
        foreach (var (box, set) in _hardware) set(box.IsChecked == true);
        _cfg.ShowHidden = _hidden.IsChecked == true;
        _cfg.ShowVirtualNics = _virtualNics.IsChecked == true;
        _cfg.WidgetStyle = _style.SelectedIndex == 1 ? "cards" : "compact";
        return true;
    }

    public bool? ShowDialog() => _w.ShowDialog();

    /// <summary>For --preview.</summary>
    internal Window Window => _w;
}
