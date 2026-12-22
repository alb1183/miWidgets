using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace MiWidgets.Monitor;

/// <summary>The hardware monitor tool: MiMonitor's main window, fed by <see cref="SensorHub"/>.</summary>
public partial class MonitorWindow : Window
{
    bool _rebuilding;
    string? _shownHardware;
    readonly Action _structure, _status, _widget;

    static MonitorConfig Cfg => SensorHub.Config;

    public MonitorWindow()
    {
        InitializeComponent();
        Ui.Polish(this);
        RestorePlacement();

        _structure = RefreshHardware;
        _status = RefreshStatus;
        _widget = () => { RefreshWidgetButton(); RefreshStars(); };
        Action theme = () => { RefreshHardware(); RefreshStatus(); RefreshWidgetButton(); };
        Themes.Changed += theme;
        Closed += (_, _) => Themes.Changed -= theme;
        SensorHub.StructureChanged += _structure;
        SensorHub.StatusChanged += _status;
        SensorHub.Updated += _status;
        SensorHub.WidgetChanged += _widget;
        App.WidgetsChanged += _widget;
        Closed += (_, _) =>
        {
            SensorHub.StructureChanged -= _structure;
            SensorHub.StatusChanged -= _status;
            SensorHub.Updated -= _status;
            SensorHub.WidgetChanged -= _widget;
            App.WidgetsChanged -= _widget;
        };

        RefreshHardware();
        RefreshStatus();
        RefreshWidgetButton();
        SensorHub.Start();
    }

    HardwareView? Current => HardwareList.SelectedItem as HardwareView;

    // ================= window placement =================

