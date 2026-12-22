using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using MiWidgets.Agenda;

namespace MiWidgets;

/// <summary>
/// What the Agenda and Mes widgets share: the Microsoft account (sign-in card, menu), a timer so
/// "Ahora" and "Hoy" stay true, and MiAgenda's event rows.
/// </summary>
abstract class CalendarWidget : Widget
{
    readonly DispatcherTimer _timer = new();
    bool _subscribed;

    protected CalendarWidget()
    {
        _timer.Tick += (_, _) => { Minute(); Arm(); };
    }

    void Arm()
    {
        var now = DateTime.Now;
        _timer.Interval = TimeSpan.FromMilliseconds((60 - now.Second) * 1000 - now.Millisecond + 50);
        _timer.Start();
    }

    /// <summary>Called at the start of every minute.</summary>
    protected virtual void Minute() => Rebuild();

    void OnChanged() => Rebuild();

    public sealed override UIElement Build()
    {
        if (!_subscribed)
        {
            _subscribed = true;
            AgendaHub.Changed += OnChanged;
            AgendaHub.Start();
            Arm();
        }
        return Content();
    }

    protected abstract UIElement Content();

    public override void Dispose()
    {
        _timer.Stop();
        AgendaHub.Changed -= OnChanged;
    }

    public override void FillMenu(ContextMenu menu) => AgendaHub.FillMenu(menu, Host);

    /// <summary>Signed out, signing in, loading or broken: a message (and the sign-in button) instead of events.</summary>
    protected UIElement? StatusPanel(IReadOnlyList<CalendarEvent>? events)
    {
        var status = AgendaHub.Status;
        if (status == AgendaStatus.SignedOut)
        {
            var panel = new StackPanel { Margin = new Thickness(0, 6, 0, 2) };
            panel.Children.Add(Note(L.T("Inicia sesión con tu cuenta de Microsoft para ver tu calendario de Outlook.")));
            panel.Children.Add(GoldButton(L.T("Iniciar sesión"), () => AgendaHub.SignIn(Host)));
            return panel;
        }
        if (events != null) return null;
        return Note(status switch
        {
            AgendaStatus.Offline => L.T("Sin conexión. Se volverá a intentar en un minuto."),
            AgendaStatus.Error => L.T("No se pudo cargar tu calendario. Se volverá a intentar en un minuto."),
            AgendaStatus.SigningIn => L.T("Iniciando sesión…"),
            _ => L.T("Cargando…"),
        }, top: 6);
    }

    /// <summary>"Sin conexión · actualizado 10:32" under the events when the last load failed.</summary>
    protected static UIElement? OfflineFooter()
    {
        if (AgendaHub.Status is not (AgendaStatus.Offline or AgendaStatus.Error)) return null;
        var text = T(12, "NightMuted", "SmallFont");
        text.Margin = new Thickness(0, 10, 0, 0);
        text.Text = AgendaHub.UpdatedAt is { } at ? L.F("Sin conexión · actualizado {0:HH:mm}", at) : L.T("Sin conexión");
        return text;
    }

    protected static TextBlock Note(string text, double top = 0)
    {
        var t = T(13.5, "NightSecondary");
        t.TextWrapping = TextWrapping.Wrap;
        t.TextTrimming = TextTrimming.None;
        t.Margin = new Thickness(0, top, 0, 2);
        t.Text = text;
        return t;
    }

    protected static TextBlock DayLabel(string text, double top)
    {
        var t = T(12, "NightMuted", "SmallFont", FontWeights.SemiBold);
        t.Text = text.ToUpper(L.Culture);
        t.Margin = new Thickness(0, top, 0, 4);
        return t;
    }

    /// <summary>A hover background for rows and day cells.</summary>
    protected static void Hover(Border b, Brush? normal = null)
    {
        normal ??= Brushes.Transparent;
        b.Background = normal;
        b.MouseEnter += (_, _) => b.Background = R("NightHover");
        b.MouseLeave += (_, _) => b.Background = normal;
    }

