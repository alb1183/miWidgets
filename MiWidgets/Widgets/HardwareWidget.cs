using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using MiWidgets.Monitor;

namespace MiWidgets;

/// <summary>
/// MiMonitor's desktop widget: the sensors starred in the monitor, in two styles.
/// Compact: a header per piece of hardware and a row per sensor (loads get a thin bar).
/// Cards: the first sensor as MiAgenda's big number with its sparkline, the rest as coloured pills.
/// </summary>
sealed class HardwareWidget : Widget
{
    public static readonly WidgetKind Kind = new("hardware", L.T("Sensores"),
        L.T("Temperaturas, cargas y ventiladores del PC. Elige los sensores con la estrella en el monitor."), "\uE9D9", 290,
        () => new HardwareWidget()) { Single = true };

    static Color Card => Themes.Current["NightCard"];
    static Color Text => Themes.Current["NightText"];
    static Color White => Themes.Current["NightBright"];
    readonly List<Action> _cleanup = new();
    bool _subscribed;

    static MonitorConfig Cfg => SensorHub.Config;
    bool Compact => Cfg.WidgetStyle != "cards";

    void Subscribe()
    {
        if (_subscribed) return;
        _subscribed = true;
        SensorHub.WidgetChanged += Rebuild;
        SensorHub.StatusChanged += OnStatus;
        SensorHub.Start();
    }

    /// <summary>Rebuild only while there is nothing to show (the message changes); the rows update themselves.</summary>
    void OnStatus()
    {
        if (SensorHub.Shown().Count == 0) Rebuild();
    }

    public override UIElement Build()
    {
        Subscribe();
        foreach (var c in _cleanup) c();
        _cleanup.Clear();

        var sensors = SensorHub.Shown();
        var body = new StackPanel();
        if (sensors.Count == 0) Empty(body);
        else if (Compact) BuildCompact(body, sensors);
        else BuildCards(body, sensors);
        return body;
    }

    void Empty(StackPanel body)
    {
        var (header, _, _) = Header(SensorHub.Connected ? L.T("SENSORES") : L.T("DETECTANDO…"));
        body.Children.Add(header);
        var text = T(13.5, "NightSecondary");
        text.TextWrapping = TextWrapping.Wrap;
        text.TextTrimming = TextTrimming.None;
        text.Margin = new Thickness(0, 6, 0, 2);
        text.Text = SensorHub.Problem
                    ?? (SensorHub.HasData ? L.T("Abre el monitor y marca sensores con la estrella para verlos aquí.") : L.T("Leyendo los sensores…"));
        body.Children.Add(text);
    }

    public override void FillMenu(ContextMenu menu)
    {
        menu.Items.Add(Menus.Item(L.T("Abrir el monitor"), "\uE9D9", SensorHub.OpenWindow));
        menu.Items.Add(Menus.Item(Compact ? L.T("Estilo tarjetas") : L.T("Estilo compacto"), Compact ? "\uEB41" : "\uE8FD", () =>
        {
            Cfg.WidgetStyle = Compact ? "cards" : "compact";
            SensorHub.Save();
            Rebuild();
        }));
        if (SensorHub.Connected && !SensorHub.Elevated)
            menu.Items.Add(Menus.Item(L.T("Activar todos los sensores…"), "\uE7EF", () => MonitorWindow.AskFullAccess(Host!)));
    }

    // ================= compact =================

    const double BarWidth = 64;

    void BuildCompact(StackPanel body, List<SensorView> sensors)
    {
        bool first = true;
        foreach (var group in sensors.GroupBy(s => s.Root))
        {
            var icon = new TextBlock
            {
                Text = Format.HardwareIcon(group.Key.Type), FontFamily = Ui.Icons, FontSize = 13,
                Foreground = R("NightGold"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 1, 8, 0),
            };
            var name = T(13.5, "NightText", "TextFont", FontWeights.SemiBold);
            name.Text = group.Key.ShortName;
            name.VerticalAlignment = VerticalAlignment.Center;
            var head = new DockPanel { Margin = new Thickness(0, first ? 0 : 9, 0, 3), Children = { icon, name } };
            DockPanel.SetDock(icon, Dock.Left);
            body.Children.Add(head);
            first = false;

            var list = group.ToList();
            foreach (var s in list)
            {
                // two "GPU Core" (temperature and load) read as "Temperatura" and "Carga", like the gadget's rows
                bool twin = list.Count(o => o.Name == s.Name) > 1;
                body.Children.Add(Row(s, twin ? Format.TypeSingular(s.Type) : null));
            }
        }
    }

