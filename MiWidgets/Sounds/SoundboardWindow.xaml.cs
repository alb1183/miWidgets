using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MiWidgets.Sounds;

/// <summary>The soundboard tool (the standalone Soundboard's main window, L:\Claude\soundboard).</summary>
public partial class SoundboardWindow : Window
{
    static string DefaultDeviceLabel => L.T("Predeterminado del sistema");
    const string DragFormat = "MiWidgets.Sounds.Sound";

    public static readonly string[] AudioExts = { ".mp3", ".ogg", ".wav", ".flac", ".m4a", ".aac", ".wma" };
    public static readonly string[] ImageExts = { ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".ico", ".tif", ".tiff" };

    readonly SoundboardConfig _cfg;
    readonly AudioEngine _audio;
    readonly Dictionary<string, ImageSource?> _images = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<Sound, Border> _tiles = new();
    bool _loading = true;

    Point? _dragStart;
    Border? _pressedTile;

    Folder? Current => FolderList.SelectedItem as Folder;

    public SoundboardWindow()
    {
        InitializeComponent();
        Ui.Polish(this);
        _cfg = Soundboard.Config;
        _audio = Soundboard.Audio;

        RestorePlacement();

        _audio.PlayingChanged += OnPlayingChanged;
        Closed += (_, _) => _audio.PlayingChanged -= OnPlayingChanged;
        // favourites toggled from a widget
        Soundboard.Changed += OnBoardChanged;
        Closed += (_, _) => Soundboard.Changed -= OnBoardChanged;
        Themes.Changed += BuildBoard;
        Closed += (_, _) => Themes.Changed -= BuildBoard;

        MasterSlider.Value = _cfg.MasterVolume;
        MasterLabel.Text = _cfg.MasterVolume + "%";
        FillDevices();
        RefreshFolders(_cfg.Folders.FirstOrDefault(f => f.Name == _cfg.LastFolder) ?? _cfg.Folders.FirstOrDefault());
        _loading = false;
    }

    void OnPlayingChanged(Sound s)
    {
        if (_tiles.TryGetValue(s, out var b)) PaintTile(b, s);
    }

    bool _saving;

    void OnBoardChanged()
    {
        if (!_saving) BuildBoard();
    }

    /// <summary>Saves and tells the mini widgets (they show favourites and folders).</summary>
    void Save()
    {
        try { if (!App.PreviewMode) _cfg.Save(); }
        catch (Exception ex) { Ui.Warn(this, L.F("No se pudo guardar:\n{0}", ex.Message)); }
        _saving = true;
        try { Soundboard.NotifyChanged(); }
        finally { _saving = false; }
    }

    // ================= window placement =================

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

    void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        var r = WindowState == WindowState.Normal ? new Rect(Left, Top, Width, Height) : RestoreBounds;
        _cfg.Window = new WindowPlacement
        {
            X = r.Left, Y = r.Top, Width = r.Width, Height = r.Height,
            Maximized = WindowState == WindowState.Maximized
        };
        Save();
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

