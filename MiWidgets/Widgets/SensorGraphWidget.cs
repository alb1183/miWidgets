using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using MiWidgets.Monitor;

namespace MiWidgets;

/// <summary>
/// The history of up to four sensors (temperatures, loads…) over the last 5 to 60 minutes, as lines
/// in gold, coral, lavender and teal. Sensors of the same kind share a scale. Several can be on the desktop.
/// </summary>
sealed class SensorGraphWidget : Widget
{
    public static readonly WidgetKind Kind = new("sensorgraph", L.T("Gráfica de sensores"),
        L.T("Cómo han ido la temperatura o la carga de la CPU y la GPU en los últimos minutos."), "\uE9D2", 310,
        () => new SensorGraphWidget())
    {
        Resizable = true, Height = 220, MinWidth = 220, MinHeight = 160,
    };

    public const int MaxSensors = 4;
    /// <summary>Line colours of the theme (Noche: gold, coral, lavender, teal).</summary>
    static Color[] Palette => Themes.Current.Series;
    static readonly int[] Spans = [5, 15, 30, 60];

    bool _subscribed;
    Action? _paint;

    int Minutes => Get("minutes", 15);

    /// <summary>Chosen sensor ids; empty: the CPU and GPU temperatures of the sensor widget.</summary>
    List<string> Chosen
    {
        get => Get("sensors", "").Split('|', StringSplitOptions.RemoveEmptyEntries).ToList();
        set => Set("sensors", string.Join('|', value));
    }

    List<SensorView> Sensors()
    {
        var chosen = Chosen;
        if (chosen.Count > 0)
            return chosen.Select(id => SensorHub.Sensors.GetValueOrDefault(id)).OfType<SensorView>().Take(MaxSensors).ToList();
        var shown = SensorHub.Shown();
        var temps = shown.Where(s => s.Type == SensorType.Temperature).Take(2).ToList();
        return temps.Count > 0 ? temps : shown.Take(2).ToList();
    }

    void Subscribe()
    {
        if (_subscribed) return;
        _subscribed = true;
        SensorHub.StructureChanged += Rebuild;
        SensorHub.WidgetChanged += OnWidgetChanged;
        SensorHub.StatusChanged += OnStatus;
        SensorHub.Updated += OnUpdated;
        SensorHub.Start();
    }

    void OnUpdated() => _paint?.Invoke();
    void OnWidgetChanged() { if (Chosen.Count == 0) Rebuild(); }
    void OnStatus() { if (Sensors().Count == 0) Rebuild(); }