    static Binding Bind(SensorView s, string path) => new(path) { Source = s, Mode = BindingMode.OneWay };

    UIElement Row(SensorView s, string? label)
    {
        var name = T(12.5, "NightSecondary");
        if (label != null) name.Text = label;
        else name.SetBinding(TextBlock.TextProperty, Bind(s, nameof(SensorView.Name)));
        name.VerticalAlignment = VerticalAlignment.Center;
        name.ToolTip = $"{s.Name} · {Format.TypeSingular(s.Type)}";

        var value = new TextBlock
        {
            FontSize = 12.5, Foreground = R("NightText"), FontFamily = F("TextFont"),
            VerticalAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Right, MinWidth = 58,
            Margin = new Thickness(10, 0, 0, 0),
        };
        System.Windows.Documents.Typography.SetNumeralAlignment(value, FontNumeralAlignment.Tabular);
        value.SetBinding(TextBlock.TextProperty, Bind(s, nameof(SensorView.ValueText)));

        var grid = new Grid { Height = 21 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.Children.Add(name);

        Border? fill = null;
        if (s.Type is SensorType.Load or SensorType.Control or SensorType.Level)
        {
            fill = new Border { CornerRadius = new CornerRadius(2), Background = s.Brush, HorizontalAlignment = HorizontalAlignment.Left, Width = 0 };
            var track = new Border
            {
                Width = BarWidth, Height = 5, CornerRadius = new CornerRadius(2.5), Background = R("NightHairline"),
                VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 1, 0, 0), Child = fill,
            };
            Grid.SetColumn(track, 1);
            grid.Children.Add(track);
        }
        Grid.SetColumn(value, 2);
        grid.Children.Add(value);

        var hot = new SolidColorBrush(Format.Hot);
        void Paint()
        {
            bool isHot = s.IsHot;
            value.Foreground = isHot ? hot : R("NightText");
            if (fill != null)
            {
                fill.Width = Math.Clamp(s.Value ?? 0, 0, 100) / 100 * BarWidth;
                fill.Background = isHot ? hot : s.Brush;
            }
        }
        Paint();
        s.Updated += Paint;
        _cleanup.Add(() => s.Updated -= Paint);

        grid.Background = Brushes.Transparent; // the whole row takes the right click
        grid.ContextMenu = SensorMenu(s);
        return grid;
    }

    ContextMenu SensorMenu(SensorView s)
    {
        var menu = new ContextMenu();
        menu.Items.Add(new MenuItem());
        menu.Opened += (_, _) =>
        {
            menu.Items.Clear();
            if (!SensorHub.IsFeatured(s)) menu.Items.Add(Menus.Item(L.T("Mostrar en grande"), "\uE8A7", () => SensorHub.Feature(s)));
            menu.Items.Add(Menus.Item(L.T("Quitar del widget"), "\uE711", () => SensorHub.RemoveFromWidget(s)));
            menu.Items.Add(new Separator());
            Host?.FillMenu(menu, clear: false);
        };
        return menu;
    }

    // ================= cards =================