    void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) _audio.StopAll();
    }

    // ================= top bar =================

    void FillDevices()
    {
        var wasLoading = _loading;
        _loading = true;
        DeviceBox.Items.Clear();
        DeviceBox.Items.Add(DefaultDeviceLabel);
        List<string> devs;
        try { devs = AudioEngine.ListDevices(); } catch { devs = new(); }
        foreach (var d in devs) DeviceBox.Items.Add(d);
        if (!string.IsNullOrEmpty(_cfg.OutputDevice) && !devs.Contains(_cfg.OutputDevice))
            DeviceBox.Items.Add(_cfg.OutputDevice);
        DeviceBox.SelectedItem = string.IsNullOrEmpty(_cfg.OutputDevice) ? DefaultDeviceLabel : _cfg.OutputDevice;
        _loading = wasLoading;
    }

    void DeviceBox_DropDownOpened(object? sender, EventArgs e) => FillDevices();

    void DeviceBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || DeviceBox.SelectedItem is not string sel) return;
        _cfg.OutputDevice = sel == DefaultDeviceLabel ? null : sel;
        _audio.DeviceName = _cfg.OutputDevice;
        Save();
    }

    void MasterSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (MasterLabel == null) return;
        int v = (int)Math.Round(e.NewValue);
        MasterLabel.Text = v + "%";
        if (VolumeIcon != null) VolumeIcon.Text = v == 0 ? "\uE74F" : v < 34 ? "\uE993" : v < 67 ? "\uE994" : "\uE995";
        _audio.SetMaster(v / 100f);
        if (_loading) return;
        _cfg.MasterVolume = v;
        Save();
    }

    void StopAll_Click(object sender, RoutedEventArgs e) => _audio.StopAll();

    void Settings_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SoundboardSettings(this, _cfg);
        if (dlg.ShowDialog() != true) return;

        if (dlg.ReimportFrom != null)
        {
            var imported = dlg.ReimportFrom == "standalone" ? SoundboardConfig.TryImportStandalone() : AmplitudeImporter.TryImport();
            if (imported == null) return;
            _audio.StopAll();
            _cfg.Folders = imported.Folders;
            _cfg.Rows = imported.Rows;
            _cfg.Columns = imported.Columns;
            if (imported.OutputDevice != null) _cfg.OutputDevice = imported.OutputDevice;
            _audio.DeviceName = _cfg.OutputDevice;
            FillDevices();
            RefreshFolders(_cfg.Folders.FirstOrDefault(f => f.Name == imported.LastFolder) ?? _cfg.Folders.FirstOrDefault());
        }
        else
        {
            _cfg.Rows = dlg.Rows;
            _cfg.Columns = dlg.Columns;
            BuildBoard();
        }
        Save();
    }

    // ================= folders =================

    void RefreshFolders(Folder? select)
    {
        FolderList.ItemsSource = null;
        FolderList.ItemsSource = _cfg.Folders;
        FolderList.SelectedItem = select ?? _cfg.Folders.FirstOrDefault();
        if (FolderList.SelectedItem == null) BuildBoard();
    }

    void FolderList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        BuildBoard();
        if (_loading || Current == null) return;
        _cfg.LastFolder = Current.Name;
        Save();
    }

    string? AskFolderName(string title, string initial, Folder? except)
    {
        while (true)
        {
            var name = PromptWindow.Ask(this, title, L.T("Nombre de la carpeta:"), initial)?.Trim();
            if (string.IsNullOrEmpty(name)) return null;
            if (_cfg.Folders.Any(f => f != except && f.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            {
                Ui.Warn(this, L.T("Ya existe una carpeta con ese nombre."));
                initial = name;
                continue;
            }
            return name;
        }
    }

    void AddFolder_Click(object sender, RoutedEventArgs e)
    {
        var name = AskFolderName(L.T("Nueva carpeta"), "", null);
        if (name == null) return;
        var f = new Folder { Name = name };
        _cfg.Folders.Add(f);
        RefreshFolders(f);
        Save();
    }

    void RenameFolder_Click(object sender, RoutedEventArgs e)
    {
        if (Current is not { } f) return;
        var name = AskFolderName(L.T("Renombrar carpeta"), f.Name, f);
        if (name == null) return;
        f.Name = name;
        _cfg.LastFolder = name;
        RefreshFolders(f);
        Save();
    }

    void FolderList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (FindParent<ListBoxItem>(e.OriginalSource as DependencyObject) != null) RenameFolder_Click(sender, e);
    }

    void MoveFolder(int delta)
    {
        if (Current is not { } f) return;
        int i = _cfg.Folders.IndexOf(f), j = i + delta;
        if (j < 0 || j >= _cfg.Folders.Count) return;
        _cfg.Folders.RemoveAt(i);
        _cfg.Folders.Insert(j, f);
        RefreshFolders(f);
        Save();
    }

    void MoveFolderUp_Click(object sender, RoutedEventArgs e) => MoveFolder(-1);
    void MoveFolderDown_Click(object sender, RoutedEventArgs e) => MoveFolder(+1);

    void DeleteFolder_Click(object sender, RoutedEventArgs e)
    {
        if (Current is not { } f) return;
        var msg = f.Sounds.Count == 0
            ? L.F("¿Eliminar la carpeta \"{0}\"?", f.Name)
            : L.F("¿Eliminar la carpeta \"{0}\" y sus {1} sonidos?\n(Los archivos de audio no se borran del disco.)", f.Name, f.Sounds.Count);
        if (!Ui.Confirm(this, msg, L.T("Eliminar carpeta"), L.T("Eliminar")))
            return;
        int i = _cfg.Folders.IndexOf(f);
        _cfg.Folders.Remove(f);
        if (_cfg.Folders.Count == 0) _cfg.Folders.Add(new Folder { Name = "General" });
        RefreshFolders(_cfg.Folders[Math.Clamp(i, 0, _cfg.Folders.Count - 1)]);
        Save();
    }

    void FolderList_DragOver(object sender, DragEventArgs e)
    {
        var item = FindParent<ListBoxItem>(e.OriginalSource as DependencyObject);
        e.Effects = item != null && (e.Data.GetDataPresent(DragFormat) || e.Data.GetDataPresent(DataFormats.FileDrop))
            ? DragDropEffects.Move : DragDropEffects.None;
        e.Handled = true;
    }

    void FolderList_Drop(object sender, DragEventArgs e)
    {
        if (FindParent<ListBoxItem>(e.OriginalSource as DependencyObject)?.DataContext is not Folder target) return;

        if (e.Data.GetData(DragFormat) is Sound s)
        {
            var src = _cfg.Folders.First(f => f.Sounds.Contains(s));
            if (src == target) return;
            var free = target.FirstFree(_cfg.Rows, _cfg.Columns);
            if (free == null) { Ui.Warn(this, L.F("La carpeta \"{0}\" está llena.", target.Name)); return; }
            src.Sounds.Remove(s);
            (s.Row, s.Col) = free.Value;
            target.Sounds.Add(s);
            BuildBoard();
            FolderList.Items.Refresh();
            Save();
        }
        else if (e.Data.GetData(DataFormats.FileDrop) is string[] files)
        {
            AddAudioFiles(target, files, 0, 0);
            if (target == Current) BuildBoard();
            FolderList.Items.Refresh();
            Save();
        }
    }

    // ================= board =================

    void BuildBoard()
    {
        Board.Children.Clear();
        Board.RowDefinitions.Clear();
        Board.ColumnDefinitions.Clear();
        _tiles.Clear();
        var folder = Current;
        if (folder == null) return;

        for (int r = 0; r < _cfg.Rows; r++) Board.RowDefinitions.Add(new RowDefinition());
        for (int c = 0; c < _cfg.Columns; c++) Board.ColumnDefinitions.Add(new ColumnDefinition());

        for (int r = 0; r < _cfg.Rows; r++)
            for (int c = 0; c < _cfg.Columns; c++)
            {
                var tile = MakeTile(folder.At(r, c), r, c);
                Grid.SetRow(tile, r);
                Grid.SetColumn(tile, c);
                Board.Children.Add(tile);
            }
    }

    Border MakeTile(Sound? s, int row, int col)
    {
        var tile = new Border
        {
            Margin = new Thickness(4),
            CornerRadius = new CornerRadius(10),
            BorderThickness = new Thickness(2),
            AllowDrop = true,
            Tag = (row, col),
            Cursor = Cursors.Hand,
            SnapsToDevicePixels = true,
        };
        tile.MouseLeftButtonDown += Tile_MouseDown;
        tile.MouseMove += Tile_MouseMove;
        tile.MouseLeftButtonUp += Tile_MouseUp;
        tile.DragEnter += Tile_DragOver;
        tile.DragOver += Tile_DragOver;
        tile.DragLeave += (_, _) => PaintTile(tile, SoundOf(tile));
        tile.Drop += Tile_Drop;
        tile.MouseEnter += (_, _) => PaintTile(tile, SoundOf(tile));
        tile.MouseLeave += (_, _) => PaintTile(tile, SoundOf(tile));

        var menu = new ContextMenu();
        if (s != null)
        {
            _tiles[s] = tile;
            tile.ToolTip = s.Name;
            menu.Items.Add(MenuItem(L.T("Reproducir"), "\uE768", () => PlaySound(s)));
            menu.Items.Add(MenuItem(L.T("Detener"), "\uE71A", () => _audio.Stop(s)));
            menu.Items.Add(new Separator());
            menu.Items.Add(MenuItem(s.Favorite ? L.T("Quitar de favoritos") : L.T("Añadir a favoritos"), s.Favorite ? "\uE8D9" : "\uE734",
                () => ToggleFavorite(s)));
            menu.Items.Add(MenuItem(L.T("Editar…"), "\uE70F", () => EditSound(s, row, col)));
            menu.Items.Add(MenuItem(L.T("Abrir ubicación del audio"), "\uE838", () => OpenInExplorer(s.AudioPath)));
            menu.Items.Add(new Separator());
            menu.Items.Add(MenuItem(L.T("Quitar"), "\uE74D", () => RemoveSound(s)));
        }
        else
        {
            menu.Items.Add(MenuItem(L.T("Añadir sonido…"), "\uE710", () => EditSound(null, row, col)));
        }
        tile.ContextMenu = menu;

        tile.Child = BuildTileContent(s);
        PaintTile(tile, s);
        return tile;
    }

    static MenuItem MenuItem(string header, string glyph, Action a)
    {
        var mi = new MenuItem { Header = header, Tag = glyph };
        mi.Click += (_, _) => a();
        return mi;
    }

    UIElement BuildTileContent(Sound? s)
    {
        var g = new Grid();
        if (s == null)
        {
            g.Children.Add(new TextBlock
            {
                Text = "\uE710", FontFamily = Ui.Icons, FontSize = 18, Opacity = 0, Foreground = Ui.Res("FgDim"),
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            });
            return g;
        }

        var img = LoadImage(s.ImagePath);
        if (img != null)
        {
            g.Children.Add(new Border
            {
                CornerRadius = new CornerRadius(8),
                Background = new ImageBrush(img) { Stretch = Stretch.UniformToFill },
            });
            var shade = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            shade.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, 0, 0, 0), 0));
            shade.GradientStops.Add(new GradientStop(Color.FromArgb(0xC8, 0, 0, 0), 0.55));
            shade.GradientStops.Add(new GradientStop(Color.FromArgb(0xE6, 0, 0, 0), 1));
            g.Children.Add(new Border
            {
                VerticalAlignment = VerticalAlignment.Bottom,
                CornerRadius = new CornerRadius(0, 0, 8, 8),
                Background = shade,
                Padding = new Thickness(6, 14, 6, 5),
                Child = new TextBlock
                {
                    Text = s.Name, FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White,
                    TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis,
                },
            });
        }
        else
        {
            // text-only tile: soft colour derived from the name, so they are easy to tell apart
            var (c1, c2) = NameColors(s.Name);
            g.Children.Add(new Border
            {
                CornerRadius = new CornerRadius(8),
                Background = new LinearGradientBrush(c1, c2, 45),
            });
            g.Children.Add(new TextBlock
            {
                Text = "\uE8D6", FontFamily = Ui.Icons, FontSize = 40, Opacity = 0.07, Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 6, 6),
            });
            g.Children.Add(new TextBlock
            {
                Text = s.Name, FontSize = 14, FontWeight = FontWeights.SemiBold, Margin = new Thickness(8),
                TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, Foreground = Brushes.White,
                TextTrimming = TextTrimming.CharacterEllipsis,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            });
        }

        if (s.Favorite)
        {
            g.Children.Add(new TextBlock
            {
                Text = "\uE735", FontFamily = Ui.Icons, FontSize = 13, Margin = new Thickness(0, 7, 8, 0),
                Foreground = Ui.Res("NightGold"), ToolTip = L.T("Favorito: sale en el widget del escritorio"),
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top,
                Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 6, ShadowDepth = 0, Opacity = 0.8 },
            });
        }

        if (!File.Exists(s.AudioPath))
        {
            g.Children.Add(new Border
            {
                Width = 22, Height = 22, CornerRadius = new CornerRadius(11), Margin = new Thickness(5),
                Background = new SolidColorBrush(Color.FromArgb(0xDD, 0x20, 0x20, 0x24)),
                HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
                ToolTip = L.T("No se encuentra el archivo de audio"),
                Child = new TextBlock
                {
                    Text = "\uE7BA", FontFamily = Ui.Icons, FontSize = 12,
                    Foreground = new SolidColorBrush(Color.FromRgb(0xF0, 0xA0, 0x40)),
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                },
            });
        }
        return g;
    }

    static (Color, Color) NameColors(string name)
    {
        int h = 0;
        foreach (var ch in name) h = h * 31 + ch;
        double hue = (h & 0x7fffffff) % 360;
        return (Hsl(hue, 0.32, 0.30), Hsl((hue + 25) % 360, 0.38, 0.22));
    }

    static Color Hsl(double h, double s, double l)
    {
        double c = (1 - Math.Abs(2 * l - 1)) * s, x = c * (1 - Math.Abs(h / 60 % 2 - 1)), m = l - c / 2;
        var (r, g, b) = h < 60 ? (c, x, 0d) : h < 120 ? (x, c, 0d) : h < 180 ? (0d, c, x)
                      : h < 240 ? (0d, x, c) : h < 300 ? (x, 0d, c) : (c, 0d, x);
        return Color.FromRgb((byte)((r + m) * 255), (byte)((g + m) * 255), (byte)((b + m) * 255));
    }

    static System.Windows.Media.Effects.DropShadowEffect Glow => new()
    {
        Color = ((SolidColorBrush)Ui.Res("Accent")).Color, BlurRadius = 22, ShadowDepth = 0, Opacity = 0.9,
    };

    void PaintTile(Border tile, Sound? s, bool dropTarget = false)
    {
        bool hover = tile.IsMouseOver;
        bool playing = s != null && _audio.IsPlaying(s);

        tile.Background = s == null
            ? Ui.Res(hover || dropTarget ? "Tile" : "Panel")
            : Ui.Res(hover ? "TileHover" : "Tile");
        tile.BorderBrush = dropTarget || playing ? Ui.Res("Accent")
            : hover ? Ui.Res("BorderHover") : Brushes.Transparent;
        tile.Effect = playing ? Glow : null;

        if (tile.RenderTransform is not ScaleTransform st)
        {
            tile.RenderTransform = st = new ScaleTransform();
            tile.RenderTransformOrigin = new Point(0.5, 0.5);
        }
        st.ScaleX = st.ScaleY = s != null && hover ? 1.03 : 1.0;
        Panel.SetZIndex(tile, hover || playing ? 1 : 0);

        if (s == null && tile.Child is Grid g && g.Children.Count > 0)
            g.Children[0].Opacity = hover || dropTarget ? 0.6 : 0;
    }

    Sound? SoundOf(Border tile)
    {
        var (r, c) = ((int, int))tile.Tag;
        return Current?.At(r, c);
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
                bi.CacheOption = BitmapCacheOption.OnLoad;   // don't lock the file
                bi.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                bi.DecodePixelWidth = 256;
                bi.EndInit();
                bi.Freeze();
                img = bi;
            }
        }
        catch { img = null; }
        _images[path] = img;
        return img;
    }

    // ================= tile interaction =================

    void Tile_MouseDown(object sender, MouseButtonEventArgs e)
    {
        _pressedTile = (Border)sender;
        _dragStart = e.GetPosition(this);
    }

    void Tile_MouseMove(object sender, MouseEventArgs e)
    {
        if (_dragStart == null || _pressedTile != sender || e.LeftButton != MouseButtonState.Pressed) return;
        var d = e.GetPosition(this) - _dragStart.Value;
        if (Math.Abs(d.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(d.Y) < SystemParameters.MinimumVerticalDragDistance) return;

        var tile = (Border)sender;
        _dragStart = null;
        _pressedTile = null;
        if (SoundOf(tile) is not { } s) return;
        DragDrop.DoDragDrop(tile, new DataObject(DragFormat, s), DragDropEffects.Move);
    }

    void Tile_MouseUp(object sender, MouseButtonEventArgs e)
    {
        var tile = (Border)sender;
        if (_dragStart == null || _pressedTile != tile) return;
        _dragStart = null;
        _pressedTile = null;

        var (r, c) = ((int, int))tile.Tag;
        if (SoundOf(tile) is { } s) PlaySound(s);
        else EditSound(null, r, c);
    }

    void Tile_DragOver(object sender, DragEventArgs e)
    {
        var tile = (Border)sender;
        bool ok = e.Data.GetDataPresent(DragFormat) || e.Data.GetDataPresent(DataFormats.FileDrop);
        e.Effects = ok ? DragDropEffects.Move : DragDropEffects.None;
        if (ok) PaintTile(tile, SoundOf(tile), dropTarget: true);
        e.Handled = true;
    }

    void Tile_Drop(object sender, DragEventArgs e)
    {
        var tile = (Border)sender;
        var folder = Current;
        if (folder == null) return;
        var (r, c) = ((int, int))tile.Tag;
        var occupant = folder.At(r, c);

        if (e.Data.GetData(DragFormat) is Sound s)
        {
            if (s == occupant) { PaintTile(tile, s); return; }
            var src = _cfg.Folders.First(f => f.Sounds.Contains(s));
            if (occupant != null)
            {
                // swap places
                folder.Sounds.Remove(occupant);
                (occupant.Row, occupant.Col) = (s.Row, s.Col);
                src.Sounds.Add(occupant);
            }
            src.Sounds.Remove(s);
            (s.Row, s.Col) = (r, c);
            folder.Sounds.Add(s);
        }
        else if (e.Data.GetData(DataFormats.FileDrop) is string[] files)
        {
            // a single image dropped on a sound → set its icon
            if (occupant != null && files.Length == 1 && IsImage(files[0]))
            {
                occupant.ImagePath = files[0];
                _images.Remove(files[0]);
            }
            else AddAudioFiles(folder, files, r, c);
        }
        BuildBoard();
        FolderList.Items.Refresh();
        Save();
    }

    static bool IsImage(string f) => ImageExts.Contains(Path.GetExtension(f).ToLowerInvariant());
    static bool IsAudio(string f) => AudioExts.Contains(Path.GetExtension(f).ToLowerInvariant());

    /// <summary>Adds audio files starting at (row, col), filling the next free cells.</summary>
    void AddAudioFiles(Folder folder, IEnumerable<string> files, int row, int col)
    {
        var audio = files.SelectMany<string, string>(f => Directory.Exists(f)
                ? Directory.EnumerateFiles(f).Where(IsAudio).OrderBy(x => x)
                : IsAudio(f) ? new[] { f } : Array.Empty<string>()).ToList();
        int skipped = 0;
        foreach (var f in audio)
        {
            (int, int)? pos = null;
            for (int i = row * _cfg.Columns + col; i < _cfg.Rows * _cfg.Columns; i++)
                if (folder.At(i / _cfg.Columns, i % _cfg.Columns) == null) { pos = (i / _cfg.Columns, i % _cfg.Columns); break; }
            pos ??= folder.FirstFree(_cfg.Rows, _cfg.Columns);
            if (pos == null) { skipped++; continue; }

            var name = Path.GetFileNameWithoutExtension(f);
            folder.Sounds.Add(new Sound
            {
                Name = name, AudioPath = f, ImagePath = FindMatchingImage(f) ?? "",
                Row = pos.Value.Item1, Col = pos.Value.Item2,
            });
        }
        if (skipped > 0) Ui.Warn(this, L.F("No caben {0} sonido(s): la carpeta está llena.", skipped));
    }

    /// <summary>Picks an image next to the audio file with the same name, if any.</summary>
    static string? FindMatchingImage(string audioPath)
    {
        var dir = Path.GetDirectoryName(audioPath)!;
        var stem = Path.GetFileNameWithoutExtension(audioPath);
        return ImageExts.Select(ext => Path.Combine(dir, stem + ext)).FirstOrDefault(File.Exists);
    }

    void ToggleFavorite(Sound s)
    {
        s.Favorite = !s.Favorite;
        BuildBoard();
        Save();
    }

    void PlaySound(Sound s)
    {
        try
        {
            _audio.Stop(s);   // clicking again restarts the clip
            _audio.Play(s);
        }
        catch (Exception ex)
        {
            Ui.Warn(this, ex.Message, L.T("No se puede reproducir"));
        }
    }

    void EditSound(Sound? s, int row, int col)
    {
        if (Current is not { } folder) return;
        var dlg = new EditSoundWindow(s, _audio) { Owner = this };
        if (dlg.ShowDialog() != true) return;
        var target = s ?? new Sound { Row = row, Col = col };
        target.Name = dlg.SoundName;
        target.AudioPath = dlg.AudioPath;
        target.ImagePath = dlg.ImagePath;
        target.Volume = dlg.Volume;
        _images.Remove(target.ImagePath);
        if (s == null) folder.Sounds.Add(target);
        BuildBoard();
        FolderList.Items.Refresh();
        Save();
    }

    void RemoveSound(Sound s)
    {
        if (!Ui.Confirm(this, L.F("¿Quitar \"{0}\"?\n(El archivo de audio no se borra del disco.)", s.Name), L.T("Quitar sonido"), L.T("Quitar"))) return;
        _audio.Stop(s);
        foreach (var f in _cfg.Folders) f.Sounds.Remove(s);
        BuildBoard();
        FolderList.Items.Refresh();
        Save();
    }

    static void OpenInExplorer(string path)
    {
        try
        {
            if (File.Exists(path))
                System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{path}\"");
        }
        catch { }
    }

    static T? FindParent<T>(DependencyObject? d) where T : DependencyObject
    {
        while (d != null && d is not T)
            d = d is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d);
        return d as T;
    }
}
