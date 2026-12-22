using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace MiWidgets;

/// <summary>
/// `MiWidgets --preview <folder>`: builds the main window (every page) and one card of every
/// widget off screen and saves them as PNG. Uses a throw-away config: never touches config.json.
/// </summary>
static class Preview
{
    public static void Run(string folder)
    {
        App.PreviewMode = true;
        Directory.CreateDirectory(folder);
        var app = Application.Current;
        var cfg = new AppConfig();
        foreach (var kind in Catalog.All) cfg.Widgets.Add(new WidgetState { Kind = kind.Id });
        var note = cfg.Widgets.First(w => w.Kind == "notes");
        note.Settings["text"] = "Comprar pilas para el mando\nLlamar a Marta el martes\n\nIdeas de widgets: pomodoro, fase lunar, portapapeles…";
        cfg.Widgets.Add(new WidgetState { Kind = "notes", Topmost = true });
        cfg.Widgets.Last().Settings["title"] = "PENDIENTES";
        cfg.Widgets.Add(new WidgetState { Kind = "soundboard", Settings = { ["folder"] = "Memes" } });
        cfg.Widgets.First(w => w.Kind == "clock").Settings["seconds"] = true;
        Sounds.Soundboard.UseForPreview(FakeBoard());
        var (tree, values) = FakePc();
        Monitor.SensorHub.UseForPreview(new Monitor.MonitorConfig(), tree, values);
        SeedLongHistory();
        WeatherWidget.UseForPreview(cfg.Widgets.First(w => w.Kind == "weather"), "Murcia", 37.987, -1.13);
        // a second graph: one sensor, big number
        cfg.Widgets.Add(new WidgetState { Kind = "sensorgraph", Settings = { ["sensors"] = "/gpu-nvidia/0/load/0", ["minutes"] = 5 } });
        Media.MediaHub.UseForPreview(new Media.NowPlaying("Spotify.exe", "Spotify", "Noches de verano en la azotea", "Carmen Vidal",
            "Mediterráneo", FakeCover(), true, true, true, true, true,
            TimeSpan.FromSeconds(83), TimeSpan.FromSeconds(227), DateTime.UtcNow, 1.0));
        Calc.Rates.UseForPreview();
        var calc = new WidgetState { Kind = "calculator" };
        calc.Settings["history"] = new System.Text.Json.Nodes.JsonArray(
            new System.Text.Json.Nodes.JsonObject { ["line"] = "1.250 * 1,21", ["text"] = "1.512,5", ["copy"] = "1512,5", ["n"] = 1512.5 },
            new System.Text.Json.Nodes.JsonObject { ["line"] = "5 GB en MB", ["text"] = "5.120 MB", ["copy"] = "5120", ["n"] = 5120 },
            new System.Text.Json.Nodes.JsonObject { ["line"] = "días hasta 15/03", ["text"] = "85 días", ["copy"] = "85", ["n"] = 85 });
        cfg.Widgets.Add(calc);
        cfg.Widgets.Add(new WidgetState { Kind = "calculator", Settings = { ["keypad"] = false } });
        Tasks.TaskStore.UseForPreview(FakeTasks());
        Tasks.TaskStore.SetGroupColor("acme", "azul");
        cfg.Widgets.Add(new WidgetState { Kind = "tasks", Settings = { ["group"] = "acme", ["showDone"] = true } });
        var (calendars, events) = FakeAgenda();
        Agenda.AgendaHub.UseForPreview(calendars, events);

        var widgets = new WidgetManager(cfg);
        var main = new MainWindow(cfg, widgets) { ShowActivated = false, Width = 980, Height = 680 };
        main.WindowStartupLocation = WindowStartupLocation.Manual;
        main.Left = -30000;
        main.Top = -30000;
        main.Show();
        widgets.Start();
        foreach (var s in cfg.Widgets)
            if (widgets.HostOf(s) is { } h) { h.Left = -30000; h.Top = -30000; }

        // let the first layout and the clock tick happen
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            try
            {
                var calcs = cfg.Widgets.Where(w => w.Kind == "calculator").Select(w => widgets.HostOf(w)?.Widget).OfType<CalculatorWidget>().ToList();
                if (calcs.Count == 3) { calcs[0].Type("(1.250 + 380) * 3"); calcs[2].Type("100 USD en EUR"); }
                foreach (var page in new[] { "gallery", "tools", "themes", "settings" })
                {
                    main.ShowAndActivate(page);
                    main.UpdateLayout();
                    Save(Render((FrameworkElement)main.Content, Ui.Res("Bg"), 0, 1), Path.Combine(folder, $"preview-main-{page}.png"));
                }
                int i = 0;
                foreach (var s in cfg.Widgets)
                {
                    if (widgets.HostOf(s) is not { } h) continue;
                    h.UpdateLayout();
                    Save(Render(h, new SolidColorBrush(Color.FromRgb(0x2A, 0x3A, 0x4A)), 28, h.Opacity),
                        Path.Combine(folder, $"preview-widget-{i++}-{s.Kind}.png"));
                }
                // the task edit dialog
                if (cfg.Widgets.FirstOrDefault(w => w.Kind == "tasks") is { } ts && widgets.HostOf(ts)?.Widget is TasksWidget tw)
                {
                    void Shot(Window d, string name)
                    {
                        d.WindowStartupLocation = WindowStartupLocation.Manual;
                        d.ShowActivated = false;
                        d.Left = -30000;
                        d.Show();
                        d.UpdateLayout();
                        Save(Render((FrameworkElement)d.Content, Ui.Res("Bg"), 0, 1), Path.Combine(folder, name));
                        d.Close();
                    }
                    Shot(tw.EditDialog(Tasks.TaskStore.All[1]).Window, "preview-tasks-edit.png");
                    // the colour row of the task menu, laid out like the menu (never opened: a popup would show on screen)
                    var items = new System.Windows.Controls.StackPanel { Width = 330 };
                    items.Children.Add(TasksWidget.ColorMenuItem(new System.Windows.Controls.ContextMenu(), "azul", _ => { }, ""));
                    items.Children.Add(Menus.Item("Editar…", "\uE70F", () => { }));
                    items.Children.Add(Menus.Item("Marcar como hecha", "\uE73E", () => { }));
                    var menuSheet = new System.Windows.Controls.Border { Background = Ui.Res("Panel"), Padding = new Thickness(4), Child = items };
                    menuSheet.Measure(new Size(400, 400));
                    menuSheet.Arrange(new Rect(menuSheet.DesiredSize));
                    menuSheet.UpdateLayout();
                    Save(Render(menuSheet, Brushes.Transparent, 0, 1), Path.Combine(folder, "preview-tasks-menu.png"));
                }

                Sounds.Soundboard.Open();
                if (Sounds.Soundboard.Window is { } sb)
                {
                    sb.Left = -30000;
                    sb.UpdateLayout();
                    Save(Render((FrameworkElement)sb.Content, Ui.Res("Bg"), 0, 1), Path.Combine(folder, "preview-soundboard.png"));
                    sb.Close();
                }

                Monitor.SensorHub.OpenWindow();
                if (Monitor.SensorHub.Window is { } mw)
                {
                    mw.Left = -30000;
                    for (int k = 0; k < 2; k++)
                    {
                        mw.SelectHardware(k);
                        mw.UpdateLayout();
                        Save(Render((FrameworkElement)mw.Content, Ui.Res("Bg"), 0, 1), Path.Combine(folder, $"preview-monitor-{k}.png"));
                    }
                    var settings = new Monitor.MonitorSettings(mw).Window;
                    settings.WindowStartupLocation = WindowStartupLocation.Manual;
                    settings.ShowActivated = false;
                    settings.Left = -30000;
                    settings.Show();
                    settings.UpdateLayout();
                    Save(Render((FrameworkElement)settings.Content, Ui.Res("Bg"), 0, 1), Path.Combine(folder, "preview-monitor-settings.png"));
                    settings.Close();
                    mw.Close();
                }
                // the sensor widget in its other style
                Monitor.SensorHub.Config.WidgetStyle = "cards";
                Monitor.SensorHub.NotifyWidget();
                if (cfg.Widgets.FirstOrDefault(w => w.Kind == "hardware") is { } hs && widgets.HostOf(hs) is { } hh)
                {
                    hh.UpdateLayout();
                    Save(Render(hh, new SolidColorBrush(Color.FromRgb(0x2A, 0x3A, 0x4A)), 28, hh.Opacity),
                        Path.Combine(folder, "preview-widget-hardware-cards.png"));
                }
                Monitor.SensorHub.Config.WidgetStyle = "list";
                Monitor.SensorHub.NotifyWidget();

                // every theme, switched live like the user does: all widgets on one sheet, plus the Temas page
                foreach (var theme in Themes.All)
                {
                    Themes.Apply(theme.Id);
                    var sheet = new System.Windows.Controls.WrapPanel { Width = 1500, Background = new SolidColorBrush(Color.FromRgb(0x2A, 0x3A, 0x4A)) };
                    foreach (var s in cfg.Widgets)
                    {
                        if (widgets.HostOf(s) is not { } h) continue;
                        h.UpdateLayout();
                        var img = Render(h, Brushes.Transparent, 8, h.Opacity);
                        sheet.Children.Add(new System.Windows.Controls.Image { Source = img, Width = img.PixelWidth / 1.5, Height = img.PixelHeight / 1.5, VerticalAlignment = VerticalAlignment.Top });
                    }
                    sheet.Measure(new Size(1500, double.PositiveInfinity));
                    sheet.Arrange(new Rect(sheet.DesiredSize));
                    sheet.UpdateLayout();
                    Save(Render(sheet, Brushes.Transparent, 0, 1), Path.Combine(folder, $"preview-theme-{theme.Id}.png"));
                    main.ShowAndActivate("themes");
                    main.UpdateLayout();
                    Save(Render((FrameworkElement)main.Content, Ui.Res("Bg"), 0, 1), Path.Combine(folder, $"preview-main-themes-{theme.Id}.png"));
                }
            }
            catch (Exception ex) { File.WriteAllText(Path.Combine(folder, "preview-error.txt"), ex.ToString()); }
            app.Shutdown();
        };
        timer.Start();
    }

    /// <summary>An hour of made-up readings for the "Gráfica de sensores" widget.</summary>
    static void SeedLongHistory()
    {
        long now = DateTime.UtcNow.Ticks / Monitor.SensorView.BucketTicks;
        int i = 0;
        foreach (var s in Monitor.SensorHub.Sensors.Values)
        {
            float v0 = s.Value ?? 0;
            int seed = i++;
            var rnd = new Random(seed);
            bool load = s.Type == Monitor.SensorType.Load;
            s.SeedLong(Enumerable.Range(0, Monitor.SensorView.LongLength).Select(k =>
            {
                double wave = Math.Sin(k / 40.0 + seed) * 0.12 + Math.Sin(k / 9.0 + seed * 2) * 0.04 + (rnd.NextDouble() - 0.5) * (load ? 0.25 : 0.03);
                double burst = k is > 560 and < 640 ? (load ? 0.5 : 0.15) : 0; // a game a few minutes ago
                double v = Math.Max(0, v0 * (0.85 + wave + burst));
                return (now - Monitor.SensorView.LongLength + k, (float)(load ? Math.Min(100, v) : v));
            }));
        }
    }

    /// <summary>A to-do list like the user's desktop .txt files: some loose, some by client, one with a note, some done.</summary>
    static List<Tasks.TaskItem> FakeTasks()
    {
        var today = DateTime.Today;
        int order = 0;
        Tasks.TaskItem T(string text, string? group, int daysAgo, string note = "", int? due = null, int? doneDaysAgo = null, string? color = null) => new()
        {
            Color = color,
            Text = text, Group = group, Note = note, Created = today.AddDays(-daysAgo).AddHours(10), Order = order++,
            Due = due is { } d ? today.AddDays(d) : null, Done = doneDaysAgo is { } x ? today.AddDays(-x).AddHours(12) : null,
        };
        return
        [
            T("Enviar review del paper", null, 5, due: 0, color: "rojo"),
            T("Pagar el vado de la casa", null, 132, "Recibo del ayuntamiento, plazo voluntario hasta fin de mes."),
            T("Mirar plan de Google AI Pro", null, 2, color: "verde"),
            T("Reiniciar el ordenador de recepción", "acme", 4, due: 1),
            T("Copia de datos en su NAS", "acme", 17),
            T("Revisar las réplicas que fallan", "acme", 6, due: -2, color: "naranja"),
            T("Resto de clientes", "abb", 10, "Faltan: Pérez, Gómez y el almacén de la calle Mayor."),
            T("Sistema completo de impresión y conmutador VPN", "econatura", 160, color: "morado"),
            T("Visibilidad entre VM", "rome", 15),
            T("Desmontar netbird", "rome", 23, due: 9),
            T("Renovar el certificado SSL", "acme", 20, doneDaysAgo: 1),
            T("Llamar a la gestoría", null, 30, doneDaysAgo: 3),
        ];
    }

    /// <summary>A drawn album cover: a sunset over the sea.</summary>
    static ImageSource FakeCover()
    {
        var g = new DrawingGroup();
        g.Children.Add(new GeometryDrawing(new LinearGradientBrush(Color.FromRgb(0x3B, 0x1F, 0x5C), Color.FromRgb(0xF0, 0x8A, 0x5D), 90), null, new RectangleGeometry(new Rect(0, 0, 100, 100))));
        g.Children.Add(new GeometryDrawing(new SolidColorBrush(Color.FromRgb(0xFF, 0xD2, 0x7A)), null, new EllipseGeometry(new Point(50, 64), 22, 22)));
        g.Children.Add(new GeometryDrawing(new LinearGradientBrush(Color.FromRgb(0x1D, 0x4E, 0x7A), Color.FromRgb(0x0E, 0x22, 0x3A), 90), null, new RectangleGeometry(new Rect(0, 66, 100, 34))));
        var img = new DrawingImage(g);
        img.Freeze();
        return img;
    }

    /// <summary>A small board with the Windows system sounds, some of them favourites.</summary>
    static Sounds.SoundboardConfig FakeBoard()
    {
        var media = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Media");
        var files = Directory.Exists(media) ? Directory.GetFiles(media, "*.wav").OrderBy(f => f).Take(14).ToArray() : [];
        var cfg = new Sounds.SoundboardConfig { Rows = 4, Columns = 6, LastFolder = "Sistema" };
        var system = new Sounds.Folder { Name = "Sistema" };
        for (int i = 0; i < files.Length; i++)
            system.Sounds.Add(new Sounds.Sound
            {
                Name = Path.GetFileNameWithoutExtension(files[i]).Replace("Windows ", ""), AudioPath = files[i],
                Row = i / 6, Col = i % 6, Favorite = i % 3 == 0,
            });
        system.Sounds.Add(new Sounds.Sound { Name = "Falta el archivo", AudioPath = @"C:\no\existe.mp3", Row = 3, Col = 0, Favorite = true });
        cfg.Folders.Add(system);
        cfg.Folders.Add(new Sounds.Folder { Name = "Memes" });
        return cfg;
    }

    /// <summary>A made-up week around now: something running, later today, the coming days, a birthday.</summary>
    static (List<Agenda.CalendarInfo>, List<Agenda.CalendarEvent>) FakeAgenda()
    {
        var work = new Agenda.CalendarInfo("cal-1", "Calendario", Agenda.AgendaModel.ColorFor("#378ADD", 0));
        var home = new Agenda.CalendarInfo("cal-2", "Casa", Agenda.AgendaModel.ColorFor("#1D9E75", 1));
        var birthdays = new Agenda.CalendarInfo("cal-3", "Cumpleaños", Agenda.AgendaModel.ColorFor("#D4537E", 4));
        var today = DateTime.Today;
        var now = DateTime.Now;
        var events = new List<Agenda.CalendarEvent>();
        void Timed(Agenda.CalendarInfo c, string subject, DateTime start, double hours, string place = "") =>
            events.Add(new(c.Id, c.Color, subject, false, start, start.AddHours(hours), start.Date, start.AddHours(hours).AddTicks(-1).Date, "https://outlook.live.com/calendar/item", place));
        void AllDay(Agenda.CalendarInfo c, string subject, DateTime day, int days = 1) =>
            events.Add(new(c.Id, c.Color, subject, true, null, null, day, day.AddDays(days - 1), "", ""));
        var hour = new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0);
        Timed(work, "Revisión del proyecto", hour.AddHours(-3), 1);
        Timed(work, "Reunión de equipo", hour.AddMinutes(-15), 1, "https://teams.microsoft.com/l/meetup-join/x");
        Timed(home, "Recoger el paquete", hour.AddHours(2), 0.5, "Correos");
        Timed(home, "Cena con Lucía", today.AddDays(1).AddHours(21), 2, "La Tagliatella");
        AllDay(birthdays, "Cumpleaños de Marta", today.AddDays(2));
        Timed(work, "Dentista", today.AddDays(3).AddHours(17.5), 1, "Clínica Dental Sur");
        Timed(work, "Entrega del informe", today.AddDays(4).AddHours(10), 1);
        AllDay(home, "Viaje a Granada", today.AddDays(5), 3);
        Timed(home, "Partido de pádel", today.AddDays(9).AddHours(19), 1.5);
        Timed(work, "Formación", today.AddDays(-6).AddHours(9), 3);
        AllDay(birthdays, "Cumpleaños de Javi", today.AddDays(-11));
        return ([work, home, birthdays], events);
    }

    /// <summary>A made-up PC for the monitor: values move a little over time.</summary>
    static (List<Monitor.HardwareDto>, Func<int, float?[]>) FakePc()
    {
        var tree = new List<Monitor.HardwareDto>();
        var baseValues = new List<float>();
        Monitor.HardwareDto Hw(string id, string name, string type, bool isVirtual = false)
        {
            var h = new Monitor.HardwareDto { Id = id, Name = name, Type = type, Virtual = isVirtual };
            tree.Add(h);
            return h;
        }
        void S(Monitor.HardwareDto h, string id, string name, string type, float value, string? sub = null)
        {
            h.Sensors.Add(new Monitor.SensorDto { Id = h.Id + id, Name = name, Type = type, Index = h.Sensors.Count, Hardware = sub ?? h.Name });
            baseValues.Add(value);
        }
        var cpu = Hw("/amdcpu/0", "AMD Ryzen 7 5800X", "Cpu");
        S(cpu, "/temperature/2", "Core (Tctl/Tdie)", "Temperature", 61);
        S(cpu, "/temperature/3", "CCD1 (Tdie)", "Temperature", 58);
        S(cpu, "/load/0", "CPU Total", "Load", 23);
        for (int i = 1; i <= 4; i++) S(cpu, $"/load/{i}", $"CPU Core #{i}", "Load", 10 + i * 9);
        for (int i = 1; i <= 4; i++) S(cpu, $"/clock/{i}", $"Core #{i}", "Clock", 4400 + i * 37);
        S(cpu, "/power/0", "Package", "Power", 64);
        S(cpu, "/voltage/0", "Core (SVI2 TFN)", "Voltage", 1.31f);
        var gpu = Hw("/gpu-nvidia/0", "NVIDIA GeForce RTX 3070", "GpuNvidia");
        S(gpu, "/temperature/0", "GPU Core", "Temperature", 83);
        S(gpu, "/temperature/2", "GPU Hot Spot", "Temperature", 95);
        S(gpu, "/load/0", "GPU Core", "Load", 94);
        S(gpu, "/load/3", "GPU Memory", "Load", 41);
        S(gpu, "/clock/0", "GPU Core", "Clock", 1905);
        S(gpu, "/fan/0", "GPU Fan 1", "Fan", 1730);
        S(gpu, "/control/0", "GPU Fan 1", "Control", 58);
        S(gpu, "/power/0", "GPU Package", "Power", 212);
        var ram = Hw("/ram", "Memoria genérica", "Memory");
        S(ram, "/load/0", "Memory", "Load", 47);
        S(ram, "/data/0", "Memory Used", "Data", 15.1f * 1024 * 1024 * 1024);
        var disk = Hw("/nvme/0", "Samsung SSD 980 PRO 1TB", "Storage");
        S(disk, "/temperature/0", "Composite Temperature", "Temperature", 42);
        S(disk, "/load/30", "Used Space", "Load", 71);
        var net = Hw("/nic/%7Bvirtual%7D", "vEthernet (Default Switch)", "Network", isVirtual: true);
        S(net, "/throughput/7", "Download Speed", "Throughput", 1200);

        float?[] Values(int t) => baseValues.Select((v, i) => (float?)(v * (1 + 0.06 * Math.Sin(t / 3.0 + i)))).ToArray();
        return (tree, Values);
    }

    static BitmapSource Render(FrameworkElement e, Brush backdrop, double margin, double opacity)
    {
        const double scale = 1.5;
        double w = e.ActualWidth + 2 * margin, h = e.ActualHeight + 2 * margin;
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            dc.DrawRectangle(backdrop, null, new Rect(0, 0, w, h));
            dc.PushOpacity(opacity);
            dc.DrawRectangle(new VisualBrush(e), null, new Rect(margin, margin, e.ActualWidth, e.ActualHeight));
            dc.Pop();
        }
        var bmp = new RenderTargetBitmap((int)(w * scale), (int)(h * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        bmp.Render(dv);
        return bmp;
    }

    static void Save(BitmapSource bmp, string path)
    {
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using var f = File.Create(path);
        enc.Save(f);
    }
}
