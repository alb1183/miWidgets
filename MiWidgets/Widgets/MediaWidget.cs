using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using MiWidgets.Media;

namespace MiWidgets;

/// <summary>
/// What is playing in any app (Spotify, the browser, the media player…), through the Windows media
/// controls: cover, title and artist, a progress bar you can click to seek, and ⏮ ⏯ ⏭.
/// </summary>
sealed class MediaWidget : Widget
{
    public static readonly WidgetKind Kind = new("media", "Multimedia",
        "Lo que suena en cualquier app (Spotify, el navegador…), con carátula, progreso y ⏮ ⏯ ⏭.", "\uE8D6", 320,
        () => new MediaWidget());

    const double ArtSize = 84;
    static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-ES");

    readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(500) };
    Action? _paint, _progress;

    public MediaWidget()
    {
        MediaHub.Changed += OnChanged;
        _timer.Tick += (_, _) => _progress?.Invoke();
        MediaHub.Start();
    }

    void OnChanged() => _paint?.Invoke();

    bool ShowAlbum => Get("album", true);

    public override UIElement Build()
    {
        var (header, _, chip) = Header("MULTIMEDIA", "");
        var body = new StackPanel { Children = { header } };

        // cover + text
        var artImage = new Border { CornerRadius = new CornerRadius(8) };
        var artGlyph = new TextBlock
        {
            Text = "\uE8D6", FontFamily = Ui.Icons, FontSize = 30, Foreground = R("NightFaint"),
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        };
        var art = new Grid
        {
            Width = ArtSize, Height = ArtSize, Margin = new Thickness(0, 6, 14, 0), VerticalAlignment = VerticalAlignment.Top,
            Children = { new Border { CornerRadius = new CornerRadius(8), Background = R("NightHairline") }, artGlyph, artImage },
        };
        var title = Bright(new TextBlock
        {
            FontSize = 17, FontFamily = F("TextFont"), FontWeight = FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis, MaxHeight = 46, LineHeight = 22,
        });
        var artist = T(13.5, "NightSecondary");
        artist.Margin = new Thickness(0, 2, 0, 0);
        var album = T(12, "NightMuted");
        album.Margin = new Thickness(0, 1, 0, 0);
        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 6, 0, 0), Children = { title, artist, album } };
        var top = new DockPanel { MinHeight = ArtSize + 6 };
        DockPanel.SetDock(art, Dock.Left);
        top.Children.Add(art);
        top.Children.Add(text);
        body.Children.Add(top);

        // progress: a thin bar (click to seek) and the times below
        var done = new ColumnDefinition { Width = new GridLength(0, GridUnitType.Star) };
        var left = new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) };
        var fill = new Border { Background = R("NightGold"), CornerRadius = new CornerRadius(2) };
        var track = new Grid { Height = 4, ColumnDefinitions = { done, left } };
        track.Children.Add(new Border { Background = R("NightHairline"), CornerRadius = new CornerRadius(2) });
        Grid.SetColumnSpan(track.Children[0], 2);
        track.Children.Add(fill);
        // a taller transparent strip around the bar, easier to hit
        var bar = new Grid { Background = Brushes.Transparent, Height = 14, Children = { track } };
        var elapsed = T(11.5, "NightMuted");
        var total = T(11.5, "NightMuted");
        Typography.SetNumeralAlignment(elapsed, FontNumeralAlignment.Tabular);
        Typography.SetNumeralAlignment(total, FontNumeralAlignment.Tabular);
        var times = new DockPanel { LastChildFill = false };
        DockPanel.SetDock(total, Dock.Right);
        times.Children.Add(elapsed);
        times.Children.Add(total);
        var progress = new StackPanel { Margin = new Thickness(0, 10, 0, 0), Children = { bar, times } };
        body.Children.Add(progress);
        bar.MouseLeftButtonDown += (_, e) => e.Handled = true;
        bar.MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            if (MediaHub.Current is not { CanSeek: true, HasTimeline: true } now || bar.ActualWidth <= 0) return;
            double f = Math.Clamp(e.GetPosition(bar).X / bar.ActualWidth, 0, 1);
            MediaHub.Seek(TimeSpan.FromTicks((long)(now.Duration.Ticks * f)));
        };

        // controls
        var prev = IconButton("\uF8AC", 14, MediaHub.Previous);
        var play = PlayButton(out var playGlyph);
        var next = IconButton("\uF8AD", 14, MediaHub.Next);
        var controls = new StackPanel
        {
            Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 0),
            Children = { prev, play, next },
        };
        body.Children.Add(controls);

        _progress = () =>
        {
            var now = MediaHub.Current;
            bool show = now is { HasTimeline: true };
            progress.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            if (!show) { _timer.Stop(); return; }
            var p = now!.PositionNow;
            double f = Math.Clamp(p.TotalSeconds / now.Duration.TotalSeconds, 0, 1);
            done.Width = new GridLength(f, GridUnitType.Star);
            left.Width = new GridLength(1 - f, GridUnitType.Star);
            fill.Visibility = f > 0 ? Visibility.Visible : Visibility.Collapsed;
            elapsed.Text = Time(p);
            total.Text = Time(now.Duration);
            bar.Cursor = now.CanSeek ? Cursors.Hand : null;
            if (now.Playing && !App.PreviewMode) _timer.Start(); else _timer.Stop();
        };

        _paint = () =>
        {
            var now = MediaHub.Current;
            bool any = now != null && (now.Title.Length > 0 || now.Artist.Length > 0);
            chip.Text = now?.App ?? "";
            ((FrameworkElement)chip.Parent).Visibility = chip.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

            artImage.Background = now?.Art is { } img ? new ImageBrush(img) { Stretch = Stretch.UniformToFill } : null;
            artGlyph.Visibility = now?.Art == null ? Visibility.Visible : Visibility.Collapsed;

            title.Text = any ? (now!.Title.Length > 0 ? now.Title : "Sin título") : "Nada sonando";
            title.Foreground = any ? R("NightBright") : R("NightSecondary");
            title.Effect = any ? Themes.TextGlow() : null;
            artist.Text = any ? now!.Artist : now == null ? "Pon música en cualquier app y aparecerá aquí." : "";
            artist.TextWrapping = any ? TextWrapping.NoWrap : TextWrapping.Wrap;
            artist.Visibility = artist.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            album.Text = any && ShowAlbum && now!.Album != now.Title ? now.Album : "";
            album.Visibility = album.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

            Enable(prev, now?.CanPrevious == true);
            Enable(next, now?.CanNext == true);
            Enable(play, now?.CanPlayPause == true);
            playGlyph.Text = now?.Playing == true ? "\uF8AE" : "\uF5B0";
            playGlyph.Margin = new Thickness(now?.Playing == true ? 0 : 2, 0, 0, 0); // the triangle looks centred
            controls.Visibility = now == null ? Visibility.Collapsed : Visibility.Visible;
            _progress();
        };
        _paint();
        return body;
    }

    /// <summary>A round, flat icon button with a hover disc.</summary>
    Border IconButton(string glyph, double size, Action click)
    {
        var icon = new TextBlock
        {
            Text = glyph, FontFamily = Ui.Icons, FontSize = size, Foreground = R("NightText"),
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        };
        var b = new Border
        {
            Width = 40, Height = 40, CornerRadius = new CornerRadius(20), Margin = new Thickness(8, 0, 8, 0),
            Background = Brushes.Transparent, Cursor = Cursors.Hand, Child = icon,
        };
        b.MouseEnter += (_, _) => { if (b.IsEnabled) b.Background = R("NightHover"); };
        b.MouseLeave += (_, _) => b.Background = Brushes.Transparent;
        Clickable(b, () => { if (b.IsEnabled) click(); });
        return b;
    }

    /// <summary>The gold play/pause disc in the middle.</summary>
    Border PlayButton(out TextBlock glyph)
    {
        glyph = new TextBlock
        {
            Text = "\uF5B0", FontFamily = Ui.Icons, FontSize = 17, Foreground = R("NightInk"),
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        };
        var b = new Border
        {
            Width = 46, Height = 46, CornerRadius = new CornerRadius(23), Margin = new Thickness(8, 0, 8, 0),
            Background = R("NightGold"), Cursor = Cursors.Hand, Child = glyph,
            RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = new ScaleTransform(),
        };
        b.MouseEnter += (_, _) => { if (b.IsEnabled) ((ScaleTransform)b.RenderTransform).ScaleX = ((ScaleTransform)b.RenderTransform).ScaleY = 1.06; };
        b.MouseLeave += (_, _) => ((ScaleTransform)b.RenderTransform).ScaleX = ((ScaleTransform)b.RenderTransform).ScaleY = 1;
        Clickable(b, () => { if (b.IsEnabled) MediaHub.PlayPause(); });
        return b;
    }

    static void Enable(Border b, bool on)
    {
        b.IsEnabled = on;
        b.Opacity = on ? 1 : 0.35;
        b.Cursor = on ? Cursors.Hand : null;
        if (!on && b.Child is TextBlock { Foreground: var ink } && ink != R("NightInk")) b.Background = Brushes.Transparent; // drop a stuck hover disc
    }

    /// <summary>"3:07", or "1:02:15" past the hour.</summary>
    static string Time(TimeSpan t) => t.TotalHours >= 1
        ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}"
        : $"{(int)t.TotalMinutes}:{t.Seconds:00}";

    public override void FillMenu(ContextMenu menu)
    {
        menu.Items.Add(Menus.Check("Seguir lo que suena", MediaHub.Pinned == null, () => MediaHub.Follow(null)));
        if (MediaHub.Sessions.Count > 1)
            foreach (var (id, name) in MediaHub.Sessions)
                menu.Items.Add(Menus.Check("Solo " + name, MediaHub.Pinned == id, () => MediaHub.Follow(id)));
        menu.Items.Add(new Separator());
        menu.Items.Add(Menus.Check("Mostrar el álbum", ShowAlbum, () => { Set("album", !ShowAlbum); _paint?.Invoke(); }));
    }

    public override void Dispose()
    {
        MediaHub.Changed -= OnChanged;
        _timer.Stop();
        _paint = _progress = null;
    }
}