    public override UIElement Build()
    {
        Subscribe();
        _paint = null;
        var sensors = Sensors();
        string label = sensors.Count == 1 ? sensors[0].Name.ToUpperInvariant() : L.T("GRÁFICA");
        var (header, _, _) = Header(label, Minutes + " min");
        header.Margin = new Thickness(0, 0, 0, 4);
        DockPanel.SetDock(header, Dock.Top);
        var root = new DockPanel { Children = { header } };

        if (sensors.Count == 0)
        {
            var text = T(13.5, "NightSecondary");
            text.TextWrapping = TextWrapping.Wrap;
            text.TextTrimming = TextTrimming.None;
            text.Margin = new Thickness(0, 6, 0, 2);
            text.Text = SensorHub.Problem
                        ?? (SensorHub.HasData ? L.T("Clic derecho → Elegir sensores… para ver su historial.") : L.T("Leyendo los sensores…"));
            root.Children.Add(text);
            return root;
        }

        // legend: a row per sensor with its colour, name and current value
        var legend = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
        DockPanel.SetDock(legend, Dock.Top);
        var values = new List<TextBlock>();
        bool sameHardware = sensors.Select(s => s.Root).Distinct().Count() == 1;
        for (int i = 0; i < sensors.Count; i++)
        {
            var s = sensors[i];
            var dot = new Ellipse
            {
                Width = 8, Height = 8, Fill = new SolidColorBrush(Palette[i]),
                VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(1, 1, 9, 0),
            };
            var name = T(12.5, "NightSecondary");
            name.Text = sameHardware || sensors.Count == 1 ? s.Name : $"{s.Root.ShortName} · {s.Name}";
            name.ToolTip = $"{s.HardwareName} · {s.Name} · {Format.TypeSingular(s.Type)}";
            name.VerticalAlignment = VerticalAlignment.Center;
            var value = T(12.5, "NightText");
            value.Margin = new Thickness(10, 0, 0, 0);
            value.VerticalAlignment = VerticalAlignment.Center;
            Typography.SetNumeralAlignment(value, FontNumeralAlignment.Tabular);
            values.Add(value);
            var row = new DockPanel { Height = 20, Children = { dot, value, name } };
            DockPanel.SetDock(dot, Dock.Left);
            DockPanel.SetDock(value, Dock.Right);
            legend.Children.Add(row);
        }
        if (sensors.Count == 1) legend.Visibility = Visibility.Collapsed;
        root.Children.Add(legend);

        // time axis under the chart
        var axis = new DockPanel { Margin = new Thickness(0, 3, 0, 0) };
        var from = T(10.5, "NightMuted", "SmallFont");
        from.Text = L.F("hace {0} min", Minutes);
        var to = T(10.5, "NightMuted", "SmallFont");
        to.Text = L.T("ahora");
        DockPanel.SetDock(to, Dock.Right);
        axis.Children.Add(to);
        axis.Children.Add(from);
        DockPanel.SetDock(axis, Dock.Bottom);
        root.Children.Add(axis);

        // one sensor: its value big, the line below
        TextBlock? big = null, unit = null;
        if (sensors.Count == 1)
        {
            big = Bright(new TextBlock { FontSize = 40, FontFamily = F("DisplayLight") });
            unit = new TextBlock
            {
                FontSize = 17, FontFamily = F("Display"), Foreground = R("NightSecondary"),
                Margin = new Thickness(6, 0, 0, 8), VerticalAlignment = VerticalAlignment.Bottom,
            };
            var bigRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, -4, 0, 4), Children = { big, unit } };
            DockPanel.SetDock(bigRow, Dock.Top);
            root.Children.Insert(1, bigRow);
        }

        var first = sensors[0];
        var chart = new Chart
        {
            GapX = 6, MinHeight = 50,
            Label = v => { var (n, u) = Format.Split(first.Type, (float)v); return u.Length > 0 ? $"{n} {u}" : n; },
        };
        root.Children.Add(chart);

        _paint = () =>
        {
            long now = DateTime.UtcNow.Ticks / SensorView.BucketTicks;
            long from0 = now - Minutes * 12;
            chart.XMin = from0;
            chart.XMax = now;
            chart.Series.Clear();
            for (int i = 0; i < sensors.Count; i++)
            {
                var s = sensors[i];
                var (floor, ceiling, span) = Scale(s);
                chart.Series.Add(new ChartSeries
                {
                    Color = Palette[i], Group = s.Type.ToString(), Floor = floor, Ceiling = ceiling, MinSpan = span,
                    Fill = sensors.Count <= 2,
                    Points = s.LongHistory(from0).Select(p => ((double)p.Bucket, (double)p.Value)).ToList(),
                });
                values[i].Text = s.ValueText;
                values[i].Foreground = s.IsHot ? R("NightRed") : R("NightText");
            }
            chart.Refresh();
            if (big != null)
            {
                var (n, u) = Format.Split(first.Type, first.Value);
                big.Text = n;
                unit!.Text = u;
                Bright(big, first.IsHot);
            }
        };
        _paint();
        return root;
    }

    static (double? Floor, double? Ceiling, double MinSpan) Scale(SensorView s) => s.Type switch
    {
        SensorType.Load or SensorType.Control or SensorType.Level or SensorType.Humidity => (0, 100, 10),
        SensorType.Temperature => (null, null, 10),
        SensorType.Fan => (0, null, 500),
        SensorType.Voltage => (null, null, 0.1),
        SensorType.Throughput or SensorType.Power => (0, null, Math.Max(1, Math.Abs(s.Value ?? 1) * 0.2)),
        _ => (null, null, Math.Max(1e-3, Math.Abs(s.Value ?? 1) * 0.1)),
    };

    public override void FillMenu(ContextMenu menu)
    {
        menu.Items.Add(Menus.Item(L.T("Elegir sensores…"), "\uE9D9", Pick));
        foreach (var m in Spans)
            menu.Items.Add(Menus.Check(L.F("Últimos {0} minutos", m), Minutes == m, () => { Set("minutes", m); Rebuild(); }));
        menu.Items.Add(new Separator());
        menu.Items.Add(Menus.Item(L.T("Abrir el monitor"), "\uE7F4", SensorHub.OpenWindow));
    }

    /// <summary>A dark dialog with every sensor by hardware; up to four can be ticked.</summary>
    void Pick()
    {
        if (SensorHub.Hardware.Count == 0)
        {
            Ui.Alert(Host, L.T("Todavía no hay sensores: espera a que el lector termine de arrancar."), L.T("Gráfica de sensores"));
            return;
        }
        var current = Sensors().Select(s => s.Id).ToList();
        var w = Ui.Dialog(Host, L.T("Sensores de la gráfica"), 440);
        var boxes = new List<(CheckBox Box, string Id)>();
        var list = new StackPanel { Margin = new Thickness(0, 0, 8, 0) };
        void Limit()
        {
            int n = boxes.Count(b => b.Box.IsChecked == true);
            foreach (var (box, _) in boxes) box.IsEnabled = box.IsChecked == true || n < MaxSensors;
        }
        foreach (var hw in SensorHub.Hardware)
        {
            var title = new TextBlock
            {
                Text = hw.ShortName, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, list.Children.Count == 0 ? 0 : 14, 0, 6),
            };
            list.Children.Add(title);
            foreach (var s in hw.Sensors)
            {
                var box = new CheckBox
                {
                    Content = $"{s.Name}  ·  {Format.TypeSingular(s.Type)}", IsChecked = current.Contains(s.Id),
                    Margin = new Thickness(0, 2, 0, 2),
                };
                box.Checked += (_, _) => Limit();
                box.Unchecked += (_, _) => Limit();
                boxes.Add((box, s.Id));
                list.Children.Add(box);
            }
        }
        Limit();
        var scroll = new ScrollViewer { Content = list, MaxHeight = 440, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Ui.Chrome(w, new StackPanel
        {
            Margin = new Thickness(20, 16, 20, 18),
            Children = { Ui.Label(L.F("Marca hasta {0}. Los del mismo tipo comparten escala.", MaxSensors)), scroll, Ui.Buttons(w, L.T("Aceptar")) },
        });
        if (w.ShowDialog() != true) return;
        // keep the order they had, new ones at the end
        var ticked = boxes.Where(b => b.Box.IsChecked == true).Select(b => b.Id).ToList();
        var order = current.Where(ticked.Contains).Concat(ticked.Where(id => !current.Contains(id))).ToList();
        Chosen = order;
        Rebuild();
    }

    public override void Dispose()
    {
        _paint = null;
        if (!_subscribed) return;
        SensorHub.StructureChanged -= Rebuild;
        SensorHub.WidgetChanged -= OnWidgetChanged;
        SensorHub.StatusChanged -= OnStatus;
        SensorHub.Updated -= OnUpdated;
    }
}
