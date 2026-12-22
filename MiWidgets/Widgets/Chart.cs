using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace MiWidgets;

/// <summary>One line of a <see cref="Chart"/>. A NaN value breaks the line (a lost ping, no reading).</summary>
sealed class ChartSeries
{
    public Color Color { get; init; }
    public List<(double X, double Y)> Points { get; set; } = new();
    /// <summary>Series with the same group share a vertical scale (same unit); others get their own.</summary>
    public string Group { get; init; } = "";
    public double? Floor { get; init; }
    public double? Ceiling { get; init; }
    /// <summary>The smallest range drawn, so 46→47 °C does not look like a spike.</summary>
    public double MinSpan { get; init; } = 1;
    public bool Fill { get; init; } = true;
    public double Thickness { get; init; } = 1.6;
}

/// <summary>
/// A small line chart in the "Noche" look: faint grid, soft fill under each line, optional labels of
/// the first scale at the left and coral marks along the bottom. X runs from <see cref="XMin"/> to <see cref="XMax"/>.
/// </summary>
sealed class Chart : FrameworkElement
{
    public List<ChartSeries> Series { get; } = new();
    public double XMin { get; set; }
    public double XMax { get; set; } = 1;
    /// <summary>A jump in X bigger than this breaks the line (the app was closed, the reader stopped).</summary>
    public double GapX { get; set; } = double.MaxValue;
    /// <summary>Text of the first group's top and bottom values; null: no labels.</summary>
    public Func<double, string>? Label { get; set; }
    /// <summary>X positions marked in coral on the bottom edge (timeouts).</summary>
    public List<double> Marks { get; } = new();
    public bool Grid { get; set; } = true;

    // colours of the theme at the time of drawing (a theme change rebuilds the widget)
    static Brush Muted => Frozen(Themes.Current["NightMuted"]);
    static readonly Typeface Face = new("Segoe UI Variable Small, Segoe UI");

    static Brush Frozen(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }

    public Chart()
    {
        IsHitTestVisible = false;
        SnapsToDevicePixels = true;
    }

    public void Refresh() => InvalidateVisual();

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 8 || h < 8) return;
        dc.PushClip(new RectangleGeometry(new Rect(0, 0, w, h)));

        var GridPen = new Pen(Frozen(Themes.Current["NightHairline"]), 1);
        var MarkPen = new Pen(Frozen(Themes.Current["NightRed"]), 2);
        if (Grid)
            for (int i = 0; i <= 2; i++)
            {
                double y = Math.Round(i * (h - 1) / 2) + 0.5;
                dc.DrawLine(GridPen, new Point(0, y), new Point(w, y));
            }

        double xs = XMax - XMin;
        if (xs <= 0) xs = 1;
        double X(double x) => (x - XMin) / xs * w;

        var ranges = new Dictionary<string, (double Lo, double Hi)>();
        foreach (var group in Series.GroupBy(s => s.Group))
        {
            var first = group.First();
            double lo = double.MaxValue, hi = double.MinValue;
            foreach (var s in group)
                foreach (var (_, y) in s.Points)
                    if (!double.IsNaN(y)) { lo = Math.Min(lo, y); hi = Math.Max(hi, y); }
            if (lo > hi) { lo = first.Floor ?? 0; hi = lo + first.MinSpan; }
            if (hi - lo < first.MinSpan)
            {
                double mid = (hi + lo) / 2;
                lo = mid - first.MinSpan / 2;
                hi = mid + first.MinSpan / 2;
            }
            // a floor (0 ms, 0 B/s, 0 %) is always the bottom
            if (first.Floor is double f) { lo = f; hi = Math.Max(hi, f + first.MinSpan); }
            if (first.Ceiling is double c) hi = Math.Max(hi, c);
            double span = hi - lo;
            // head room: a flat line does not hug the top
            if (first.Floor == null) lo -= span * 0.08;
            if (first.Ceiling == null) hi += span * 0.14;
            ranges[group.Key] = (lo, hi);
        }

        foreach (var s in Series)
        {
            if (s.Points.Count == 0) continue;
            var (lo, hi) = ranges[s.Group];
            double Y(double y) => h - 1 - (y - lo) / (hi - lo) * (h - 2);

            // runs of points without NaN or gaps
            var runs = new List<List<Point>>();
            List<Point>? run = null;
            double lastX = double.NaN;
            foreach (var (x, y) in s.Points)
            {
                if (double.IsNaN(y) || (!double.IsNaN(lastX) && x - lastX > GapX)) run = null;
                lastX = x;
                if (double.IsNaN(y)) continue;
                if (run == null) runs.Add(run = new List<Point>());
                run.Add(new Point(X(x), Y(y)));
            }

            var c0 = s.Color;
            var pen = new Pen(new SolidColorBrush(c0), s.Thickness) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            pen.Freeze();
            Brush? fill = null;
            if (s.Fill)
            {
                fill = new LinearGradientBrush(Color.FromArgb(60, c0.R, c0.G, c0.B), Color.FromArgb(0, c0.R, c0.G, c0.B), 90);
                fill.Freeze();
            }
            foreach (var r in runs)
            {
                if (r.Count == 1)
                {
                    dc.DrawEllipse(pen.Brush, null, r[0], s.Thickness, s.Thickness);
                    continue;
                }
                var line = new StreamGeometry();
                using (var g = line.Open())
                {
                    g.BeginFigure(r[0], false, false);
                    for (int i = 1; i < r.Count; i++) g.LineTo(r[i], true, true);
                }
                line.Freeze();
                if (fill != null)
                {
                    var area = new StreamGeometry();
                    using (var g = area.Open())
                    {
                        g.BeginFigure(new Point(r[0].X, h), true, true);
                        foreach (var p in r) g.LineTo(p, false, true);
                        g.LineTo(new Point(r[^1].X, h), false, false);
                    }
                    area.Freeze();
                    dc.DrawGeometry(fill, null, area);
                }
                dc.DrawGeometry(null, pen, line);
            }
        }

        foreach (var m in Marks)
        {
            double x = X(m);
            dc.DrawLine(MarkPen, new Point(x, h - 5), new Point(x, h));
        }

        if (Label != null && Series.Count > 0 && ranges.TryGetValue(Series[0].Group, out var r0) && Series.Any(s => s.Points.Count > 0))
        {
            double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            void Text(string t, double y, bool top)
            {
                var ft = new FormattedText(t, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Face, 10, Muted, dpi);
                dc.DrawText(ft, new Point(2, top ? y + 1 : y - ft.Height - 1));
            }
            Text(Label(r0.Hi), 0, true);
            Text(Label(r0.Lo), h, false);
        }
        dc.Pop();
    }
}
