using System.Globalization;
using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;

namespace MiWidgets;

/// <summary>
/// Latency to a server (a ping every 2 s, with average, jitter and loss) and the PC's download and
/// upload speed (the byte counters of the adapters with a gateway), each with a small chart.
/// </summary>
sealed class NetworkWidget : Widget
{
    public static readonly WidgetKind Kind = new("network", L.T("Red"),
        L.T("Ping a un servidor y velocidad de bajada y subida, con su gráfica de los últimos minutos."), "\uE839", 290,
        () => new NetworkWidget());

    const int PingEvery = 2;      // seconds
    const int PingTimeout = 1500; // ms
    const int Keep = 90;          // samples of each history (3 min of pings, 90 s of traffic)
    static Color Gold => Themes.Current.Series[0];
    static Color Coral => Themes.Current.Series[1];
    static Color Ivory => Themes.Current["NightText"];

    readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    /// <summary>Round trip in ms, NaN when lost.</summary>
    readonly List<double> _pings = new();
    readonly List<double> _down = new(), _up = new();
    long _tick, _pingIndex;
    long _lastRx = -1, _lastTx = -1;
    DateTime _lastRead;
    bool _pinging;
    Action? _paint;

    public NetworkWidget()
    {
        _timer.Tick += (_, _) => Tick();
    }

    string Server => Get("host", "1.1.1.1");
    bool Bits => Get("bits", true);

