using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MiWidgets;

sealed class NavItem(string id, string name, string icon) : INotifyPropertyChanged
{
    public string Id { get; } = id;
    public string Name { get; } = name;
    public string Icon { get; } = icon;
    string _badge = "";
    public string Badge
    {
        get => _badge;
        set { _badge = value; PropertyChanged?.Invoke(this, new(nameof(Badge))); }
    }
    public event PropertyChangedEventHandler? PropertyChanged;
}

/// <summary>Main window: the widget gallery, the tools (coming next) and the settings.</summary>
public partial class MainWindow : Window
{
    readonly AppConfig _cfg;
    readonly WidgetManager _widgets;
    readonly NavItem _navWidgets = new("gallery", "Widgets", "\uF0E2");
    readonly NavItem _navTools = new("tools", L.T("Herramientas"), "\uE90F");
    readonly NavItem _navThemes = new("themes", L.T("Temas"), "\uE790");
    readonly NavItem _navSettings = new("settings", L.T("Ajustes"), "\uE713");
    /// <summary>Theme shown in the big example on the Temas page; null: the current one.</summary>
    string? _themeShown;

    internal MainWindow(AppConfig cfg, WidgetManager widgets)
    {
        InitializeComponent();
        Ui.Polish(this);
        _cfg = cfg;
        _widgets = widgets;
        Logo.Source = IconFrame(48);
        Version.Text = "MiWidgets " + (typeof(App).Assembly.GetName().Version?.ToString(2) ?? "");
        RestorePlacement();

        Nav.ItemsSource = new[] { _navWidgets, _navTools, _navThemes, _navSettings };
        _widgets.Changed += () =>
        {
            RefreshHeader();
            if (CurrentPage == "gallery") ShowPage("gallery", keepScroll: true);
        };
        Themes.Changed += () => ShowPage(CurrentPage, keepScroll: true);
        RefreshHeader();
        Select(_cfg.LastPage);
    }

