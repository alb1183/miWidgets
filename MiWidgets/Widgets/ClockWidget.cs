using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;

namespace MiWidgets;

/// <summary>
/// Clock in MiAgenda's layout: weekday in coral with the ISO week chip, the time as the big light
/// number (the date's place there) and the full date below.
/// </summary>
sealed class ClockWidget : Widget
{
    public static readonly WidgetKind Kind = new("clock", "Reloj", "Hora y fecha grandes, con la semana del año.", "\uE823", 280, () => new ClockWidget());

    static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-ES");
    readonly DispatcherTimer _timer = new(DispatcherPriority.Render);
    Action? _paint;

    public ClockWidget()
    {
        _timer.Tick += (_, _) => Tick();
    }

    bool Seconds => Get("seconds", false);
    bool Hour12 => Get("hour12", false);

    public override UIElement Build()
    {
        var (header, label, chip) = Header("", chip: "");

        var time = Bright(new TextBlock { FontSize = 52, FontFamily = F("DisplayLight") });
        Typography.SetNumeralAlignment(time, FontNumeralAlignment.Tabular);
        var secs = new TextBlock
        {
            FontSize = 20, FontFamily = F("Display"), Foreground = R("NightSecondary"),
            Margin = new Thickness(6, 0, 0, 11), VerticalAlignment = VerticalAlignment.Bottom,
        };
        Typography.SetNumeralAlignment(secs, FontNumeralAlignment.Tabular);
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, -4), Children = { time, secs } };

        var date = T(16, "NightSecondary", "Display");

        _paint = () =>
        {
            var now = DateTime.Now;
            label.Text = now.ToString("dddd", Es).ToUpper(Es);
            chip.Text = "S" + ISOWeek.GetWeekOfYear(now);
            time.Text = Hour12 ? now.ToString("h:mm", Es) : now.ToString("HH:mm", Es);
            secs.Text = Seconds ? now.ToString("ss", Es) : Hour12 ? (now.Hour < 12 ? "a. m." : "p. m.") : "";
            secs.Visibility = secs.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            date.Text = now.ToString("d 'de' MMMM 'de' yyyy", Es);
        };
        _paint();
        Tick();
        return new StackPanel { Children = { header, row, date } };
    }

    void Tick()
    {
        _paint?.Invoke();
        // wake up just after the next second (or minute) starts, so the clock never lags
        var now = DateTime.Now;
        var next = Seconds ? 1000 - now.Millisecond : (60 - now.Second) * 1000 - now.Millisecond;
        _timer.Interval = TimeSpan.FromMilliseconds(next + 15);
        _timer.Start();
    }

    public override void FillMenu(ContextMenu menu)
    {
        menu.Items.Add(Menus.Check("Mostrar segundos", Seconds, () => { Set("seconds", !Seconds); Rebuild(); }));
        menu.Items.Add(Menus.Check("Formato de 12 horas", Hour12, () => { Set("hour12", !Hour12); Rebuild(); }));
    }

    public override void Dispose() => _timer.Stop();
}