    /// <summary>An event row: calendar dot, subject, and the time (or the day) on the right.</summary>
    protected Border EventRow(CalendarEvent e, DateTime day, DateTime now, string? right = null)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var dot = new Ellipse { Width = 8, Height = 8, Fill = new SolidColorBrush(e.Color), Margin = new Thickness(2, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
        bool finished = e.Finished(now);
        var subject = T(14.5, finished ? "NightMuted" : "NightText");
        subject.Text = e.Subject.Length > 0 ? e.Subject : L.T("(Sin título)");
        subject.VerticalAlignment = VerticalAlignment.Center;
        var when = T(13, e.Running(now) ? "NightGold" : "NightSecondary", "SmallFont");
        when.Text = right ?? (e.Running(now) ? L.T("Ahora") : e.Clock(day));
        when.Margin = new Thickness(10, 0, 0, 0);
        when.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(subject, 1);
        Grid.SetColumn(when, 2);
        grid.Children.Add(dot);
        grid.Children.Add(subject);
        grid.Children.Add(when);
        var row = new Border { CornerRadius = new CornerRadius(6), Padding = new Thickness(4, 5, 6, 5), Margin = new Thickness(-4, 0, -6, 0), Child = grid, Cursor = Cursors.Hand };
        row.ToolTip = e.LineTwo(day, now) is var line && line.Length > 0 ? $"{subject.Text}\n{line}" : subject.Text;
        Hover(row);
        Clickable(row, () => AgendaHub.OpenOutlook(e.Link));
        row.ContextMenu = EventMenu(e);
        return row;
    }

    protected ContextMenu EventMenu(CalendarEvent e)
    {
        var menu = new ContextMenu();
        menu.Items.Add(new MenuItem());
        menu.Opened += (_, _) =>
        {
            menu.Items.Clear();
            menu.Items.Add(Menus.Item(L.T("Abrir en Outlook"), "\uE787", () => AgendaHub.OpenOutlook(e.Link)));
            if (e.Link.Length > 0) menu.Items.Add(Menus.Item(L.T("Abrir en el navegador"), "\uE774", () => AgendaHub.OpenInBrowser(e.Link)));
            menu.Items.Add(new Separator());
            Host?.FillMenu(menu, clear: false);
        };
        return menu;
    }

    /// <summary>"3 eventos más esta semana": opens Outlook.</summary>
    protected static TextBlock More(int count, bool week)
    {
        var t = T(13, "NightGold", "SmallFont");
        t.Text = week ? L.N(count, "{0} evento más esta semana", "{0} eventos más esta semana") : L.N(count, "{0} evento más", "{0} eventos más");
        t.Margin = new Thickness(0, 8, 0, 0);
        t.Cursor = Cursors.Hand;
        t.HorizontalAlignment = HorizontalAlignment.Left;
        Clickable(t, () => AgendaHub.OpenOutlook());
        return t;
    }
}

/// <summary>MiAgenda's Up Next card: the next event in big, then the rest of today and the coming week.</summary>
sealed class AgendaWidget : CalendarWidget
{
    public static readonly WidgetKind Kind = new("agenda", L.T("Agenda"),
        L.T("Tus próximos eventos del calendario de Outlook: lo siguiente en grande y el resto de la semana."), "\uE787", 300,
        () => new AgendaWidget());

    int Limit => Get("limit", 5);

    protected override UIElement Content()
    {
        var now = DateTime.Now;
        var today = now.Date;
        var body = new StackPanel();
        var (header, _, _) = Header(L.T("AGENDA"), Cap(today.ToString(L.T("ddd d MMM"), L.Culture).Replace(".", "")));
        body.Children.Add(header);

        var (from, to) = AgendaModel.UpNextRange(today);
        var events = AgendaHub.Events(from, to);
        if (StatusPanel(events) is { } status) { body.Children.Add(status); return body; }

        // today's events that are not over, then the next seven days
        var rows = new List<(CalendarEvent E, DateTime Day)>();
        foreach (var e in AgendaModel.On(events!, today).Where(e => !e.Finished(now))) rows.Add((e, today));
        for (int d = 1; d <= AgendaModel.UpNextDays; d++)
        {
            var day = today.AddDays(d);
            // a long event shows once, on its first day in the list
            foreach (var e in AgendaModel.On(events!, day).Where(e => !rows.Any(r => r.E == e))) rows.Add((e, day));
        }

        if (rows.Count == 0)
        {
            body.Children.Add(Note(L.T("Nada en los próximos siete días."), top: 6));
            if (OfflineFooter() is { } f0) body.Children.Add(f0);
            return body;
        }

        var (first, firstDay) = rows[0];
        if (firstDay != today) body.Children.Add(Note(L.T("No hay más eventos hoy."), top: 4));
        body.Children.Add(Featured(first, firstDay, now, today));

        var shown = rows.Skip(1).Take(Math.Max(0, Limit - 1)).ToList();
        DateTime? lastDay = firstDay;
        foreach (var (e, day) in shown)
        {
            if (day != lastDay) body.Children.Add(DayLabel(AgendaModel.DayTitle(day, today), lastDay == null ? 4 : 12));
            lastDay = day;
            body.Children.Add(EventRow(e, day, now));
        }
        int rest = rows.Count - 1 - shown.Count;
        if (rest > 0) body.Children.Add(More(rest, week: true));
        if (OfflineFooter() is { } f) body.Children.Add(f);
        return body;
    }

