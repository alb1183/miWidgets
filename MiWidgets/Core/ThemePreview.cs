using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace MiWidgets;

/// <summary>
/// Example pictures of a theme without applying it: a small app window and a few widgets on a
/// wallpaper, painted with the theme's own colours, corners, halo and fonts (fixed brushes, no resources).
/// </summary>
static class ThemePreview
{
    public const double Width = 700;

    static CultureInfo Es => L.Culture;

    sealed class P(ThemeDef t)
    {
        public readonly ThemeDef T = t;
        public Brush B(string key) { var b = new SolidColorBrush(T[key]); b.Freeze(); return b; }
        public FontFamily Display => new(T.Display ?? "Segoe UI Variable Display, Segoe UI");
        public FontFamily DisplayLight => new(T.DisplayLight ?? "Segoe UI Variable Display Light, Segoe UI Light");
        public FontFamily Text => new(T.Text ?? "Segoe UI Variable Text, Segoe UI");
        public FontFamily Small => new(T.Small ?? "Segoe UI Variable Small, Segoe UI");

        public TextBlock Tx(string text, double size, string key, FontFamily? font = null, bool bold = false) => new()
        {
            Text = text, FontSize = size, Foreground = B(key), FontFamily = font ?? Text,
            FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, TextTrimming = TextTrimming.CharacterEllipsis,
        };

        public TextBlock Glyph(string glyph, double size, string key) => new()
        {
            Text = glyph, FontFamily = Ui.Icons, FontSize = size, Foreground = B(key), VerticalAlignment = VerticalAlignment.Center,
        };

        public Effect? TextGlow(double radius = 14) => T.Glow is { } g
            ? new DropShadowEffect { Color = g, BlurRadius = radius, ShadowDepth = 0, Opacity = 0.75 * Math.Min(1, T.GlowOpacity / 0.7) }
            : null;
    }

    // ================= window =================

