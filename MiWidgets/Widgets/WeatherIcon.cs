using System.Windows;
using System.Windows.Media;

namespace MiWidgets;

enum Sky { Clear, Partly, Cloudy, Fog, Drizzle, Rain, Snow, Storm }

/// <summary>A weather icon drawn in the "Noche" colours (gold sun, ivory moon and clouds, blue rain), on a 24 × 24 grid.</summary>
sealed class WeatherIcon : FrameworkElement
{
    public Sky Sky { get; init; }
    public bool Day { get; init; } = true;

    static readonly Brush Gold = Frozen(0xCD, 0xA8, 0x69), Moon = Frozen(0xE6, 0xDF, 0xD2),
        Cloud = Frozen(0xD9, 0xD4, 0xCC), DarkCloud = Frozen(0x9A, 0x95, 0x8E), Rain = Frozen(0x7F, 0xB5, 0xE6),
        Fog = Frozen(0xA8, 0xA2, 0x9A), Card = Frozen(0x16, 0x16, 0x1A);

    static Brush Frozen(byte r, byte g, byte b) { var x = new SolidColorBrush(Color.FromRgb(r, g, b)); x.Freeze(); return x; }
    static Pen P(Brush b, double w) { var p = new Pen(b, w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }; p.Freeze(); return p; }

    public WeatherIcon()
    {
        IsHitTestVisible = false;
        Width = Height = 24;
    }

    protected override void OnRender(DrawingContext dc)
    {
        double s = Math.Min(ActualWidth, ActualHeight) / 24;
        if (s <= 0) return;
        dc.PushTransform(new ScaleTransform(s, s));
        switch (Sky)
        {
            case Sky.Clear:
                if (Day) Sun(dc, 12, 12, 1); else MoonShape(dc, 12, 12, 1);
                break;
            case Sky.Partly:
                if (Day) Sun(dc, 8.5, 8.5, 0.7); else MoonShape(dc, 8.5, 8.5, 0.68);
                CloudShape(dc, 2.5, 3.5, 0.8, Cloud, outline: true);
                break;
            case Sky.Cloudy:
                CloudShape(dc, 0, 1, 1, Cloud);
                break;
            case Sky.Fog:
                CloudShape(dc, 0, -3, 0.85, DarkCloud);
                var fp = P(Fog, 1.6);
                dc.DrawLine(fp, new Point(4, 17), new Point(20, 17));
                dc.DrawLine(fp, new Point(6, 20.5), new Point(18, 20.5));
                break;
            case Sky.Drizzle or Sky.Rain:
                CloudShape(dc, 0, -3, 1, Sky == Sky.Rain ? DarkCloud : Cloud);
                var rp = P(Rain, 1.6);
                int drops = Sky == Sky.Rain ? 3 : 2;
                for (int i = 0; i < drops; i++)
                {
                    double x = Sky == Sky.Rain ? 8 + i * 4 : 10 + i * 4;
                    dc.DrawLine(rp, new Point(x + 1, 16.5), new Point(x - 0.5, Sky == Sky.Rain ? 21 : 19));
                }
                break;
            case Sky.Snow:
                CloudShape(dc, 0, -3, 1, Cloud);
                foreach (var (x, y) in new[] { (8.0, 18.0), (12.0, 20.5), (16.0, 18.0) })
                    dc.DrawEllipse(Moon, null, new Point(x, y), 1.3, 1.3);
                break;
            case Sky.Storm:
                CloudShape(dc, 0, -3, 1, DarkCloud);
                var bolt = Geometry.Parse("M 12.5,14 L 9,19 L 11.6,19 L 10.4,23 L 14.8,17.4 L 12.2,17.4 L 13.6,14 Z");
                dc.DrawGeometry(Gold, null, bolt);
                break;
        }
        dc.Pop();
    }

    static void Sun(DrawingContext dc, double cx, double cy, double k)
    {
        dc.DrawEllipse(Gold, null, new Point(cx, cy), 4.2 * k, 4.2 * k);
        var pen = P(Gold, 1.6 * Math.Max(k, 0.8));
        for (int i = 0; i < 8; i++)
        {
            double a = i * Math.PI / 4;
            dc.DrawLine(pen, new Point(cx + Math.Cos(a) * 6.6 * k, cy + Math.Sin(a) * 6.6 * k),
                        new Point(cx + Math.Cos(a) * 9 * k, cy + Math.Sin(a) * 9 * k));
        }
    }

    static void MoonShape(DrawingContext dc, double cx, double cy, double k)
    {
        var full = new EllipseGeometry(new Point(cx, cy), 7 * k, 7 * k);
        var bite = new EllipseGeometry(new Point(cx + 4.2 * k, cy - 3 * k), 6 * k, 6 * k);
        dc.DrawGeometry(Moon, null, new CombinedGeometry(GeometryCombineMode.Exclude, full, bite));
    }

    /// <summary>A cloud whose bottom sits near y = 19 (before the offset), 3 bumps and a flat base.</summary>
    static void CloudShape(DrawingContext dc, double dx, double dy, double k, Brush fill, bool outline = false)
    {
        Geometry g = new RectangleGeometry(new Rect(4, 13, 16.5, 6.5), 3.25, 3.25);
        foreach (var (x, y, r) in new[] { (8.6, 13.6, 3.9), (13.4, 11.2, 5.2), (18.0, 14.4, 3.2) })
            g = Geometry.Combine(g, new EllipseGeometry(new Point(x, y), r, r), GeometryCombineMode.Union, null);
        var t = new TransformGroup();
        t.Children.Add(new ScaleTransform(k, k, 12, 19));
        t.Children.Add(new TranslateTransform(dx, dy));
        g.Transform = t;
        // a card-coloured ring separates the cloud from the sun behind it
        if (outline) dc.DrawGeometry(null, new Pen(Card, 2.4), g);
        dc.DrawGeometry(fill, null, g);
    }
}