    /// <summary>The next (or running) event: tinted with its calendar's colour, subject in big.</summary>
    Border Featured(CalendarEvent e, DateTime day, DateTime now, DateTime today)
    {
        var running = e.Running(now);
        var kicker = T(12, running ? "NightGold" : "NightSecondary", "SmallFont", FontWeights.SemiBold);
        kicker.Text = running ? L.T("AHORA") : L.F("A CONTINUACIÓN · {0}", AgendaModel.DayTitle(day, today).ToUpper(L.Culture));
        var subject = T(19, "NightText", "Display", FontWeights.SemiBold);
        subject.Foreground = R("NightBright");
        subject.Text = e.Subject.Length > 0 ? e.Subject : L.T("(Sin título)");
        subject.TextWrapping = TextWrapping.Wrap;
        subject.MaxHeight = 52;
        subject.Margin = new Thickness(0, 3, 0, 2);
        var line = T(13.5, "NightSecondary");
        line.Text = running && e.End is { } end
            ? L.F("Hasta las {0:HH:mm}", end) + (e.Location.Length > 0 ? " · " + e.Location : "")
            : e.LineTwo(day, now);

        var tint = Color.FromArgb(0x30, e.Color.R, e.Color.G, e.Color.B);
        var card = new Border
        {
            Background = new SolidColorBrush(tint), CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 8, 0, 2),
            BorderBrush = new SolidColorBrush(e.Color), BorderThickness = new Thickness(3, 0, 0, 0),
            Padding = new Thickness(13, 10, 12, 11), Cursor = Cursors.Hand,
            Child = new StackPanel { Children = { kicker, subject, line } },
        };
        Clickable(card, () => AgendaHub.OpenOutlook(e.Link));
        card.ContextMenu = EventMenu(e);
        return card;
    }

    static string Cap(string s) => AgendaModel.Cap(s);

    public override void FillMenu(ContextMenu menu)
    {
        base.FillMenu(menu);
        if (AgendaHub.Status == AgendaStatus.SignedOut) return;
        var sub = new MenuItem { Header = L.T("Eventos a mostrar"), Tag = "\uE8FD" };
        foreach (var n in new[] { 3, 5, 8, 12 })
            sub.Items.Add(Menus.Check(n.ToString(CultureInfo.InvariantCulture), Limit == n, () => { Set("limit", n); Rebuild(); }));
        menu.Items.Add(sub);
    }
}

/// <summary>MiAgenda's month card: the month grid with coloured dots, and the chosen day's events below.</summary>
sealed class MonthWidget : CalendarWidget
{
    public static readonly WidgetKind Kind = new("month", L.T("Mes"),
        L.T("Calendario del mes con tus eventos de Outlook; pulsa un día para ver qué tienes."), "\uE8BF", 300,
        () => new MonthWidget());

    // weekday initials, Monday first
    static string Letters => L.T("LMXJVSD");
    DateTime _today = DateTime.Today;
    int _year = DateTime.Today.Year, _month = DateTime.Today.Month;
    DateTime _selected = DateTime.Today;

    /// <summary>Past midnight, move to the new day (and month) unless the user is browsing elsewhere.</summary>
    protected override void Minute()
    {
        if (DateTime.Today == _today) return;
        bool atToday = _selected == _today && _year == _today.Year && _month == _today.Month;
        _today = DateTime.Today;
        if (atToday) GoToday();
        else Rebuild();
    }

    void GoToday()
    {
        _today = DateTime.Today;
        (_year, _month, _selected) = (_today.Year, _today.Month, _today);
        Rebuild();
    }

    void Step(int months)
    {
        var first = new DateTime(_year, _month, 1).AddMonths(months);
        (_year, _month) = (first.Year, first.Month);
        _selected = first.Year == _today.Year && first.Month == _today.Month ? _today : first;
        Rebuild();
    }