    /// <summary>A Soundboard-like window in the theme's window colours.</summary>
    public static FrameworkElement Window(ThemeDef theme)
    {
        var p = new P(theme);
        var font = new FontFamily("Segoe UI Variable Text, Segoe UI");

        // title bar
        var logo = new StackPanel
        {
            Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0),
            Children =
            {
                new Ellipse { Width = 12, Height = 12, Fill = p.B("Accent") },
                new TextBlock { Text = "MiWidgets", FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = p.B("Fg"), Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center },
            },
        };
        var captions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        foreach (var g in new[] { "\uE921", "\uE922", "\uE8BB" })
            captions.Children.Add(new TextBlock { Text = g, FontFamily = Ui.Icons, FontSize = 9, Foreground = p.B("FgDim"), Width = 38, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        var title = new Grid { Height = 34, Background = p.B("Panel"), Children = { logo, captions } };
        DockPanel.SetDock(title, Dock.Top);

        // navigation
        var nav = new StackPanel { Margin = new Thickness(8, 6, 8, 8) };
        (string icon, string name)[] items = [("\uF0E2", "Widgets"), ("\uE8D6", "Soundboard"), ("\uE9D9", "Monitor"), ("\uE713", L.T("Ajustes"))];
        for (int i = 0; i < items.Length; i++)
        {
            nav.Children.Add(new Border
            {
                CornerRadius = new CornerRadius(6), Padding = new Thickness(10, 7, 10, 7), Margin = new Thickness(0, 0, 0, 2),
                Background = i == 1 ? p.B("Selected") : Brushes.Transparent,
                Child = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Children =
                    {
                        p.Glyph(items[i].icon, 12, "Fg"),
                        new TextBlock { Text = items[i].name, FontSize = 12, Foreground = p.B("Fg"), Margin = new Thickness(9, 0, 0, 0) },
                    },
                },
            });
        }
        var side = new Border { Width = 150, Background = p.B("Panel"), Child = nav };
        DockPanel.SetDock(side, Dock.Left);

        // content
        var content = new StackPanel { Margin = new Thickness(18, 14, 18, 14) };
        content.Children.Add(new TextBlock { Text = "Soundboard", FontSize = 18, FontWeight = FontWeights.SemiBold, Foreground = p.B("Fg"), FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI") });
        content.Children.Add(new TextBlock { Text = L.T("Carpeta «Memes» · 12 sonidos"), FontSize = 11, Foreground = p.B("FgDim"), Margin = new Thickness(0, 1, 0, 10) });

        var tiles = new WrapPanel();
        (string g, string n)[] sounds = [("\uE8D6", L.T("Aplausos")), ("\uE767", L.T("Bocina")), ("\uE8D6", L.T("Redoble")), ("\uE7F6", L.T("Risas")), ("\uE8D6", L.T("Tachán"))];
        for (int i = 0; i < sounds.Length; i++)
        {
            bool hover = i == 2;
            tiles.Children.Add(new Border
            {
                Width = 88, Height = 56, CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 8, 8),
                Background = p.B(hover ? "TileHover" : "Tile"), BorderBrush = p.B(hover ? "BorderHover" : "Tile"), BorderThickness = new Thickness(1),
                Child = new StackPanel
                {
                    VerticalAlignment = VerticalAlignment.Center,
                    Children =
                    {
                        new TextBlock { Text = sounds[i].g, FontFamily = Ui.Icons, FontSize = 14, Foreground = p.B(i == 0 ? "Accent" : "FgDim"), HorizontalAlignment = HorizontalAlignment.Center },
                        new TextBlock { Text = sounds[i].n, FontSize = 11, Foreground = p.B("Fg"), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) },
                    },
                },
            });
        }
        content.Children.Add(tiles);

        Border Btn(string text, string bg, string? glyph = null)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            if (glyph != null) { var gl = p.Glyph(glyph, 10, "Fg"); gl.Margin = new Thickness(0, 0, 6, 0); row.Children.Add(gl); }
            row.Children.Add(new TextBlock { Text = text, FontSize = 11.5, Foreground = p.B("Fg") });
            return new Border { CornerRadius = new CornerRadius(5), Background = p.B(bg), Padding = new Thickness(11, 5, 11, 6), Margin = new Thickness(0, 0, 8, 0), Child = row };
        }
        var search = new Border
        {
            Width = 120, CornerRadius = new CornerRadius(5), Background = p.B("Input"), BorderBrush = p.B("Line"), BorderThickness = new Thickness(1),
            Padding = new Thickness(8, 5, 8, 5), Margin = new Thickness(0, 0, 14, 0),
            Child = new TextBlock { Text = L.T("Buscar…"), FontSize = 11.5, Foreground = p.B("FgDim") },
        };
        var slider = new Grid { Width = 110, VerticalAlignment = VerticalAlignment.Center };
        slider.Children.Add(new Border { Height = 4, CornerRadius = new CornerRadius(2), Background = p.B("Track") });
        slider.Children.Add(new Border { Height = 4, Width = 70, CornerRadius = new CornerRadius(2), Background = p.B("Accent"), HorizontalAlignment = HorizontalAlignment.Left });
        slider.Children.Add(new Ellipse { Width = 12, Height = 12, Fill = p.B("Fg"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(64, 0, 0, 0) });
        content.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0),
            Children = { Btn(L.T("Añadir sonido"), "Accent", "\uE710"), Btn(L.T("Ajustes"), "ButtonBg"), search, slider },
        });

        var check = new Border
        {
            Width = 14, Height = 14, CornerRadius = new CornerRadius(3), Background = p.B("Accent"),
            Child = new TextBlock { Text = "\uE73E", FontFamily = Ui.Icons, FontSize = 9, Foreground = p.B("Fg"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        };
        content.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0),
            Children = { check, new TextBlock { Text = L.T("Parar el anterior al pulsar otro"), FontSize = 11.5, Foreground = p.B("Fg"), Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center } },
        });

        var body = new DockPanel { Background = p.B("Bg"), Children = { title, side, content } };
        TextOptions.SetTextFormattingMode(body, TextFormattingMode.Ideal);
        var frame = new Border
        {
            Width = Width, Height = 236, CornerRadius = new CornerRadius(8), BorderBrush = p.B("Line"), BorderThickness = new Thickness(1),
            Background = p.B("Bg"), Child = new Border { CornerRadius = new CornerRadius(7), ClipToBounds = true, Child = body },
        };
        TextElement.SetFontFamily(frame, font);
        return frame;
    }

    // ================= widgets =================

    /// <summary>Clock, agenda, media, sensors and a chart on a wallpaper, in the theme's widget style.</summary>
    public static FrameworkElement Desktop(ThemeDef theme)
    {
        var p = new P(theme);
        var canvas = new Canvas
        {
            Width = Width, Height = 312, ClipToBounds = true,
            Background = new LinearGradientBrush(
                [new GradientStop(Color.FromRgb(0x24, 0x34, 0x48), 0), new GradientStop(Color.FromRgb(0x3E, 0x3A, 0x5C), 0.6), new GradientStop(Color.FromRgb(0x5A, 0x44, 0x58), 1)],
                new Point(0, 0), new Point(1, 1)),
        };
        void Put(FrameworkElement card, double x, double y) { Canvas.SetLeft(card, x); Canvas.SetTop(card, y); canvas.Children.Add(card); }

        Put(Clock(p), 26, 24);
        Put(Media(p), 26, 160);
        Put(Agenda(p), 250, 24);
        Put(Sensors(p), 478, 24);
        Put(Chart(p), 478, 160);
        return new Border { CornerRadius = new CornerRadius(8), ClipToBounds = true, Child = canvas };
    }

    /// <summary>A widget card: the halo behind (like WidgetHost) and the card on top.</summary>
    static FrameworkElement Card(P p, double w, double h, UIElement child)
    {
        var t = p.T;
        var grid = new Grid { Width = w, Height = h };
        if (t.Glow is { } glow)
            grid.Children.Add(new Border
            {
                CornerRadius = new CornerRadius(t.Corner), Background = p.B("NightCard"),
                Effect = new DropShadowEffect { Color = glow, BlurRadius = t.GlowRadius * 0.8, ShadowDepth = 0, Opacity = t.GlowOpacity },
            });
        grid.Children.Add(new Border
        {
            CornerRadius = new CornerRadius(t.Corner), Background = p.B("NightCard"), BorderBrush = p.B("NightBorder"),
            BorderThickness = new Thickness(t.BorderWidth), Padding = new Thickness(14, 11, 14, 11), Child = child,
        });
        return grid;
    }

    static FrameworkElement Clock(P p)
    {
        var now = DateTime.Now;
        var big = p.Tx(now.ToString("HH:mm", Es), 40, "NightBright", p.DisplayLight);
        big.Margin = new Thickness(0, -4, 0, -2);
        big.Effect = p.TextGlow();
        return Card(p, 200, 116, new StackPanel
        {
            Children =
            {
                p.Tx(now.ToString("dddd", Es).ToUpper(Es), 10, "NightRed", bold: true),
                big,
                p.Tx(now.ToString(L.T("d 'de' MMMM"), Es), 11.5, "NightSecondary"),
            },
        });
    }

    static FrameworkElement Media(P p)
    {
        var cover = new Border
        {
            Width = 54, Height = 54, CornerRadius = new CornerRadius(Math.Min(p.T.Corner, 8)),
            Background = new LinearGradientBrush(p.T["NightGold"], p.T["NightRed"], 45),
            Child = p.Glyph("\uE8D6", 20, "NightCard"),
        };
        ((TextBlock)cover.Child).HorizontalAlignment = HorizontalAlignment.Center;
        var texts = new StackPanel
        {
            Margin = new Thickness(10, 2, 0, 0), Width = 110,
            Children = { p.Tx(L.T("Noches de verano"), 12, "NightText", bold: true), p.Tx("Carmen Vidal", 11, "NightSecondary") },
        };
        var controls = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
        foreach (var (g, key) in new[] { ("\uF8AC", "NightSecondary"), ("\uF8AE", "NightText"), ("\uF8AD", "NightSecondary") })
        {
            var gl = p.Glyph(g, 12, key);
            gl.Margin = new Thickness(0, 0, 14, 0);
            controls.Children.Add(gl);
        }
        texts.Children.Add(controls);
        var bar = new Grid { Margin = new Thickness(0, 10, 0, 0) };
        bar.Children.Add(new Border { Height = 3, CornerRadius = new CornerRadius(1.5), Background = p.B("NightFaint") });
        bar.Children.Add(new Border { Height = 3, Width = 64, CornerRadius = new CornerRadius(1.5), Background = p.B("NightGold"), HorizontalAlignment = HorizontalAlignment.Left });
        var times = new DockPanel { Margin = new Thickness(0, 4, 0, 0) };
        var end = p.Tx("3:47", 9.5, "NightMuted", p.Small);
        DockPanel.SetDock(end, Dock.Right);
        times.Children.Add(end);
        times.Children.Add(p.Tx("1:23", 9.5, "NightMuted", p.Small));
        return Card(p, 200, 128, new StackPanel
        {
            Children = { new StackPanel { Orientation = Orientation.Horizontal, Children = { cover, texts } }, bar, times },
        });
    }

    static FrameworkElement Agenda(P p)
    {
        var list = new StackPanel();
        UIElement Header(string text, string extra)
        {
            var d = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            var e = p.Tx(extra, 10, "NightMuted", p.Small);
            DockPanel.SetDock(e, Dock.Right);
            d.Children.Add(e);
            d.Children.Add(p.Tx(text, 10, "NightGold", bold: true));
            return d;
        }
        UIElement Event(string time, string subject, string place, string color, bool now = false)
        {
            var c = (Color)ColorConverter.ConvertFromString(color);
            var texts = new StackPanel { Margin = new Thickness(9, 0, 0, 0) };
            var top = new StackPanel { Orientation = Orientation.Horizontal };
            top.Children.Add(p.Tx(time, 10, now ? "NightRed" : "NightMuted", p.Small, bold: now));
            if (place != "") { var pl = p.Tx("· " + place, 10, "NightMuted", p.Small); pl.Margin = new Thickness(5, 0, 0, 0); top.Children.Add(pl); }
            texts.Children.Add(top);
            texts.Children.Add(p.Tx(subject, 12, "NightText"));
            return new Border
            {
                CornerRadius = new CornerRadius(5), Padding = new Thickness(5, 4, 5, 4), Margin = new Thickness(-5, 0, -5, 3),
                Background = now ? p.B("NightHover") : Brushes.Transparent,
                Child = new DockPanel { Children = { new Border { Width = 3, CornerRadius = new CornerRadius(1.5), Background = new SolidColorBrush(c) }, texts } },
            };
        }
        list.Children.Add(Header(L.T("HOY"), L.T("3 eventos")));
        list.Children.Add(Event(L.T("AHORA"), L.T("Reunión de equipo"), "Teams", "#378ADD", now: true));
        list.Children.Add(Event("18:30", L.T("Recoger el paquete"), L.T("Correos"), "#1D9E75"));
        list.Children.Add(new Border { Height = 1, Background = p.B("NightHairline"), Margin = new Thickness(0, 4, 0, 8) });
        list.Children.Add(Header(L.T("MAÑANA"), L.T("lun")));
        list.Children.Add(Event(L.T("Todo el día"), L.T("Cumpleaños de Marta"), "", "#D4537E"));
        list.Children.Add(Event("21:00", L.T("Cena con Lucía"), "", "#1D9E75"));
        return Card(p, 204, 264, list);
    }

    static FrameworkElement Sensors(P p)
    {
        var rows = new StackPanel();
        rows.Children.Add(p.Tx(L.T("SENSORES"), 10, "NightMuted", bold: true));
        (string name, string value, double frac)[] data = [("CPU", "61 °C", 0.55), ("GPU", "83 °C", 0.8), ("RAM", "47 %", 0.47)];
        for (int i = 0; i < data.Length; i++)
        {
            var line = new DockPanel { Margin = new Thickness(0, 6, 0, 2) };
            var v = p.Tx(data[i].value, 11.5, "NightText", p.Display, bold: true);
            DockPanel.SetDock(v, Dock.Right);
            line.Children.Add(v);
            line.Children.Add(p.Tx(data[i].name, 11, "NightSecondary"));
            rows.Children.Add(line);
            var bar = new Grid();
            bar.Children.Add(new Border { Height = 3, CornerRadius = new CornerRadius(1.5), Background = p.B("NightFaint") });
            var color = p.T.Series.Length > i ? p.T.Series[i] : p.T["NightGold"];
            bar.Children.Add(new Border { Height = 3, Width = 166 * data[i].frac, CornerRadius = new CornerRadius(1.5), Background = new SolidColorBrush(color), HorizontalAlignment = HorizontalAlignment.Left });
            rows.Children.Add(bar);
        }
        return Card(p, 196, 116, rows);
    }

    static FrameworkElement Chart(P p)
    {
        var head = new DockPanel();
        var big = p.Tx("83°", 22, "NightBright", p.DisplayLight);
        big.Effect = p.TextGlow(10);
        big.Margin = new Thickness(0, -6, 0, 0);
        DockPanel.SetDock(big, Dock.Right);
        head.Children.Add(big);
        head.Children.Add(p.Tx(L.T("TEMPERATURAS"), 10, "NightMuted", bold: true));

        const double w = 168, h = 54;
        var plot = new Canvas { Width = w, Height = h, Margin = new Thickness(0, 6, 0, 0), ClipToBounds = true };
        for (int i = 0; i <= 2; i++)
        {
            var grid = new Line { X1 = 0, X2 = w, Y1 = i * h / 2 + 0.5, Y2 = i * h / 2 + 0.5, Stroke = p.B("NightHairline"), StrokeThickness = 1 };
            plot.Children.Add(grid);
        }
        for (int s = 0; s < 2; s++)
        {
            var pts = new PointCollection();
            for (int k = 0; k <= 42; k++)
            {
                double x = k * w / 42;
                double y = s == 0
                    ? h * (0.35 + 0.13 * Math.Sin(k / 5.0) + 0.06 * Math.Sin(k / 1.7))
                    : h * (0.65 + 0.1 * Math.Sin(k / 6.0 + 2) + 0.05 * Math.Sin(k / 2.3));
                if (k is > 24 and < 32) y -= h * (s == 0 ? 0.18 : 0.12);
                pts.Add(new Point(x, y));
            }
            var color = p.T.Series.Length > s ? p.T.Series[s] : p.T["NightGold"];
            plot.Children.Add(new Polyline { Points = pts, Stroke = new SolidColorBrush(color), StrokeThickness = 1.6, StrokeLineJoin = PenLineJoin.Round });
        }
        var legend = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
        string[] names = ["GPU", "CPU"];
        for (int s = 0; s < 2; s++)
        {
            var color = p.T.Series.Length > s ? p.T.Series[s] : p.T["NightGold"];
            legend.Children.Add(new Ellipse { Width = 6, Height = 6, Fill = new SolidColorBrush(color), VerticalAlignment = VerticalAlignment.Center });
            var n = p.Tx(names[s], 9.5, "NightSecondary", p.Small);
            n.Margin = new Thickness(4, 0, 10, 0);
            legend.Children.Add(n);
        }
        return Card(p, 196, 128, new StackPanel { Children = { head, plot, legend } });
    }
}
