using System.Globalization;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;

namespace MiWidgets;

/// <summary>
/// The weather of a city from Open-Meteo (no key, no account): now, the next six hours, today's
/// high and low, sunrise and sunset. Refreshes every 15 minutes. Several can be on the desktop (one per city).
/// </summary>
sealed class WeatherWidget : Widget
{
    public static readonly WidgetKind Kind = new("weather", L.T("Tiempo"),
        L.T("El tiempo de tu ciudad ahora y en las próximas horas (Open-Meteo, sin cuenta)."), "\uE706", 310,
        () => new WeatherWidget());

    /// <summary>Culture for dates and numbers shown to the user.</summary>
    static CultureInfo Shown => L.Culture;
    static readonly TimeSpan Every = TimeSpan.FromMinutes(15);
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };
    /// <summary>Last forecast of each place ("lat,lon"), so rebuilding a card does not fetch again.</summary>
    static readonly Dictionary<string, Forecast> Cache = new();

    internal sealed record Hour(DateTime Time, double Temp, int Code, bool Day, int? Rain);
    internal sealed record Forecast(DateTime Time, double Temp, double Feels, int Humidity, int Code, bool Day, double Wind,
        double Max, double Min, DateTime? Sunrise, DateTime? Sunset, List<Hour> Hours, DateTime Fetched);

    readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMinutes(1) };
    bool _loading;
    string? _error;

    static WeatherWidget()
    {
        Http.DefaultRequestHeaders.UserAgent.ParseAdd("MiWidgets/1.0");
    }

    public WeatherWidget()
    {
        _timer.Tick += (_, _) => { if (Stale) _ = Load(); };
    }

    string City => Get("city", "");
    double Lat => Get("lat", double.NaN);
    double Lon => Get("lon", double.NaN);
    bool HasPlace => City.Length > 0 && !double.IsNaN(Lat) && !double.IsNaN(Lon);
    string Key => FormattableString.Invariant($"{Lat:0.###},{Lon:0.###}");
    Forecast? Data => HasPlace ? Cache.GetValueOrDefault(Key) : null;
    bool Stale => HasPlace && (Data == null || DateTime.Now - Data.Fetched >= Every);

    public override UIElement Build()
    {
        if (!_timer.IsEnabled && !App.PreviewMode) _timer.Start();
        if (Stale && !App.PreviewMode) _ = Load();

        var data = Data;
        if (!HasPlace) return Empty(L.T("Elige tu ciudad para ver el tiempo."), L.T("Elegir ciudad"));
        if (data == null)
            return Empty(_error != null ? L.F("No se pudo leer el tiempo: {0}", _error) : L.T("Cargando el tiempo…"), _error != null ? L.T("Reintentar") : null);

        var (header, _, _) = Header(City.ToUpper(Shown), $"{Deg(data.Max)} / {Deg(data.Min)}");
        var body = new StackPanel { Children = { header } };

        // now: icon, big temperature, description and details
        var icon = new WeatherIcon { Sky = SkyOf(data.Code), Day = data.Day, Width = 50, Height = 50, Margin = new Thickness(0, 4, 12, 0) };
        var big = Bright(new TextBlock { FontSize = 50, FontFamily = F("DisplayLight"), Text = Deg(data.Temp) });
        Typography.SetNumeralAlignment(big, FontNumeralAlignment.Tabular);
        var desc = T(14, "NightText", "TextFont", FontWeights.SemiBold);
        desc.Text = Describe(data.Code);
        desc.TextWrapping = TextWrapping.Wrap; // "Parcialmente nuboso" takes two lines
        desc.TextTrimming = TextTrimming.None;
        var feels = T(12, "NightSecondary");
        feels.Text = L.F("Sensación {0}", Deg(data.Feels));
        var wind = T(12, "NightSecondary");
        wind.Text = L.F("Viento {0} km/h · {1} %", data.Wind.ToString("0", Shown), data.Humidity);
        var details = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(14, 6, 0, 0), Children = { desc, feels, wind },
        };
        var now = new DockPanel { Margin = new Thickness(0, 0, 0, 6), Children = { icon, big, details } };
        DockPanel.SetDock(icon, Dock.Left);
        DockPanel.SetDock(big, Dock.Left);
        body.Children.Add(now);

        // next hours
        var hours = new UniformGrid { Rows = 1, Margin = new Thickness(0, 8, 0, 0) };
        foreach (var h in data.Hours.Take(6))
        {
            var label = T(11.5, "NightSecondary", "SmallFont");
            label.Text = HourLabel(h.Time);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            var hi = new WeatherIcon { Sky = SkyOf(h.Code), Day = h.Day, Width = 24, Height = 24, Margin = new Thickness(0, 4, 0, 3) };
            var temp = T(13.5, "NightText", "TextFont", FontWeights.SemiBold);
            temp.Text = Deg(h.Temp);
            temp.HorizontalAlignment = HorizontalAlignment.Center;
            var rain = T(10.5, "NightMuted", "SmallFont");
            rain.Foreground = new SolidColorBrush(Color.FromRgb(0x7F, 0xB5, 0xE6));
            rain.Text = h.Rain is >= 20 ? $"{h.Rain} %" : " ";
            rain.HorizontalAlignment = HorizontalAlignment.Center;
            hours.Children.Add(new StackPanel { Children = { label, hi, temp, rain } });
        }
        var line = new Border { Height = 1, Background = R("NightHairline"), Margin = new Thickness(0, 2, 0, 0) };
        body.Children.Add(line);
        body.Children.Add(hours);

        // sun and status
        var foot = T(11.5, "NightMuted", "SmallFont");
        var parts = new List<string>();
        if (data.Sunrise is DateTime sr) parts.Add(L.F("Amanece {0}", Clock(sr)));
        if (data.Sunset is DateTime ss) parts.Add(L.F("anochece {0}", Clock(ss)));
        if (_error != null) parts.Add(L.F("sin conexión, datos de las {0}", Clock(data.Fetched)));
        foot.Text = string.Join(" · ", parts);
        if (_error != null) foot.Foreground = R("NightRed");
        foot.Margin = new Thickness(0, 6, 0, 0);
        body.Children.Add(foot);
        return body;
    }

    /// <summary>English with a 12-hour clock: "5:57 PM"; otherwise "17:57".</summary>
    static bool TwelveHour => L.Lang == "en" && L.Culture.DateTimeFormat.ShortTimePattern.Contains('h');
    static string Clock(DateTime t) => t.ToString(TwelveHour ? "h:mm tt" : "H:mm", Shown);
    /// <summary>The next hours: "15 h" (English "3 PM" or "15:00").</summary>
    static string HourLabel(DateTime t) => TwelveHour ? t.ToString("h tt", Shown)
        : L.Lang == "en" ? t.ToString("%H", Shown) + ":00" : t.ToString("%H", Shown) + " h";

    UIElement Empty(string text, string? button)
    {
        var (header, _, _) = Header(HasPlace ? City.ToUpper(Shown) : L.T("TIEMPO"));
        var t = T(13.5, "NightSecondary");
        t.TextWrapping = TextWrapping.Wrap;
        t.TextTrimming = TextTrimming.None;
        t.Margin = new Thickness(0, 6, 0, 0);
        t.Text = text;
        var panel = new StackPanel { Children = { header, t } };
        if (button != null) panel.Children.Add(GoldButton(button, () => { if (HasPlace) _ = Load(); else ChooseCity(); }));
        return panel;
    }

    // ================= Open-Meteo =================

    async Task Load()
    {
        if (_loading || !HasPlace || App.PreviewMode) return;
        _loading = true;
        var key = Key;
        try
        {
            var url = FormattableString.Invariant(
                $"https://api.open-meteo.com/v1/forecast?latitude={Lat:0.####}&longitude={Lon:0.####}") +
                "&current=temperature_2m,apparent_temperature,relative_humidity_2m,weather_code,is_day,wind_speed_10m" +
                "&hourly=temperature_2m,weather_code,precipitation_probability,is_day" +
                "&daily=temperature_2m_max,temperature_2m_min,sunrise,sunset&timezone=auto&forecast_days=2";
            var json = JsonNode.Parse(await Http.GetStringAsync(url))!;
            Cache[key] = Parse(json);
            _error = null;
        }
        catch (Exception ex)
        {
            _error = ex is HttpRequestException or TaskCanceledException ? L.T("sin conexión") : ex.Message;
            Log.Write("weather_failed " + ex.Message);
        }
        _loading = false;
        Rebuild();
    }

    static DateTime Time(JsonNode? n) => DateTime.Parse((string)n!, CultureInfo.InvariantCulture);

    static Forecast Parse(JsonNode json)
    {
        var c = json["current"]!;
        var now = Time(c["time"]);
        var h = json["hourly"]!;
        var times = h["time"]!.AsArray();
        var hours = new List<Hour>();
        for (int i = 0; i < times.Count && hours.Count < 6; i++)
        {
            var t = Time(times[i]);
            if (t <= now) continue; // from the next full hour
            hours.Add(new Hour(t, (double)h["temperature_2m"]![i]!, (int)h["weather_code"]![i]!, (int)h["is_day"]![i]! == 1,
                (int?)h["precipitation_probability"]![i]));
        }
        var d = json["daily"]!;
        return new Forecast(now, (double)c["temperature_2m"]!, (double)c["apparent_temperature"]!, (int)c["relative_humidity_2m"]!,
            (int)c["weather_code"]!, (int)c["is_day"]! == 1, (double)c["wind_speed_10m"]!,
            (double)d["temperature_2m_max"]![0]!, (double)d["temperature_2m_min"]![0]!,
            Time(d["sunrise"]![0]), Time(d["sunset"]![0]), hours, DateTime.Now);
    }

    sealed record Place(string Name, string Detail, double Lat, double Lon);

    static async Task<List<Place>> Search(string text)
    {
        var url = "https://geocoding-api.open-meteo.com/v1/search?count=6&language=" + L.Lang + "&format=json&name=" + Uri.EscapeDataString(text);
        var json = JsonNode.Parse(await Http.GetStringAsync(url))!;
        var list = new List<Place>();
        foreach (var r in json["results"]?.AsArray() ?? new JsonArray())
        {
            if (r == null) continue;
            var detail = string.Join(", ", new[] { (string?)r["admin1"], (string?)r["country"] }.Where(s => !string.IsNullOrEmpty(s)));
            list.Add(new Place((string)r["name"]!, detail, (double)r["latitude"]!, (double)r["longitude"]!));
        }
        return list;
    }

    /// <summary>A dark dialog: type a city, pick it from Open-Meteo's matches.</summary>
    void ChooseCity()
    {
        var w = Ui.Dialog(Host, L.T("Ciudad del tiempo"), 420);
        var box = new TextBox { Text = City };
        var search = new Button { Content = L.T("Buscar"), MinWidth = 80, Margin = new Thickness(8, 0, 0, 0), IsDefault = true };
        var row = new DockPanel { Children = { search, box } };
        DockPanel.SetDock(search, Dock.Right);
        var status = Ui.Label("", 10);
        var results = new StackPanel { Margin = new Thickness(0, 4, 0, 0) };
        Place? picked = null;

        async void Run()
        {
            var text = box.Text.Trim();
            if (text.Length < 2) return;
            results.Children.Clear();
            status.Text = L.T("Buscando…");
            try
            {
                var places = await Search(text);
                status.Text = places.Count == 0 ? L.T("No se ha encontrado ninguna ciudad con ese nombre.") : L.T("Elige una:");
                foreach (var p in places)
                {
                    var name = new TextBlock { Text = p.Name, FontSize = 13.5, FontWeight = FontWeights.SemiBold };
                    var detail = new TextBlock { Text = p.Detail, FontSize = 12, Foreground = Ui.Res("FgDim") };
                    var item = new Button
                    {
                        Content = new StackPanel { Children = { name, detail } }, HorizontalContentAlignment = HorizontalAlignment.Left,
                        Margin = new Thickness(0, 0, 0, 6), Padding = new Thickness(12, 6, 12, 7),
                    };
                    item.Click += (_, _) => { picked = p; w.DialogResult = true; };
                    results.Children.Add(item);
                }
            }
            catch (Exception ex) { status.Text = L.F("No se pudo buscar: {0}", ex.Message); }
        }
        search.Click += (_, _) => Run();
        // Enter searches; "Cerrar" only closes (also with Esc)
        var buttons = Ui.Buttons(w, L.T("Cerrar"), cancelText: null);
        foreach (var b in buttons.Children.OfType<Button>()) { b.IsDefault = false; b.IsCancel = true; }
        Ui.Chrome(w, new StackPanel
        {
            Margin = new Thickness(20, 16, 20, 18),
            Children = { Ui.Label(L.T("Nombre de la ciudad")), row, status, results, buttons },
        });
        w.Loaded += (_, _) => { box.Focus(); box.SelectAll(); };
        if (w.ShowDialog() != true || picked == null) return;
        Set("lat", picked.Lat, save: false);
        Set("lon", picked.Lon, save: false);
        Set("city", picked.Name);
        _error = null;
        Rebuild();
    }

    public override void FillMenu(ContextMenu menu)
    {
        menu.Items.Add(Menus.Item(L.T("Cambiar ciudad…"), "\uE707", ChooseCity));
        if (HasPlace)
            menu.Items.Add(Menus.Item(L.T("Actualizar ahora"), "\uE72C", () => { _ = Load(); }));
    }

    // ================= WMO weather codes =================

    static string Deg(double v) => Math.Round(v).ToString("0", Shown) + "°";

    internal static Sky SkyOf(int code) => code switch
    {
        0 => Sky.Clear,
        1 or 2 => Sky.Partly,
        3 => Sky.Cloudy,
        45 or 48 => Sky.Fog,
        51 or 53 or 55 or 56 or 57 => Sky.Drizzle,
        61 or 63 or 65 or 66 or 67 or 80 or 81 or 82 => Sky.Rain,
        71 or 73 or 75 or 77 or 85 or 86 => Sky.Snow,
        95 or 96 or 99 => Sky.Storm,
        _ => Sky.Cloudy,
    };

    static string Describe(int code) => code switch
    {
        0 => L.T("Despejado"),
        1 => L.T("Casi despejado"),
        2 => L.T("Parcialmente nuboso"),
        3 => L.T("Nublado"),
        45 => L.T("Niebla"),
        48 => L.T("Niebla con escarcha"),
        51 => L.T("Llovizna débil"),
        53 => L.T("Llovizna"),
        55 => L.T("Llovizna intensa"),
        56 or 57 => L.T("Llovizna helada"),
        61 => L.T("Lluvia débil"),
        63 => L.T("Lluvia"),
        65 => L.T("Lluvia fuerte"),
        66 or 67 => L.T("Lluvia helada"),
        71 => L.T("Nieve débil"),
        73 => L.T("Nieve"),
        75 => L.T("Nieve intensa"),
        77 => L.T("Granizo fino"),
        80 => L.T("Chubascos débiles"),
        81 => L.T("Chubascos"),
        82 => L.T("Chubascos fuertes"),
        85 or 86 => L.T("Chubascos de nieve"),
        95 => L.T("Tormenta"),
        96 or 99 => L.T("Tormenta con granizo"),
        _ => "—",
    };

    /// <summary>--preview: a made-up afternoon in <paramref name="state"/>'s city.</summary>
    internal static void UseForPreview(WidgetState state, string city, double lat, double lon)
    {
        state.Settings["city"] = city;
        state.Settings["lat"] = lat;
        state.Settings["lon"] = lon;
        var now = DateTime.Now;
        var hour = new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0);
        int[] codes = [2, 2, 3, 61, 80, 3];
        double[] temps = [14.2, 13.6, 12.8, 11.9, 11.1, 10.4];
        int[] rain = [5, 10, 35, 70, 55, 25];
        var hours = Enumerable.Range(0, 6).Select(i => new Hour(hour.AddHours(i + 1), temps[i], codes[i], hour.AddHours(i + 1).Hour is >= 8 and < 18, rain[i])).ToList();
        Cache[FormattableString.Invariant($"{lat:0.###},{lon:0.###}")] = new Forecast(now, 14.6, 13.1, 62, 2, true, 14,
            16.2, 7.4, DateTime.Today.AddHours(8.42), DateTime.Today.AddHours(17.95), hours, now);
    }
}