    static BitmapSource IconFrame(int size)
    {
        var decoder = new IconBitmapDecoder(new Uri("pack://application:,,,/app.ico"), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        return decoder.Frames.OrderBy(f => Math.Abs(f.PixelWidth - size)).First();
    }

    string CurrentPage => (Nav.SelectedItem as NavItem)?.Id ?? "gallery";

    void Select(string page)
    {
        var item = ((NavItem[])Nav.ItemsSource).FirstOrDefault(n => n.Id == page) ?? _navWidgets;
        if (Nav.SelectedItem == item) ShowPage(item.Id);
        else Nav.SelectedItem = item;
    }

    void Nav_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Nav.SelectedItem is not NavItem item) return;
        _cfg.LastPage = item.Id;
        ShowPage(item.Id);
    }

    void RefreshHeader()
    {
        _navWidgets.Badge = _widgets.States.Count > 0 ? _widgets.States.Count.ToString() : "";
        bool hidden = _widgets.Hidden;
        HideIcon.Text = hidden ? "\uE7B3" : "\uED1A";
        HideText.Text = hidden ? L.T("Mostrar widgets") : L.T("Ocultar widgets");
        HideButton.IsEnabled = _widgets.States.Count > 0 || hidden;
    }

    void HideWidgets_Click(object sender, RoutedEventArgs e) => _widgets.Hidden = !_widgets.Hidden;

    // ================= pages =================

    void ShowPage(string id, bool keepScroll = false)
    {
        double offset = PageScroll.VerticalOffset;
        Page.Children.Clear();
        switch (id)
        {
            case "tools": BuildTools(); break;
            case "themes": BuildThemes(); break;
            case "settings": BuildSettings(); break;
            default: BuildGallery(); break;
        }
        if (keepScroll) PageScroll.ScrollToVerticalOffset(offset);
        else PageScroll.ScrollToTop();
    }

    void SetTitle(string title, string subtitle)
    {
        PageTitle.Text = title;
        PageSubtitle.Text = subtitle;
    }

    static TextBlock Section(string text, double top = 6) => new()
    {
        Text = text, Foreground = Ui.Res("FgDim"), FontSize = 11, FontWeight = FontWeights.SemiBold,
        Margin = new Thickness(2, top, 0, 10),
    };

    static TextBlock Glyph(string glyph, double size, Brush brush) => new()
    {
        Text = glyph, FontFamily = Ui.Icons, FontSize = size, Foreground = brush,
        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
    };

    /// <summary>The widget's icon on a little "Noche" card, gold like MiAgenda's accent.</summary>
    Border Badge(string glyph, double size = 44, bool gold = true) => new()
    {
        Width = size, Height = size, CornerRadius = new CornerRadius(10), HorizontalAlignment = HorizontalAlignment.Left,
        Background = new SolidColorBrush((Color)FindResource("NightCardColor")),
        BorderBrush = Ui.Res("NightHairline"), BorderThickness = new Thickness(1),
        Child = Glyph(glyph, size * 0.42, gold ? Ui.Res("NightGold") : Ui.Res("FgDim")),
    };

    Button IconButton(string glyph, string tip, Action click, bool danger = false)
    {
        var b = new Button { Content = glyph, ToolTip = tip, Style = (Style)FindResource("GhostButton"), Width = 32, Height = 32, FontSize = 14 };
        if (danger) b.MouseEnter += (_, _) => b.Foreground = Ui.Res("Danger");
        if (danger) b.MouseLeave += (_, _) => b.Foreground = Ui.Res("FgDim");
        b.Click += (_, _) => click();
        return b;
    }

    // ---- widgets ----

    void BuildGallery()
    {
        SetTitle("Widgets", L.T("Añade widgets al escritorio. Arrástralos para moverlos; con el clic derecho tienes sus opciones."));

        Page.Children.Add(Section(L.T("GALERÍA")));
        var wrap = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        foreach (var kind in Catalog.All) wrap.Children.Add(KindTile(kind));
        Page.Children.Add(wrap);

        Page.Children.Add(Section(L.T("EN EL ESCRITORIO"), 18));
        if (_widgets.States.Count == 0)
        {
            Page.Children.Add(new TextBlock
            {
                Text = L.T("Todavía no hay ningún widget. Pulsa «Añadir» en uno de la galería."),
                Foreground = Ui.Res("FgDim"), Margin = new Thickness(2, 0, 0, 0),
            });
            return;
        }
        var list = new StackPanel();
        foreach (var state in _widgets.States) list.Children.Add(PlacedRow(state));
        Page.Children.Add(list);
    }

    UIElement KindTile(WidgetKind kind)
    {
        int count = _widgets.CountOf(kind);
        var name = new TextBlock { Text = kind.Name, FontSize = 15, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 12, 0, 3) };
        var desc = new TextBlock
        {
            Text = kind.Description, Foreground = Ui.Res("FgDim"), TextWrapping = TextWrapping.Wrap, FontSize = 12.5,
            LineHeight = 18, Height = 38,
        };

        var add = new Button { Background = Ui.Res("Accent"), IsEnabled = _widgets.CanAdd(kind) };
        add.Content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Children =
            {
                Glyph("\uE710", 11, Ui.Res("Fg")),
                new TextBlock { Text = L.T("Añadir"), Margin = new Thickness(7, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center },
            },
        };
        add.Click += (_, _) => _widgets.Add(kind);
        var placed = new TextBlock
        {
            Text = count == 0 ? "" : L.N(count, "{0} en el escritorio", "{0} en el escritorio"),
            Foreground = Ui.Res("FgDim"), FontSize = 12, VerticalAlignment = VerticalAlignment.Center,
        };
        var footer = new DockPanel { Margin = new Thickness(0, 12, 0, 0), LastChildFill = false };
        DockPanel.SetDock(add, Dock.Right);
        footer.Children.Add(add);
        footer.Children.Add(placed);

        return new Border
        {
            Style = (Style)FindResource("TileCard"), Width = 250, Margin = new Thickness(0, 0, 14, 14),
            Child = new StackPanel { Children = { Badge(kind.Icon), name, desc, footer } },
        };
    }

    UIElement PlacedRow(WidgetState state)
    {
        var kind = Catalog.Find(state.Kind);
        var details = new List<string>();
        if (state.Settings["title"] is { } t) details.Add(t.ToString());
        if (state.Topmost) details.Add(L.T("fijado encima"));
        if (kind == null) details.Add(L.T("no disponible en esta versión"));

        var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
        texts.Children.Add(new TextBlock { Text = kind?.Name ?? state.Kind, FontSize = 14 });
        if (details.Count > 0)
            texts.Children.Add(new TextBlock { Text = string.Join(" · ", details), Foreground = Ui.Res("FgDim"), FontSize = 12 });

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        if (kind != null)
        {
            buttons.Children.Add(IconButton("\uE7B3", L.T("Mostrar dónde está"), () => _widgets.Locate(state)));
            buttons.Children.Add(IconButton(state.Topmost ? "\uE77A" : "\uE718", state.Topmost ? L.T("Dejar de fijar encima") : L.T("Fijar encima"),
                () => _widgets.SetTopmost(state, !state.Topmost)));
        }
        buttons.Children.Add(IconButton("\uE74D", L.T("Quitar del escritorio"), () => _widgets.Remove(state, ask: true), danger: true));

        var row = new DockPanel();
        DockPanel.SetDock(buttons, Dock.Right);
        row.Children.Add(buttons);
        var badge = Badge(kind?.Icon ?? "\uE9CE", 36, kind != null);
        row.Children.Add(badge);
        row.Children.Add(texts);
        return new Border
        {
            Style = (Style)FindResource("TileCard"), Padding = new Thickness(10, 8, 8, 8), Margin = new Thickness(0, 0, 0, 8),
            MaxWidth = 780, HorizontalAlignment = HorizontalAlignment.Stretch, Child = row,
        };
    }

    // ---- tools ----

    void BuildTools()
    {
        SetTitle(L.T("Herramientas"), L.T("Utilidades que se abren en su propia ventana."));
        var wrap = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        wrap.Children.Add(ToolTile("\uE8D6", "Soundboard", L.T("Botonera de sonidos por carpetas, con salida al dispositivo que elijas. Sus favoritos van al widget «Soundboard»."),
            Sounds.Soundboard.Open));
        wrap.Children.Add(ToolTile("\uE9D9", L.T("Monitor de hardware"), L.T("Temperaturas, cargas, relojes y ventiladores. Los sensores con estrella van al widget «Sensores»."),
            Monitor.SensorHub.OpenWindow));
        Page.Children.Add(wrap);
    }

    /// <summary>A tool: <paramref name="open"/> null means not there yet ("Próximamente").</summary>
    UIElement ToolTile(string icon, string name, string description, Action? open)
    {
        FrameworkElement chip;
        if (open == null)
            chip = new Border
            {
                CornerRadius = new CornerRadius(10), Background = Ui.Res("Tile"), Padding = new Thickness(9, 2, 9, 3),
                HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 12, 0, 0),
                Child = new TextBlock { Text = L.T("Próximamente"), FontSize = 11.5, Foreground = Ui.Res("FgDim") },
            };
        else
        {
            var b = new Button
            {
                Background = Ui.Res("Accent"), HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0),
                Content = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Children =
                    {
                        Glyph("\uE8A7", 11, Ui.Res("Fg")),
                        new TextBlock { Text = L.T("Abrir"), Margin = new Thickness(7, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center },
                    },
                },
            };
            b.Click += (_, _) => open();
            chip = b;
        }
        return new Border
        {
            Style = (Style)FindResource("TileCard"), Width = 250, Margin = new Thickness(0, 0, 14, 14),
            Child = new StackPanel
            {
                Children =
                {
                    Badge(icon, 44, gold: open != null),
                    new TextBlock { Text = name, FontSize = 15, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 12, 0, 3) },
                    new TextBlock { Text = description, Foreground = Ui.Res("FgDim"), TextWrapping = TextWrapping.Wrap, FontSize = 12.5, LineHeight = 18 },
                    chip,
                },
            },
        };
    }

    // ---- settings ----

    void BuildSettings()
    {
        SetTitle(L.T("Ajustes"), "");
        var panel = new StackPanel { MaxWidth = 560, HorizontalAlignment = HorizontalAlignment.Left, MinWidth = 420 };

        panel.Children.Add(Section(L.T("IDIOMA")));
        panel.Children.Add(LanguagePicker());

        panel.Children.Add(Section(L.T("INICIO"), 22));
        var autostart = Toggle(L.T("Iniciar con Windows"), SafeAutostart(), on =>
        {
            try { Autostart.Enabled = on; }
            catch (Exception ex) { Ui.Warn(this, L.T("No se ha podido cambiar el inicio con Windows.") + "\n" + ex.Message); }
            return SafeAutostart();
        });
        if (!Autostart.Available)
        {
            autostart.IsEnabled = false;
            autostart.ToolTip = L.T("Solo desde MiWidgets.exe");
        }
        panel.Children.Add(autostart);
        panel.Children.Add(Toggle(L.T("Iniciar minimizado en la bandeja"), _cfg.StartMinimized, on => { _cfg.StartMinimized = on; App.SaveConfig(); return on; }));
        panel.Children.Add(Toggle(L.T("Al cerrar la ventana, dejar MiWidgets en la bandeja"), _cfg.CloseToTray, on => { _cfg.CloseToTray = on; App.SaveConfig(); return on; }));

        panel.Children.Add(Section("WIDGETS", 18));
        panel.Children.Add(Toggle(L.T("Bloquear la posición de los widgets"), _cfg.LockWidgets, on => { _widgets.Locked = on; return on; }));

        var value = new TextBlock { Foreground = Ui.Res("FgDim"), Width = 44, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
        var slider = new Slider { Minimum = 50, Maximum = 100, Value = Math.Round(_cfg.WidgetOpacity * 100), SmallChange = 1, LargeChange = 5, IsSnapToTickEnabled = true, TickFrequency = 1, VerticalAlignment = VerticalAlignment.Center };
        value.Text = string.Format(L.Culture, L.T("{0:0} %"), slider.Value);
        slider.ValueChanged += (_, _) =>
        {
            value.Text = string.Format(L.Culture, L.T("{0:0} %"), slider.Value);
            _cfg.WidgetOpacity = slider.Value / 100;
            _widgets.ApplyOpacity();
        };
        slider.LostMouseCapture += (_, _) => App.SaveConfig();
        slider.KeyUp += (_, _) => App.SaveConfig();
        var opacity = new DockPanel { Margin = new Thickness(0, 8, 0, 0) };
        var label = new TextBlock { Text = L.T("Opacidad"), Width = 160, VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(label, Dock.Left);
        DockPanel.SetDock(value, Dock.Right);
        opacity.Children.Add(label);
        opacity.Children.Add(value);
        opacity.Children.Add(slider);
        panel.Children.Add(opacity);

        panel.Children.Add(Section(L.T("DATOS"), 22));
        var folder = new Button { HorizontalAlignment = HorizontalAlignment.Left };
        folder.Content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Children = { Glyph("\uE838", 13, Ui.Res("Fg")), new TextBlock { Text = L.T("Abrir la carpeta de datos"), Margin = new Thickness(8, 0, 0, 0) } },
        };
        folder.Click += (_, _) =>
        {
            System.IO.Directory.CreateDirectory(AppConfig.Dir);
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{AppConfig.Dir}\"") { UseShellExecute = true });
        };
        panel.Children.Add(folder);
        panel.Children.Add(new TextBlock
        {
            Text = AppConfig.Dir, Foreground = Ui.Res("FgDim"), FontSize = 12, Margin = new Thickness(2, 8, 0, 0),
            TextTrimming = TextTrimming.CharacterEllipsis,
        });

        Page.Children.Add(panel);
    }

    /// <summary>Language selector: "Automático" follows Windows; a change applies after restarting.</summary>
    FrameworkElement LanguagePicker()
    {
        var options = new List<(string Id, string Name)>
        {
            ("", L.F("Automático (idioma de Windows: {0})", L.NativeName(L.SystemLang))),
        };
        options.AddRange(L.Supported.Select(id => (id, L.NativeName(id))));
        var combo = new ComboBox
        {
            ItemsSource = options.Select(o => o.Name).ToList(), MinWidth = 260, VerticalAlignment = VerticalAlignment.Center,
            SelectedIndex = Math.Max(0, options.FindIndex(o => o.Id == (_cfg.Language ?? ""))),
        };
        var restart = new Button { Margin = new Thickness(10, 0, 0, 0), Visibility = Visibility.Collapsed, VerticalAlignment = VerticalAlignment.Center };
        restart.Content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Children = { Glyph("\uE72C", 12, Ui.Res("Fg")), new TextBlock { Text = L.T("Reiniciar ahora"), Margin = new Thickness(8, 0, 0, 0) } },
        };
        restart.Click += (_, _) => App.Restart();
        var hint = new TextBlock
        {
            Text = L.T("El cambio de idioma se aplica al reiniciar MiWidgets."), Foreground = Ui.Res("FgDim"), FontSize = 12,
            Margin = new Thickness(2, 8, 0, 0), TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed,
        };
        combo.SelectionChanged += (_, _) =>
        {
            if (combo.SelectedIndex < 0) return;
            _cfg.Language = options[combo.SelectedIndex].Id;
            App.SaveConfig();
            var effective = string.IsNullOrEmpty(_cfg.Language) ? L.SystemLang : _cfg.Language;
            var show = effective != L.Lang ? Visibility.Visible : Visibility.Collapsed;
            restart.Visibility = hint.Visibility = show;
        };
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0), Children = { combo, restart } };
        return new StackPanel { Children = { row, hint } };
    }

    // ---- themes ----

    void BuildThemes()
    {
        SetTitle(L.T("Temas"), L.T("Pulsa un tema para ver cómo queda y «Aplicar» para usarlo en las ventanas y los widgets. Doble clic lo aplica directamente."));
        var shown = Themes.Find(_themeShown ?? Themes.Current.Id);

        var grid = new Grid { MaxWidth = 1100, HorizontalAlignment = HorizontalAlignment.Left };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 360 });

        var list = new StackPanel { Margin = new Thickness(0, 0, 22, 0) };
        string? group = null;
        foreach (var t in Themes.All)
        {
            if (t.Group != group)
            {
                list.Children.Add(Section(t.Group, group == null ? 6 : 18));
                group = t.Group;
            }
            list.Children.Add(ThemeRow(t, t == shown));
        }
        grid.Children.Add(list);

        // the example: name, description, apply, then a window and the widgets in that theme
        bool current = shown == Themes.Current;
        var apply = new Button { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, IsEnabled = !current };
        if (!current) apply.Background = Ui.Res("Accent");
        apply.Content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Children =
            {
                Glyph(current ? "\uE73E" : "\uE790", 12, Ui.Res("Fg")),
                new TextBlock { Text = current ? L.T("Es el tema actual") : L.T("Aplicar este tema"), Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center },
            },
        };
        apply.Click += (_, _) => ApplyTheme(shown);
        var head = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
        DockPanel.SetDock(apply, Dock.Right);
        head.Children.Add(apply);
        head.Children.Add(new StackPanel
        {
            Children =
            {
                new TextBlock { Text = shown.Name, FontSize = 18, FontWeight = FontWeights.SemiBold, FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI") },
                new TextBlock { Text = shown.Description, Foreground = Ui.Res("FgDim"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 12, 0) },
            },
        });

        var right = new StackPanel { Margin = new Thickness(0, 6, 0, 0) };
        right.Children.Add(head);
        right.Children.Add(Section("WIDGETS", 0));
        right.Children.Add(new Viewbox { Stretch = Stretch.Uniform, StretchDirection = StretchDirection.Both, MaxWidth = 860, HorizontalAlignment = HorizontalAlignment.Left, Child = ThemePreview.Desktop(shown) });
        right.Children.Add(Section(L.T("VENTANAS"), 18));
        right.Children.Add(new Viewbox { Stretch = Stretch.Uniform, StretchDirection = StretchDirection.Both, MaxWidth = 860, HorizontalAlignment = HorizontalAlignment.Left, Child = ThemePreview.Window(shown) });
        Grid.SetColumn(right, 1);
        grid.Children.Add(right);
        Page.Children.Add(grid);
    }

    void ApplyTheme(ThemeDef t)
    {
        _themeShown = null;
        if (Themes.Current == t) return;
        _cfg.Theme = t.Id;
        App.SaveConfig();
        Themes.Apply(t.Id); // repaints this page too
    }

    /// <summary>A row of the theme list: a tiny card in the theme's colours, its name and a tick if it is in use.</summary>
    FrameworkElement ThemeRow(ThemeDef t, bool shown)
    {
        Brush B(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }
        bool current = Themes.Current == t;

        var dots = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(6, 0, 0, 6) };
        foreach (var c in new[] { t["NightGold"], t["NightRed"], t["Accent"] })
            dots.Children.Add(new Border { Width = 7, Height = 7, CornerRadius = new CornerRadius(3.5), Margin = new Thickness(0, 0, 3, 0), Background = B(c) });
        var swatch = new Border
        {
            Width = 46, Height = 34, CornerRadius = new CornerRadius(Math.Min(t.Corner, 8)),
            Background = B(t["NightCard"]), BorderBrush = B(t["NightBorder"]), BorderThickness = new Thickness(Math.Min(t.BorderWidth, 1.5)),
            Child = new Grid
            {
                Children =
                {
                    new TextBlock { Text = "Aa", FontSize = 12, Foreground = B(t["NightBright"]), Margin = new Thickness(6, 3, 0, 0),
                                    FontFamily = new FontFamily(t.Display ?? "Segoe UI Variable Display, Segoe UI") },
                    dots,
                },
            },
        };
        if (t.Glow is { } g)
            swatch.Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = g, BlurRadius = 8, ShadowDepth = 0, Opacity = 0.6 };

        var name = new TextBlock { Text = t.Name, FontSize = 13.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
        var check = Glyph("\uE73E", 12, Ui.Res("Accent"));
        check.ToolTip = L.T("Tema actual");
        check.Visibility = current ? Visibility.Visible : Visibility.Collapsed;
        check.Margin = new Thickness(6, 0, 4, 0);
        var row = new DockPanel();
        DockPanel.SetDock(check, Dock.Right);
        row.Children.Add(check);
        row.Children.Add(swatch);
        row.Children.Add(name);

        var outer = new Border
        {
            Padding = new Thickness(8, 6, 8, 6), Margin = new Thickness(0, 0, 0, 4), CornerRadius = new CornerRadius(8),
            Background = shown ? Ui.Res("Selected") : Brushes.Transparent, Cursor = System.Windows.Input.Cursors.Hand,
            ToolTip = t.Description, Child = row,
        };
        outer.MouseEnter += (_, _) => { if (!shown) outer.Background = Ui.Res("Hover"); };
        outer.MouseLeave += (_, _) => { if (!shown) outer.Background = Brushes.Transparent; };
        outer.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ClickCount == 2) { ApplyTheme(t); return; }
            if (shown) return;
            _themeShown = t.Id;
            ShowPage("themes", keepScroll: true);
        };
        return outer;
    }
    static bool SafeAutostart()
    {
        try { return Autostart.Enabled; } catch { return false; }
    }

    static CheckBox Toggle(string text, bool on, Func<bool, bool> changed)
    {
        var box = new CheckBox { Content = text, IsChecked = on, FontSize = 13.5, Margin = new Thickness(0, 6, 0, 6) };
        bool busy = false;
        void Handler(object s, RoutedEventArgs e)
        {
            if (busy) return;
            busy = true;
            box.IsChecked = changed(box.IsChecked == true);
            busy = false;
        }
        box.Checked += Handler;
        box.Unchecked += Handler;
        return box;
    }

    // ================= window =================

    public void ShowAndActivate(string? page = null)
    {
        if (page != null) Select(page);
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
    }

    void RestorePlacement()
    {
        var w = _cfg.Window;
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

    public void RememberPlacement()
    {
        if (!IsLoaded) return;
        var r = WindowState == WindowState.Normal ? new Rect(Left, Top, Width, Height) : RestoreBounds;
        _cfg.Window = new WindowPlacement
        {
            X = r.Left, Y = r.Top, Width = r.Width, Height = r.Height,
            Maximized = WindowState == WindowState.Maximized,
        };
    }

    void Window_Closing(object? sender, CancelEventArgs e)
    {
        RememberPlacement();
        App.SaveConfig();
        if (App.Exiting) return;
        e.Cancel = true;
        if (_cfg.CloseToTray) Hide();
        else App.Quit();
    }

    void Window_StateChanged(object? sender, EventArgs e)
    {
        // a maximized custom-chrome window overhangs the screen by the resize border
        Root.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
        MaxButton.Content = WindowState == WindowState.Maximized ? "\uE923" : "\uE922";
    }

    void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    void Maximize_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    void Close_Click(object sender, RoutedEventArgs e) => Close();
}
