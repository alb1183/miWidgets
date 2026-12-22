using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MiWidgets.Sounds;

namespace MiWidgets;

/// <summary>
/// Soundboard buttons on the desktop: the favourites (star in the soundboard) or one folder.
/// Click plays, the one playing glows gold; the header has "Parar todo" and "Abrir Soundboard".
/// </summary>
sealed class SoundboardWidget : Widget
{
    public static readonly WidgetKind Kind = new("soundboard", "Soundboard",
        L.T("Tus sonidos favoritos (o una carpeta) a un clic, sin abrir la ventana."), "\uE8D6", 300, () => new SoundboardWidget());

    const double Gap = 6;
    readonly Dictionary<Sound, Border> _buttons = new();
    readonly Dictionary<string, ImageSource?> _images = new(StringComparer.OrdinalIgnoreCase);
    bool _subscribed;

    /// <summary>"" = favourites, otherwise a folder name.</summary>
    string Source => Get("folder", "");
    int Columns => Math.Clamp(Get("columns", 3), 1, 6);

    void Subscribe()
    {
        if (_subscribed) return;
        _subscribed = true;
        Soundboard.Audio.PlayingChanged += OnPlaying;
        Soundboard.Changed += Rebuild;
    }

    public override UIElement Build()
    {
        Subscribe();
        _buttons.Clear();

        var folder = Source == "" ? null : Soundboard.FolderNamed(Source);
        var sounds = folder != null
            ? folder.Sounds.OrderBy(s => s.Row).ThenBy(s => s.Col).ToList()
            : Soundboard.Favorites();

        var (header, _, _) = Header(folder?.Name.ToUpperInvariant() ?? L.T("FAVORITOS"), sounds.Count.ToString());
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, -4, -6, 0) };
        var stop = IconButton("\uE71A", L.T("Parar todo"));
        stop.Click += (_, _) => Soundboard.StopAll();
        var open = IconButton("\uE8A7", L.T("Abrir Soundboard"));
        open.Click += (_, _) => Soundboard.Open();
        buttons.Children.Add(stop);
        buttons.Children.Add(open);
        DockPanel.SetDock(buttons, Dock.Right);
        header.Children.Insert(0, buttons);
        header.LastChildFill = true;
        header.Margin = new Thickness(0, 0, 0, 8);

        if (sounds.Count == 0)
        {
            var empty = T(13.5, "NightSecondary");
            empty.TextWrapping = TextWrapping.Wrap;
            empty.TextTrimming = TextTrimming.None;
            empty.Margin = new Thickness(0, 4, 0, 2);
            empty.Text = folder != null
                ? L.T("Esta carpeta está vacía.")
                : Source != ""
                    ? L.F("La carpeta «{0}» ya no existe. Elige otra con el clic derecho.", Source)
                    : L.T("Abre el Soundboard y marca sonidos con «Añadir a favoritos» (clic derecho) para tenerlos aquí.");
            return new StackPanel { Children = { header, empty } };
        }

        var grid = new UniformGrid { Columns = Columns, Margin = new Thickness(-Gap / 2) };
        foreach (var s in sounds) grid.Children.Add(Button(s));
        return new StackPanel { Children = { header, grid } };
    }

    Button IconButton(string glyph, string tip) => new()
    {
        Content = glyph, ToolTip = tip, Style = (Style)Application.Current.FindResource("GhostButton"),
        Foreground = R("NightMuted"), FontSize = 14, Width = 30, Height = 30,
    };

    /// <summary>A pill-like button: the sound's picture (or a colour from its name), the name on top.</summary>
    Border Button(Sound s)
    {
        double height = Columns >= 4 ? 52 : 60;
        var content = new Grid();
        var img = LoadImage(s.ImagePath);
        if (img != null)
        {
            content.Children.Add(new Border { CornerRadius = new CornerRadius(7), Background = new ImageBrush(img) { Stretch = Stretch.UniformToFill } });
            var shade = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            shade.GradientStops.Add(new GradientStop(Color.FromArgb(0x10, 0, 0, 0), 0));
            shade.GradientStops.Add(new GradientStop(Color.FromArgb(0xD0, 0, 0, 0), 1));
            content.Children.Add(new Border { CornerRadius = new CornerRadius(7), Background = shade });
        }
        else
        {
            var (c1, c2) = NameColors(s.Name);
            content.Children.Add(new Border { CornerRadius = new CornerRadius(7), Background = new LinearGradientBrush(c1, c2, 45) });
        }
        var name = new TextBlock
        {
            Text = s.Name, FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White,
            TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis,
            MaxHeight = 32, Margin = new Thickness(6, 0, 6, 0),
            VerticalAlignment = img != null ? VerticalAlignment.Bottom : VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        if (img != null) name.Margin = new Thickness(5, 0, 5, 5);
        content.Children.Add(name);
        if (!File.Exists(s.AudioPath))
            content.Children.Add(new TextBlock
            {
                Text = "\uE7BA", FontFamily = Ui.Icons, FontSize = 11, Margin = new Thickness(5),
                Foreground = new SolidColorBrush(Color.FromRgb(0xF0, 0xA0, 0x40)), ToolTip = L.T("No se encuentra el archivo de audio"),
                HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
            });

        var b = new Border
        {
            Height = height, Margin = new Thickness(Gap / 2), CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1.5), Cursor = Cursors.Hand, Child = content, ToolTip = s.Name,
            RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = new ScaleTransform(),
        };
        // play on click (pressing again restarts); the card does not start a drag from a button
        b.MouseLeftButtonDown += (_, e) => e.Handled = true;
        b.MouseLeftButtonUp += (_, e) => { e.Handled = true; Soundboard.Play(s); };
        b.MouseEnter += (_, _) => Paint(b, s);
        b.MouseLeave += (_, _) => Paint(b, s);

        var menu = new ContextMenu();
        menu.Items.Add(new MenuItem());
        menu.Opened += (_, _) =>
        {
            // the sound's own items, then the card's menu
            menu.Items.Clear();
            menu.Items.Add(Menus.Item(L.T("Reproducir"), "\uE768", () => Soundboard.Play(s)));
            menu.Items.Add(Menus.Item(L.T("Detener"), "\uE71A", () => Soundboard.Audio.Stop(s)));
            menu.Items.Add(Menus.Item(s.Favorite ? L.T("Quitar de favoritos") : L.T("Añadir a favoritos"), s.Favorite ? "\uE8D9" : "\uE734",
                () => Soundboard.SetFavorite(s, !s.Favorite)));
            menu.Items.Add(new Separator());
            Host?.FillMenu(menu, clear: false);
        };
        b.ContextMenu = menu;

        _buttons[s] = b;
        Paint(b, s);
        return b;
    }

    void Paint(Border b, Sound s)
    {
        bool playing = Soundboard.Audio.IsPlaying(s);
        bool hover = b.IsMouseOver;
        b.BorderBrush = playing ? R("NightGold") : hover ? new SolidColorBrush(Color.FromArgb(0x70, 0xFF, 0xFF, 0xFF)) : Brushes.Transparent;
        b.Effect = playing
            ? new System.Windows.Media.Effects.DropShadowEffect { Color = Col("NightGold"), BlurRadius = 14, ShadowDepth = 0, Opacity = 0.8 }
            : null;
        if (b.RenderTransform is ScaleTransform st) st.ScaleX = st.ScaleY = hover ? 1.04 : 1;
        Panel.SetZIndex(b, hover || playing ? 1 : 0);
    }

    void OnPlaying(Sound s)
    {
        if (_buttons.TryGetValue(s, out var b)) Paint(b, s);
    }

    public override void FillMenu(ContextMenu menu)
    {
        menu.Items.Add(Menus.Item(L.T("Parar todo"), "\uE71A", Soundboard.StopAll));
        menu.Items.Add(Menus.Item(L.T("Abrir Soundboard"), "\uE8D6", Soundboard.Open));
        menu.Items.Add(new Separator());
        menu.Items.Add(Menus.Check(L.T("Mostrar favoritos"), Source == "", () => { Set("folder", ""); Rebuild(); }));
        foreach (var f in Soundboard.Config.Folders)
        {
            var name = f.Name;
            menu.Items.Add(Menus.Check(L.F("Carpeta: {0}", name), Source == name, () => { Set("folder", name); Rebuild(); }));
        }
        menu.Items.Add(new Separator());
        foreach (var n in new[] { 2, 3, 4 })
            menu.Items.Add(Menus.Check(L.F("{0} columnas", n), Columns == n, () => { Set("columns", n); Rebuild(); }));
    }

    ImageSource? LoadImage(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        if (_images.TryGetValue(path, out var cached)) return cached;
        ImageSource? img = null;
        try
        {
            if (File.Exists(path))
            {
                var bi = new BitmapImage();
                bi.BeginInit();
                bi.UriSource = new Uri(path);
                bi.CacheOption = BitmapCacheOption.OnLoad;
                bi.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                bi.DecodePixelWidth = 160;
                bi.EndInit();
                bi.Freeze();
                img = bi;
            }
        }
        catch { }
        _images[path] = img;
        return img;
    }

    /// <summary>Same colours as the soundboard's text-only tiles, a bit darker for the Noche card.</summary>
    static (Color, Color) NameColors(string name)
    {
        int h = 0;
        foreach (var ch in name) h = h * 31 + ch;
        double hue = (h & 0x7fffffff) % 360;
        return (Hsl(hue, 0.30, 0.27), Hsl((hue + 25) % 360, 0.36, 0.19));
    }

    static Color Hsl(double h, double s, double l)
    {
        double c = (1 - Math.Abs(2 * l - 1)) * s, x = c * (1 - Math.Abs(h / 60 % 2 - 1)), m = l - c / 2;
        var (r, g, b) = h < 60 ? (c, x, 0d) : h < 120 ? (x, c, 0d) : h < 180 ? (0d, c, x)
                      : h < 240 ? (0d, x, c) : h < 300 ? (x, 0d, c) : (c, 0d, x);
        return Color.FromRgb((byte)((r + m) * 255), (byte)((g + m) * 255), (byte)((b + m) * 255));
    }

    public override void Dispose()
    {
        if (!_subscribed) return;
        Soundboard.Audio.PlayingChanged -= OnPlaying;
        Soundboard.Changed -= Rebuild;
    }
}