    public override UIElement Build()
    {
        if (App.PreviewMode && _pings.Count == 0) FakeHistory();
        else if (!_timer.IsEnabled && !App.PreviewMode) { _timer.Start(); Tick(); }

        var (header, _, chip) = Header(L.T("RED"), Server);
        var body = new StackPanel { Children = { header } };

        // big latency with stats on the right
        var big = Bright(new TextBlock { FontSize = 44, FontFamily = F("DisplayLight") });
        Typography.SetNumeralAlignment(big, FontNumeralAlignment.Tabular);
        var unit = new TextBlock
        {
            FontSize = 18, FontFamily = F("Display"), Foreground = R("NightSecondary"), Text = "ms",
            Margin = new Thickness(6, 0, 0, 9), VerticalAlignment = VerticalAlignment.Bottom,
        };
        var numberRow = new StackPanel { Orientation = Orientation.Horizontal, Children = { big, unit } };
        var stats = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) };
        TextBlock Stat()
        {
            var t = T(12, "NightSecondary");
            t.TextAlignment = TextAlignment.Right;
            Typography.SetNumeralAlignment(t, FontNumeralAlignment.Tabular);
            stats.Children.Add(t);
            return t;
        }
        var avg = Stat();
        var jitter = Stat();
        var loss = Stat();
        var top = new DockPanel { Margin = new Thickness(0, 0, 0, 2) };
        DockPanel.SetDock(stats, Dock.Right);
        top.Children.Add(stats);
        top.Children.Add(numberRow);
        body.Children.Add(top);

        var pingChart = new Chart { Height = 42, Label = v => N(v, 0) + " ms" };
        body.Children.Add(pingChart);

        // traffic
        var section = T(11, "NightSecondary", "SmallFont", FontWeights.SemiBold);
        section.Text = L.T("TRÁFICO");
        section.Margin = new Thickness(0, 14, 0, 4);
        body.Children.Add(section);
        (StackPanel Panel, TextBlock Value) Speed(string arrow, Color colour)
        {
            var a = new TextBlock
            {
                Text = arrow, FontFamily = Ui.Icons, FontSize = 12, Foreground = new SolidColorBrush(colour),
                VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 1, 6, 0),
            };
            var v = T(15, "NightText", "TextFont", FontWeights.SemiBold);
            Typography.SetNumeralAlignment(v, FontNumeralAlignment.Tabular);
            return (new StackPanel { Orientation = Orientation.Horizontal, Children = { a, v } }, v);
        }
        var (downPanel, downText) = Speed("\uE74B", Gold);
        var (upPanel, upText) = Speed("\uE74A", Coral);
        var speeds = new Grid { Margin = new Thickness(0, 0, 0, 4) };
        speeds.ColumnDefinitions.Add(new ColumnDefinition());
        speeds.ColumnDefinitions.Add(new ColumnDefinition());
        Grid.SetColumn(upPanel, 1);
        speeds.Children.Add(downPanel);
        speeds.Children.Add(upPanel);
        body.Children.Add(speeds);
        var trafficChart = new Chart { Height = 40, Label = v => Rate(v, true) };
        body.Children.Add(trafficChart);

        _paint = () =>
        {
            chip.Text = Server;
            var ok = _pings.Where(p => !double.IsNaN(p)).ToList();
            double last = _pings.Count > 0 ? _pings[^1] : double.NaN;
            big.Text = _pings.Count == 0 ? "…" : double.IsNaN(last) ? "—" : N(last, 0);
            Bright(big, _pings.Count > 0 && double.IsNaN(last));
            avg.Text = ok.Count > 0 ? L.F("media {0} ms", N(ok.Average(), 0)) : L.T("media –");
            jitter.Text = ok.Count > 1 ? L.F("jitter {0} ms", N(ok.Zip(ok.Skip(1), (a, b) => Math.Abs(a - b)).Average(), 1)) : L.T("jitter –");
            int lost = _pings.Count - ok.Count;
            loss.Text = _pings.Count > 0 ? L.F("pérdida {0} %", N(100.0 * lost / _pings.Count, 0)) : L.T("pérdida –");
            loss.Foreground = lost > 0 ? R("NightRed") : R("NightSecondary");

            pingChart.XMin = _pingIndex - Keep;
            pingChart.XMax = _pingIndex - 1;
            pingChart.Series.Clear();
            pingChart.Marks.Clear();
            var pingPoints = new List<(double, double)>();
            for (int i = 0; i < _pings.Count; i++)
            {
                double x = _pingIndex - _pings.Count + i;
                pingPoints.Add((x, _pings[i]));
                if (double.IsNaN(_pings[i])) pingChart.Marks.Add(x);
            }
            pingChart.Series.Add(new ChartSeries { Color = Ivory, Points = pingPoints, Floor = 0, MinSpan = 20 });
            pingChart.Refresh();

            downText.Text = _down.Count > 0 ? Rate(_down[^1]) : "–";
            upText.Text = _up.Count > 0 ? Rate(_up[^1]) : "–";
            trafficChart.XMin = _tick - Keep;
            trafficChart.XMax = _tick - 1;
            trafficChart.Series.Clear();
            List<(double, double)> Points(List<double> h) => h.Select((v, i) => ((double)(_tick - h.Count + i), v)).ToList();
            trafficChart.Series.Add(new ChartSeries { Color = Gold, Points = Points(_down), Floor = 0, MinSpan = 16 * 1024 });
            trafficChart.Series.Add(new ChartSeries { Color = Coral, Points = Points(_up), Floor = 0, MinSpan = 16 * 1024, Fill = false });
            trafficChart.Refresh();
        };
        _paint();
        return body;
    }

    void Tick()
    {
        _tick++;
        ReadTraffic();
        if (_tick % PingEvery == 1 || PingEvery == 1) _ = Ping();
        _paint?.Invoke();
    }

    async Task Ping()
    {
        if (_pinging) return;
        _pinging = true;
        double ms = double.NaN;
        var host = Server;
        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(host, PingTimeout);
            if (reply.Status == IPStatus.Success) ms = reply.RoundtripTime;
        }
        catch (Exception) { } // unknown host, no network: a lost ping
        _pinging = false;
        if (host != Server) return; // changed meanwhile
        Push(_pings, ms);
        _pingIndex++;
        _paint?.Invoke();
    }

    /// <summary>Bytes per second since the last read, over the adapters that reach the Internet.</summary>
    void ReadTraffic()
    {
        long rx = 0, tx = 0;
        try
        {
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.OperationalStatus != OperationalStatus.Up
                    || nic.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) continue;
                var props = nic.GetIPProperties();
                if (!props.GatewayAddresses.Any(g => !g.Address.Equals(System.Net.IPAddress.Any) && !g.Address.Equals(System.Net.IPAddress.IPv6Any))) continue;
                var st = nic.GetIPStatistics();
                rx += st.BytesReceived;
                tx += st.BytesSent;
            }
        }
        catch (Exception) { return; }
        var now = DateTime.UtcNow;
        if (_lastRx >= 0 && rx >= _lastRx && tx >= _lastTx)
        {
            double secs = Math.Max(0.2, (now - _lastRead).TotalSeconds);
            Push(_down, (rx - _lastRx) / secs);
            Push(_up, (tx - _lastTx) / secs);
        }
        _lastRx = rx;
        _lastTx = tx;
        _lastRead = now;
    }

    static void Push(List<double> list, double v)
    {
        list.Add(v);
        if (list.Count > Keep) list.RemoveAt(0);
    }

    static string N(double v, int decimals) => v.ToString("N" + decimals, L.Culture);

    /// <summary>"2,4 Mb/s" (or "310 KB/s" in bytes). Short: no decimals, for the chart labels.</summary>
    string Rate(double bytesPerSecond, bool shortForm = false)
    {
        double v = Bits ? bytesPerSecond * 8 : bytesPerSecond;
        string[] units = Bits ? ["b/s", "Kb/s", "Mb/s", "Gb/s"] : ["B/s", "KB/s", "MB/s", "GB/s"];
        int u = 0;
        while (v >= 1000 && u < units.Length - 1) { v /= Bits ? 1000 : 1024; u++; }
        int decimals = shortForm || u == 0 || v >= 100 ? 0 : 1;
        return $"{N(v, decimals)} {units[u]}";
    }

    public override void FillMenu(ContextMenu menu)
    {
        menu.Items.Add(Menus.Item(L.T("Cambiar servidor…"), "\uE774", () =>
        {
            var host = PromptWindow.Ask(Host!, L.T("Servidor del ping"), L.T("Nombre o dirección (p. ej. 1.1.1.1, google.com, tu router)"), Server)?.Trim();
            if (string.IsNullOrEmpty(host) || host == Server) return;
            Set("host", host);
            _pings.Clear();
            Rebuild();
        }));
        menu.Items.Add(Menus.Check(L.T("Velocidad en bits (Mb/s)"), Bits, () => { Set("bits", !Bits); _paint?.Invoke(); }));
    }

    /// <summary>--preview: a believable few minutes without touching the network.</summary>
    void FakeHistory()
    {
        var rnd = new Random(7);
        for (int i = 0; i < Keep; i++)
        {
            Push(_pings, i == 61 ? double.NaN : 13 + rnd.NextDouble() * 4 + (i is > 30 and < 40 ? 22 : 0));
            Push(_down, (i is > 50 and < 75 ? 4.2e6 : 0.15e6) * (0.8 + rnd.NextDouble() * 0.4));
            Push(_up, (i is > 20 and < 35 ? 0.9e6 : 0.05e6) * (0.7 + rnd.NextDouble() * 0.6));
        }
        _pingIndex = _tick = Keep;
    }

    public override void Dispose()
    {
        _timer.Stop();
        _paint = null;
    }
}