    void BuildCards(StackPanel body, List<SensorView> sensors)
    {
        var featured = sensors[0];
        var (header, _, chip) = Header(featured.Name.ToUpperInvariant(), "");
        chip.SetBinding(TextBlock.TextProperty, new Binding(nameof(SensorView.MaxText))
        {
            Source = featured, Mode = BindingMode.OneWay, StringFormat = L.T("máx {0}"),
        });
        body.Children.Add(header);

        // big number (the "24" of MiAgenda) with the sparkline to its right
        var big = new Grid { Margin = new Thickness(0, 2, 0, 0) };
        big.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        big.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var number = Bright(new TextBlock { FontSize = 44, FontFamily = F("DisplayLight") });
        var unit = new TextBlock
        {
            FontSize = 18, FontFamily = F("Display"), Foreground = R("NightSecondary"),
            Margin = new Thickness(6, 0, 0, 9), VerticalAlignment = VerticalAlignment.Bottom,
        };
        void PaintBig()
        {
            var (n, u) = Format.Split(featured.Type, featured.Value);
            number.Text = n;
            unit.Text = u;
            Bright(number, featured.IsHot);
        }
        PaintBig();
        featured.Updated += PaintBig;
        _cleanup.Add(() => featured.Updated -= PaintBig);
        var numberRow = new StackPanel { Orientation = Orientation.Horizontal, Children = { number, unit } };
        var spark = Sparkline.For(featured);
        spark.Height = 40;
        spark.Margin = new Thickness(18, 10, 0, 8);
        Grid.SetColumn(spark, 1);
        big.Children.Add(numberRow);
        big.Children.Add(spark);
        body.Children.Add(big);

        var sub = T(16, "NightSecondary", "Display");
        sub.Text = featured.HardwareName;
        sub.Margin = new Thickness(0, -6, 0, 0);
        body.Children.Add(sub);

        // pills, grouped by hardware like events by day
        foreach (var group in sensors.Skip(1).GroupBy(s => s.Root))
        {
            var section = T(11, "NightSecondary", "SmallFont", FontWeights.SemiBold);
            section.Text = group.Key.ShortName.ToUpperInvariant();
            section.Margin = new Thickness(0, 16, 0, 7);
            body.Children.Add(section);
            foreach (var s in group) body.Children.Add(Pill(s));
        }
    }

    /// <summary>A 44 px event pill: tinted background, a colour bar, title and a second line; the value on the right.</summary>
    UIElement Pill(SensorView s)
    {
        var colour = s.Color;
        var bg = new SolidColorBrush(Format.Mix(colour, Card, 0.20));
        var hotBg = new SolidColorBrush(Format.Mix(Format.Hot, Card, 0.30));
        var titleBrush = new SolidColorBrush(Format.Mix(colour, White, 0.35));
        var lineBrush = new SolidColorBrush(Format.Mix(colour, Text, 0.25));

        var bar = new Border
        {
            Width = 3, CornerRadius = new CornerRadius(1.5), Background = new SolidColorBrush(colour),
            Margin = new Thickness(6, 7, 0, 7), HorizontalAlignment = HorizontalAlignment.Left,
        };

        var title = new TextBlock { FontSize = 14, Foreground = titleBrush, FontFamily = F("TextFont"), FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
        title.SetBinding(TextBlock.TextProperty, Bind(s, nameof(SensorView.Name)));
        var line2 = new TextBlock { FontSize = 12, Foreground = lineBrush, FontFamily = F("TextFont"), TextTrimming = TextTrimming.CharacterEllipsis };
        line2.SetBinding(TextBlock.TextProperty, new Binding(nameof(SensorView.MaxText))
        {
            Source = s, Mode = BindingMode.OneWay, StringFormat = L.F("{0} · máx {1}", Format.TypeSingular(s.Type), "{0}"),
        });
        var texts = new StackPanel { Margin = new Thickness(16, 4, 8, 0), Children = { title, line2 } };

        var value = new TextBlock
        {
            FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = titleBrush, FontFamily = F("TextFont"),
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0),
        };
        value.SetBinding(TextBlock.TextProperty, Bind(s, nameof(SensorView.ValueText)));
        var dot = new System.Windows.Shapes.Ellipse
        {
            Width = 8, Height = 8, Fill = R("NightRed"), Margin = new Thickness(0, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center,
        };
        var right = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Children = { dot, value } };

        var col = new Grid();
        col.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        col.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(right, 1);
        col.Children.Add(texts);
        col.Children.Add(right);

        var pill = new Border
        {
            Height = 44, CornerRadius = new CornerRadius(6), Background = bg, Margin = new Thickness(0, 0, 0, 6),
            ClipToBounds = true, Child = new Grid { Children = { bar, col } },
        };

        void Paint()
        {
            bool hot = s.IsHot;
            dot.Visibility = hot ? Visibility.Visible : Visibility.Collapsed;
            value.Foreground = hot ? R("NightRed") : titleBrush;
            pill.Background = hot ? hotBg : bg;
        }
        Paint();
        s.Updated += Paint;
        _cleanup.Add(() => s.Updated -= Paint);
        pill.ContextMenu = SensorMenu(s);
        return pill;
    }

    public override void Dispose()
    {
        foreach (var c in _cleanup) c();
        _cleanup.Clear();
        if (!_subscribed) return;
        SensorHub.WidgetChanged -= Rebuild;
        SensorHub.StatusChanged -= OnStatus;
    }
}