    void RestorePlacement()
    {
        var w = Cfg.Window;
        if (w.Width > 300) Width = w.Width;
        if (w.Height > 200) Height = w.Height;
        if (!double.IsNaN(w.X) && !double.IsNaN(w.Y) &&
            w.X > SystemParameters.VirtualScreenLeft - 50 && w.Y > SystemParameters.VirtualScreenTop - 50 &&
            w.X < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 100 &&
            w.Y < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 100)
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = w.X; Top = w.Y;
        }
        else WindowStartupLocation = WindowStartupLocation.CenterScreen;
        if (w.Maximized) WindowState = WindowState.Maximized;
    }

    void Window_Closing(object? sender, CancelEventArgs e)
    {
        var r = WindowState == WindowState.Normal ? new Rect(Left, Top, Width, Height) : RestoreBounds;
        Cfg.Window = new WindowPlacement
        {
            X = r.Left, Y = r.Top, Width = r.Width, Height = r.Height,
            Maximized = WindowState == WindowState.Maximized,
        };
        SensorHub.Save();
    }

    // ================= custom title bar =================

    void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    void Maximize_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    void Close_Click(object sender, RoutedEventArgs e) => Close();

    void Window_StateChanged(object? sender, EventArgs e)
    {
        bool max = WindowState == WindowState.Maximized;
        // a maximized custom-chrome window overhangs the screen by the resize border
        Root.Margin = max ? new Thickness(7) : new Thickness(0);
        MaxButton.Content = max ? "\uE923" : "\uE922";
    }

    // ================= toolbar =================

    void Widget_Click(object sender, RoutedEventArgs e) => App.EnsureWidget(HardwareWidget.Kind, locate: true);

    void RefreshWidgetButton()
    {
        bool placed = App.HasWidget(HardwareWidget.Kind);
        WidgetButtonText.Text = placed ? L.T("Ver widget") : L.T("Añadir widget");
        WidgetButton.Background = placed ? Ui.Res("ButtonBg") : Ui.Res("Accent");
        int n = SensorHub.WidgetIds.Count;
        WidgetHint.Text = n == 0
            ? L.T("Marca un sensor con la estrella para verlo en el widget.")
            : L.N(n, "{0} sensor en el widget. El primero se muestra en grande.", "{0} sensores en el widget. El primero se muestra en grande.");
    }

    void ResetMinMax_Click(object sender, RoutedEventArgs e) => SensorHub.ResetMinMax();

    void Settings_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new MonitorSettings(this);
        if (dlg.ShowDialog() != true) return;
        SensorHub.Save();
        SensorHub.SendConfig();
        if (dlg.FiltersChanged) SensorHub.Rebuild();
        SensorHub.NotifyWidget();
        if (dlg.DriverChanged) SensorHub.RestartHelper();
    }

    /// <summary>The chip offers full sensor access when the helper runs without elevation.</summary>
    void StatusChip_Click(object sender, MouseButtonEventArgs e)
    {
        if (!SensorHub.Connected || SensorHub.Elevated) return;
        AskFullAccess(this);
    }

    internal static void AskFullAccess(Window owner)
    {
        if (!Ui.Confirm(owner,
                L.T("Para leer la CPU, la placa base y los ventiladores, el lector de sensores necesita permisos de administrador.\n\nWindows lo preguntará una vez y se creará la tarea programada «MiWidgets Sensores», que lo inicia con esos permisos sin volver a preguntar. Se puede quitar en Ajustes del monitor."),
                L.T("Activar todos los sensores"), L.T("Activar"), danger: false))
            return;
        if (!SensorHub.EnableFullAccess(out var error) && error != null)
            Ui.Warn(owner, L.F("No se pudo activar:\n{0}", error));
    }

    void RefreshStatus()
    {
        var warn = new SolidColorBrush(Color.FromRgb(0xF0, 0xA0, 0x40));
        StatusChip.Cursor = null;
        StatusChip.ToolTip = null;
        if (!SensorHub.Connected)
        {
            StatusIcon.Text = SensorHub.Problem != null ? "\uE7BA" : "\uE9D9";
            StatusIcon.Foreground = StatusText.Foreground = SensorHub.Problem != null ? warn : Ui.Res("FgDim");
            StatusText.Text = SensorHub.Problem ?? L.T("Iniciando el lector de sensores…");
        }
        else if (!SensorHub.Elevated)
        {
            StatusIcon.Text = "\uE7BA";
            StatusIcon.Foreground = StatusText.Foreground = warn;
            StatusText.Text = L.T("Sin administrador: faltan sensores · Activar");
            StatusChip.Cursor = Cursors.Hand;
            StatusChip.ToolTip = L.T("Pulsa para leer también la CPU, la placa base y los ventiladores");
        }
        else if (!SensorHub.DriverOk)
        {
            StatusIcon.Text = "\uE7BA";
            StatusIcon.Foreground = StatusText.Foreground = warn;
            StatusText.Text = L.T("PawnIO no está instalado: faltan sensores de CPU y placa base");
        }
        else
        {
            StatusIcon.Text = "\uE9D9";
            StatusIcon.Foreground = StatusText.Foreground = Ui.Res("FgDim");
            StatusText.Text = L.F("{0} · {1} sensores · cada {2:0.#} s", SensorHub.DriverName, SensorHub.Sensors.Count, Cfg.IntervalMs / 1000.0);
        }
    }

    // ================= hardware list =================

    void RefreshHardware()
    {
        _rebuilding = true;
        var keep = Current?.Id ?? Cfg.LastHardware;
        HardwareList.ItemsSource = null;
        HardwareList.ItemsSource = SensorHub.Hardware;
        HardwareList.SelectedItem = SensorHub.Hardware.FirstOrDefault(h => h.Id == keep) ?? SensorHub.Hardware.FirstOrDefault();
        _rebuilding = false;
        _shownHardware = null; // sensors may have changed under the same hardware
        ShowBoard();
    }

    void HardwareList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_rebuilding) return;
        if (Current != null) Cfg.LastHardware = Current.Id;
        ShowBoard();
        BoardScroll.ScrollToTop();
    }

    /// <summary>For --preview.</summary>
    internal void SelectHardware(int index) => HardwareList.SelectedIndex = index;

    // ================= board =================

    readonly Dictionary<SensorView, Button> _stars = new();

    void ShowBoard()
    {
        var hw = Current;
        if (hw == null)
        {
            Board.Children.Clear();
            _stars.Clear();
            BoardTitle.Text = SensorHub.Connected ? L.T("No se ha encontrado hardware") : L.T("Detectando hardware…");
            BoardSubtitle.Text = "";
            return;
        }
        if (_shownHardware == hw.Id) return;
        _shownHardware = hw.Id;

        Board.Children.Clear();
        _stars.Clear();
        BoardTitle.Text = hw.Name;
        BoardSubtitle.Text = L.N(hw.Count, "{0} sensor", "{0} sensores");

        // sub-hardware (a Super I/O chip under the mainboard) gets its own set of sections
        foreach (var part in hw.Sensors.GroupBy(s => s.HardwareName))
        {
            if (part.Key != hw.Name)
                Board.Children.Add(new TextBlock
                {
                    Text = part.Key, FontSize = 16, FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 22, 0, 0), FontFamily = (FontFamily)FindResource("Display"),
                });

            foreach (var type in Format.Order)
            {
                var sensors = part.Where(s => s.Type == type).OrderBy(s => s.Index).ToList();
                if (sensors.Count == 0) continue;
                Board.Children.Add(SectionHeader(type, sensors.Count));
                var wrap = new WrapPanel();
                foreach (var s in sensors) wrap.Children.Add(Tile(s));
                Board.Children.Add(wrap);
            }
        }
    }

    UIElement SectionHeader(SensorType type, int count) => new StackPanel
    {
        Orientation = Orientation.Horizontal,
        Margin = new Thickness(2, 18, 0, 8),
        Children =
        {
            new TextBlock
            {
                Text = Format.TypeIcon(type), FontFamily = Ui.Icons, FontSize = 12, VerticalAlignment = VerticalAlignment.Center,
                Foreground = new SolidColorBrush(Format.TypeColor(type)), Margin = new Thickness(0, 0, 8, 0),
            },
            new TextBlock
            {
                Text = Format.TypeName(type).ToUpperInvariant(), FontSize = 11, FontWeight = FontWeights.SemiBold,
                Foreground = Ui.Res("FgDim"), VerticalAlignment = VerticalAlignment.Center,
            },
            new TextBlock
            {
                Text = count.ToString(), FontSize = 11, Foreground = Ui.Res("FgDim"), Opacity = 0.6,
                Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
            },
        },
    };

    static Binding Bind(SensorView s, string path) => new(path) { Source = s, Mode = BindingMode.OneWay };

    Border Tile(SensorView s)
    {
        var name = new TextBlock
        {
            FontSize = 12.5, Foreground = Ui.Res("FgDim"), TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center,
        };
        name.SetBinding(TextBlock.TextProperty, Bind(s, nameof(SensorView.Name)));

        var star = new Button { Style = (Style)FindResource("GhostButton"), Width = 24, Height = 24, Margin = new Thickness(4, -4, -6, 0) };
        star.Click += (_, _) => SensorHub.Toggle(s);
        _stars[s] = star;
        PaintStar(s, star);

        var value = new TextBlock { FontSize = 22, FontWeight = FontWeights.SemiBold, FontFamily = (FontFamily)FindResource("Display") };
        value.SetBinding(TextBlock.TextProperty, Bind(s, nameof(SensorView.ValueText)));
        var hot = new Style(typeof(TextBlock));
        var trigger = new DataTrigger { Binding = Bind(s, nameof(SensorView.IsHot)), Value = true };
        trigger.Setters.Add(new Setter(TextBlock.ForegroundProperty, new SolidColorBrush(Format.Hot)));
        hot.Triggers.Add(trigger);
        value.Style = hot;

        var minmax = new TextBlock { FontSize = 11, Foreground = Ui.Res("FgDim"), TextTrimming = TextTrimming.CharacterEllipsis };
        var mm = new MultiBinding { StringFormat = L.T("mín {0}  ·  máx {1}"), Mode = BindingMode.OneWay };
        mm.Bindings.Add(Bind(s, nameof(SensorView.MinText)));
        mm.Bindings.Add(Bind(s, nameof(SensorView.MaxText)));
        minmax.SetBinding(TextBlock.TextProperty, mm);

        var spark = Sparkline.For(s);
        spark.Margin = new Thickness(-12, 6, -12, 0);
        spark.LineOpacity = 0.9;

        var top = new DockPanel();
        DockPanel.SetDock(star, Dock.Right);
        top.Children.Add(star);
        top.Children.Add(name);

        var grid = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition { Height = GridLength.Auto }, new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto }, new RowDefinition { Height = new GridLength(1, GridUnitType.Star) },
            },
        };
        Grid.SetRow(value, 1);
        Grid.SetRow(minmax, 2);
        Grid.SetRow(spark, 3);
        grid.Children.Add(top);
        grid.Children.Add(value);
        grid.Children.Add(minmax);
        grid.Children.Add(spark);

        var tile = new Border
        {
            Width = 232, Height = 124, Margin = new Thickness(0, 0, 10, 10), CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12, 10, 12, 0), Background = Ui.Res("Tile"), Child = grid, ClipToBounds = true,
            ToolTip = $"{s.HardwareName}\n{s.OriginalName}\n{s.Id}",
        };
        ToolTipService.SetInitialShowDelay(tile, 900);
        tile.MouseEnter += (_, _) => tile.Background = Ui.Res("TileHover");
        tile.MouseLeave += (_, _) => tile.Background = Ui.Res("Tile");
        tile.MouseLeftButtonDown += (_, e) => { if (e.ClickCount == 2) SensorHub.Toggle(s); };
        tile.ContextMenu = TileMenu(s);
        return tile;
    }

    ContextMenu TileMenu(SensorView s)
    {
        var menu = new ContextMenu();
        menu.Opened += (_, _) =>
        {
            menu.Items.Clear();
            bool on = SensorHub.OnWidget(s);
            menu.Items.Add(Menus.Item(on ? L.T("Quitar del widget") : L.T("Añadir al widget"), on ? "\uE735" : "\uE734", () => SensorHub.Toggle(s)));
            if (!SensorHub.IsFeatured(s))
                menu.Items.Add(Menus.Item(L.T("Mostrar en grande en el widget"), "\uE8A7", () => SensorHub.Feature(s)));
            menu.Items.Add(new Separator());
            menu.Items.Add(Menus.Item(L.T("Renombrar…"), "\uE8AC", () => Rename(s)));
            if (s.CustomName != null)
                menu.Items.Add(Menus.Item(L.T("Volver al nombre original"), "\uE72C", () => SensorHub.SetName(s, null)));
        };
        menu.Items.Add(new MenuItem()); // WPF only opens a menu that has items
        return menu;
    }

    void Rename(SensorView s)
    {
        var name = PromptWindow.Ask(this, L.T("Renombrar sensor"), L.F("Nombre (original: {0})", s.OriginalName), s.Name);
        if (name == null) return;
        SensorHub.SetName(s, string.IsNullOrWhiteSpace(name) || name.Trim() == s.OriginalName ? null : name.Trim());
    }

    void PaintStar(SensorView s, Button star)
    {
        bool on = SensorHub.OnWidget(s);
        star.Content = on ? "\uE735" : "\uE734";
        star.Foreground = on ? Ui.Res("NightGold") : Ui.Res("FgDim");
        star.ToolTip = on ? L.T("Quitar del widget") : L.T("Añadir al widget");
        star.Opacity = on ? 1 : 0.55;
    }

    void RefreshStars()
    {
        foreach (var (s, star) in _stars) PaintStar(s, star);
    }
}