    protected override UIElement Content()
    {
        var now = DateTime.Now;
        var body = new StackPanel();

        // title row: "Diciembre 2026", week chip, arrows
        var title = T(21, "NightText", "Display", FontWeights.SemiBold);
        title.Foreground = R("NightBright");
        title.Text = AgendaModel.MonthTitle(_year, _month);
        title.Cursor = Cursors.Hand;
        title.ToolTip = L.T("Ir a hoy");
        title.VerticalAlignment = VerticalAlignment.Center;
        Clickable(title, GoToday);
        var chipText = T(12, "NightSecondary", "SmallFont", FontWeights.SemiBold);
        chipText.Text = L.F("S{0}", ISOWeek.GetWeekOfYear(_selected));
        var chip = new Border
        {
            CornerRadius = new CornerRadius(10), Background = R("NightHairline"), Padding = new Thickness(8, 1, 8, 2),
            Margin = new Thickness(8, 0, 2, 0), VerticalAlignment = VerticalAlignment.Center, Child = chipText,
        };
        var arrows = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        arrows.Children.Add(chip);
        arrows.Children.Add(Arrow("\uE76B", L.T("Mes anterior"), () => Step(-1)));
        arrows.Children.Add(Arrow("\uE76C", L.T("Mes siguiente"), () => Step(1)));
        var top = new DockPanel { Margin = new Thickness(0, -2, -6, 8) };
        DockPanel.SetDock(arrows, Dock.Right);
        top.Children.Add(arrows);
        top.Children.Add(title);
        body.Children.Add(top);

        var (from, to) = AgendaModel.MonthGrid(_year, _month);
        var events = AgendaHub.Events(from, to);

        var letters = new UniformGrid { Columns = 7, Margin = new Thickness(0, 0, 0, 2) };
        foreach (var c in Letters)
        {
            var l = T(12, "NightMuted", "SmallFont", FontWeights.SemiBold);
            l.Text = c.ToString();
            l.HorizontalAlignment = HorizontalAlignment.Center;
            letters.Children.Add(l);
        }
        body.Children.Add(letters);

        var grid = new UniformGrid { Columns = 7 };
        for (var day = from; day < to; day = day.AddDays(1))
            grid.Children.Add(DayCell(day, events));
        body.Children.Add(grid);

        body.Children.Add(new Border { Height = 1, Background = R("NightHairline"), Margin = new Thickness(0, 10, 0, 8) });

        if (StatusPanel(events) is { } status) { body.Children.Add(status); return body; }

        body.Children.Add(DayLabel(_selected == _today ? L.F("Hoy · {0}", AgendaModel.LongDay(_selected)) : AgendaModel.LongDay(_selected), 0));
        var found = AgendaModel.On(events!, _selected).ToList();
        if (found.Count == 0) body.Children.Add(Note(L.T("Sin eventos")));
        int limit = Get("limit", 4);
        foreach (var e in found.Take(limit)) body.Children.Add(EventRow(e, _selected, now));
        if (found.Count > limit) body.Children.Add(More(found.Count - limit, week: false));
        if (OfflineFooter() is { } f) body.Children.Add(f);
        return body;
    }

    Button Arrow(string glyph, string tip, Action click)
    {
        var b = new Button
        {
            Content = glyph, ToolTip = tip, Style = (Style)Application.Current.FindResource("GhostButton"),
            Foreground = R("NightSecondary"), FontSize = 12, Width = 28, Height = 28,
        };
        b.Click += (_, _) => click();
        return b;
    }

    FrameworkElement DayCell(DateTime day, IReadOnlyList<CalendarEvent>? events)
    {
        bool inMonth = day.Month == _month;
        bool isToday = day == _today;
        bool selected = day == _selected;

        var number = T(14, inMonth ? "NightText" : "NightFaint", "TextFont", isToday ? FontWeights.SemiBold : FontWeights.Normal);
        number.Text = day.Day.ToString(CultureInfo.InvariantCulture);
        number.HorizontalAlignment = HorizontalAlignment.Center;
        number.VerticalAlignment = VerticalAlignment.Center;
        if (isToday) number.Foreground = R("NightInk");
        var disc = new Border
        {
            Width = 28, Height = 28, CornerRadius = new CornerRadius(14), HorizontalAlignment = HorizontalAlignment.Center,
            Background = isToday ? R("NightGold") : Brushes.Transparent,
            BorderBrush = selected && !isToday ? R("NightSecondary") : null, BorderThickness = new Thickness(selected && !isToday ? 1.2 : 0),
            Child = number,
        };

        var dots = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Height = 5, Margin = new Thickness(0, 2, 0, 0) };
        if (events != null)
        {
            var colors = AgendaModel.On(events, day).Select(e => e.Color).Distinct().Take(3);
            foreach (var c in colors)
                dots.Children.Add(new Ellipse { Width = 4.5, Height = 4.5, Margin = new Thickness(1.2, 0, 1.2, 0), Fill = new SolidColorBrush(inMonth ? c : Color.FromArgb(0x70, c.R, c.G, c.B)) });
        }

        var cell = new Border
        {
            CornerRadius = new CornerRadius(8), Padding = new Thickness(0, 3, 0, 3), Cursor = Cursors.Hand,
            Child = new StackPanel { Children = { disc, dots } },
        };
        Hover(cell);
        Clickable(cell, () =>
        {
            _selected = day;
            if (day.Month != _month || day.Year != _year) (_year, _month) = (day.Year, day.Month);
            Rebuild();
        });
        return cell;
    }

    public override void FillMenu(ContextMenu menu)
    {
        menu.Items.Add(Menus.Item(L.T("Ir a hoy"), "\uE8D1", GoToday));
        base.FillMenu(menu);
    }
}
