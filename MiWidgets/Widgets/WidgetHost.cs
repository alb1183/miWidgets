using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace MiWidgets;

/// <summary>
/// The desktop card around a widget, same look as a MiAgenda card in the "Noche" theme (graphite
/// card, hairline border, rounded corners) and same behaviour as MiMonitor's widget: drag to move,
/// no taskbar button, owned by the desktop so it survives Win+D unless pinned on top.
/// </summary>
sealed class WidgetHost : Window
{
    readonly WidgetManager _manager;
    readonly AppConfig _cfg;
    readonly Border _frame;
    readonly Border _halo = new();
    readonly Grid _card;
    readonly Border _content = new();
    /// <summary>Transparent room around the card for the neon halo; Left/Top/Width/Height include it, the saved state does not.</summary>
    double _pad;
    readonly Thumb? _grip;

    public WidgetState State { get; }
    public WidgetKind Kind { get; }
    public Widget Widget { get; }

    public WidgetHost(WidgetManager manager, AppConfig cfg, WidgetState state, WidgetKind kind, Widget widget)
    {
        _manager = manager;
        _cfg = cfg;
        State = state;
        Kind = kind;
        Widget = widget;
        widget.State = state;
        widget.Host = this;

        Title = "MiWidgets · " + kind.Name;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        ResizeMode = ResizeMode.NoResize;
        SetResourceReference(FontFamilyProperty, "TextFont");
        SetResourceReference(ForegroundProperty, "NightText");
        UseLayoutRounding = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

        Width = state.Width > 0 ? Math.Max(state.Width, kind.MinWidth) : kind.Width;
        if (kind.Resizable)
        {
            SizeToContent = SizeToContent.Manual;
            Height = state.Height > 0 ? Math.Max(state.Height, kind.MinHeight) : kind.Height;
        }
        else SizeToContent = SizeToContent.Height;

        var root = new Grid { Children = { _content } };
        if (kind.Resizable)
        {
            _grip = Grip();
            root.Children.Add(_grip);
        }
        _frame = new Border { Padding = new Thickness(16, 14, 16, 16), Child = root };
        _frame.SetResourceReference(Border.BackgroundProperty, "NightCard");
        _frame.SetResourceReference(Border.BorderBrushProperty, "NightBorder");
        _halo.SetResourceReference(Border.BackgroundProperty, "NightCard");
        _card = new Grid { Children = { _halo, _frame } };
        Content = _card;
        ApplyOpacity();

        ContextMenu = new ContextMenu();
        ContextMenu.Items.Add(new MenuItem());
        ContextMenu.Opened += (_, _) => FillMenu(ContextMenu);

        MouseLeftButtonDown += (_, e) =>
        {
            if (e.ButtonState != MouseButtonState.Pressed || _cfg.LockWidgets) return;
            try { DragMove(); } catch (InvalidOperationException) { }
            SavePlacement();
        };

        PlaceAt(state.X, state.Y);
        ApplyTheme();
        SourceInitialized += (_, _) => { Native.MakeToolWindow(this); ApplyTopmost(); };
        Rebuild();
    }

    /// <summary>
    /// Corner, border and halo of the current theme. The colours follow by themselves (resource
    /// references); the halo needs room, so the window grows around the card and the card stays put.
    /// </summary>
    public void ApplyTheme()
    {
        var t = Themes.Current;
        _frame.CornerRadius = _halo.CornerRadius = new CornerRadius(t.Corner);
        _frame.BorderThickness = new Thickness(t.BorderWidth);
        if (t.Glow is { } glow)
        {
            _halo.Visibility = Visibility.Visible;
            _halo.Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                Color = glow, BlurRadius = t.GlowRadius, ShadowDepth = 0, Opacity = t.GlowOpacity,
            };
        }
        else
        {
            _halo.Visibility = Visibility.Collapsed;
            _halo.Effect = null;
        }

        double pad = t.Glow != null ? Math.Ceiling(t.GlowRadius * 0.8) : 0, d = pad - _pad;
        _pad = pad;
        _card.Margin = new Thickness(pad);
        if (d == 0) return;
        Left -= d;
        Top -= d;
        Width += 2 * d;
        if (Kind.Resizable) Height += 2 * d;
    }

    public void Rebuild()
    {
        try { _content.Child = Widget.Build(); }
        catch (Exception ex)
        {
            Log.Write($"widget_build_failed {Kind.Id} {ex}");
            var t = new TextBlock { Text = L.T("Este widget ha fallado."), TextWrapping = TextWrapping.Wrap };
            t.SetResourceReference(TextBlock.ForegroundProperty, "NightRed");
            _content.Child = t;
        }
    }

    /// <summary>
    /// The card's right-click menu: the widget's own items, then pin / lock / remove, then the app.
    /// Public so a widget can reuse it for a child with its own menu (the notes' text box).
    /// </summary>
    public void FillMenu(ContextMenu menu, bool clear = true)
    {
        if (clear) menu.Items.Clear();
        int before = menu.Items.Count;
        Widget.FillMenu(menu);
        if (menu.Items.Count > before) menu.Items.Add(new Separator());
        menu.Items.Add(Menus.Item(State.Topmost ? L.T("Dejar de fijar encima") : L.T("Fijar encima"), State.Topmost ? "\uE77A" : "\uE718",
            () => _manager.SetTopmost(State, !State.Topmost)));
        menu.Items.Add(Menus.Item(_cfg.LockWidgets ? L.T("Desbloquear posición") : L.T("Bloquear posición"), _cfg.LockWidgets ? "\uE785" : "\uE72E",
            () => _manager.Locked = !_manager.Locked));
        menu.Items.Add(Menus.Item(L.T("Quitar del escritorio"), "\uE711", () => _manager.Remove(State, ask: true)));
        menu.Items.Add(new Separator());
        menu.Items.Add(Menus.Item(L.T("Cambiar tema…"), "\uE790", _manager.RequestThemes));
        menu.Items.Add(Menus.Item(L.T("Abrir MiWidgets"), "\uE8A7", _manager.RequestMain));
    }

    // ================= placement =================

    void PlaceAt(double x, double y)
    {
        if (!double.IsNaN(x) && !double.IsNaN(y) && OnScreen(x, y))
        {
            Left = x;
            Top = y;
        }
        else
        {
            // a new card: top right, each one a little lower and to the left of the last
            var area = SystemParameters.WorkArea;
            int n = _manager.Count;
            Left = Math.Max(area.Left, area.Right - Width - 28 - 26 * (n % 8));
            Top = area.Top + 28 + 34 * (n % 8);
        }
    }

    static bool OnScreen(double x, double y) =>
        x > SystemParameters.VirtualScreenLeft - 100 && y > SystemParameters.VirtualScreenTop - 20 &&
        x < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 60 &&
        y < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 60;

    public void SavePlacement()
    {
        State.X = Left + _pad;
        State.Y = Top + _pad;
        if (Kind.Resizable)
        {
            State.Width = Width - 2 * _pad;
            State.Height = Height - 2 * _pad;
        }
        App.SaveConfig();
    }

    /// <summary>Whole-card opacity, like MiAgenda's glass mode (theme.GLASS_ALPHA).</summary>
    public void ApplyOpacity() => Opacity = Math.Clamp(_cfg.WidgetOpacity, 0.5, 1);

    /// <summary>"Fijar encima" puts the card above every window; otherwise it belongs to the desktop.</summary>
    public void ApplyTopmost()
    {
        Topmost = State.Topmost;
        Native.SetDesktopOwner(this, !State.Topmost);
    }

    /// <summary>A short pulse, so the user can find the card from the main window.</summary>
    public void Flash()
    {
        var target = Math.Clamp(_cfg.WidgetOpacity, 0.5, 1);
        var anim = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(900) };
        foreach (var (t, v) in new[] { (0, target), (150, 0.25), (300, 1.0), (450, 0.25), (600, 1.0), (900, target) })
            anim.KeyFrames.Add(new LinearDoubleKeyFrame(v, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(t))));
        anim.Completed += (_, _) => { BeginAnimation(OpacityProperty, null); ApplyOpacity(); };
        BeginAnimation(OpacityProperty, anim);
    }

    // ================= resize grip =================

    Thumb Grip()
    {
        var thumb = new Thumb
        {
            Width = 18, Height = 18, Cursor = Cursors.SizeNWSE, Opacity = 0, Style = (Style)FindResource("GripThumb"),
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, -12, -12), ToolTip = L.T("Cambiar tamaño"),
        };
        MouseEnter += (_, _) => thumb.Opacity = 1;
        MouseLeave += (_, _) => { if (!thumb.IsDragging) thumb.Opacity = 0; };
        thumb.DragDelta += (_, e) =>
        {
            Width = Math.Max(Kind.MinWidth + 2 * _pad, Width + e.HorizontalChange);
            Height = Math.Max(Kind.MinHeight + 2 * _pad, Height + e.VerticalChange);
        };
        thumb.DragCompleted += (_, _) =>
        {
            if (!IsMouseOver) thumb.Opacity = 0;
            SavePlacement();
        };
        return thumb;
    }

    protected override void OnClosed(EventArgs e)
    {
        try { Widget.Dispose(); } catch (Exception ex) { Log.Write($"widget_dispose_failed {Kind.Id} {ex.Message}"); }
        base.OnClosed(e);
    }
}
