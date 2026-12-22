using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace MiWidgets;

/// <summary>
/// A kind of widget, as listed in the gallery. Adding it to the desktop calls <see cref="Create"/>
/// and puts the result in a <see cref="WidgetHost"/> card.
/// </summary>
public sealed record WidgetKind(string Id, string Name, string Description, string Icon, double Width, Func<Widget> Create)
{
    /// <summary>The user can resize the card with the corner grip; <see cref="Height"/> is its first height.</summary>
    public bool Resizable { get; init; }
    public double Height { get; init; }
    public double MinWidth { get; init; } = 180;
    public double MinHeight { get; init; } = 120;
    /// <summary>Only one copy on the desktop.</summary>
    public bool Single { get; init; }
}

/// <summary>Every widget the gallery offers, in gallery order. Add new kinds here.</summary>
static class Catalog
{
    public static readonly IReadOnlyList<WidgetKind> All =
    [
        ClockWidget.Kind,
        NotesWidget.Kind,
        SoundboardWidget.Kind,
        HardwareWidget.Kind,
        SensorGraphWidget.Kind,
        AgendaWidget.Kind,
        MonthWidget.Kind,
        WeatherWidget.Kind,
        NetworkWidget.Kind,
        MediaWidget.Kind,
        TasksWidget.Kind,
        CalculatorWidget.Kind,
    ];

    public static WidgetKind? Find(string id) => All.FirstOrDefault(k => k.Id == id);
}

/// <summary>
/// Base class of a widget: it builds the content of its card, may add items to the card's menu,
/// and keeps its options in <see cref="WidgetState.Settings"/>. The card itself (Noche frame,
/// dragging, "Fijar encima", "Quitar") belongs to <see cref="WidgetHost"/>.
/// </summary>
public abstract class Widget : IDisposable
{
    public WidgetState State { get; internal set; } = null!;
    internal WidgetHost? Host { get; set; }

    /// <summary>The content of the card. Called again by <see cref="Rebuild"/>.</summary>
    public abstract UIElement Build();

    /// <summary>Items at the top of the card's right-click menu (the host adds its own below).</summary>
    public virtual void FillMenu(ContextMenu menu) { }

    public virtual void Dispose() { }

    protected void Rebuild() => Host?.Rebuild();
    protected static void Save() => App.SaveConfig();

    protected T Get<T>(string key, T fallback)
    {
        try { if (State.Settings[key] is JsonNode n) return n.GetValue<T>(); }
        catch (Exception) { }
        return fallback;
    }

    protected void Set<T>(string key, T value, bool save = true)
    {
        State.Settings[key] = JsonValue.Create(value);
        if (save) Save();
    }

    // ---- look: MiAgenda "Noche" ----

    protected static Brush R(string key) => (Brush)Application.Current.FindResource(key);
    protected static FontFamily F(string key) => (FontFamily)Application.Current.FindResource(key);

    /// <summary>A big number or title: the theme's brightest ink, with the neon halo in glowing themes.</summary>
    protected static TextBlock Bright(TextBlock t, bool hot = false)
    {
        t.Foreground = R(hot ? "NightRed" : "NightBright");
        t.Effect = hot ? null : Themes.TextGlow();
        return t;
    }

    /// <summary>A colour of the current theme (e.g. "NightGold"), for charts and mixes.</summary>
    protected static Color Col(string key) => Themes.Current[key];

    protected static TextBlock T(double size, string brush = "NightText", string font = "TextFont", FontWeight? weight = null) => new()
    {
        FontSize = size, Foreground = R(brush), FontFamily = F(font),
        FontWeight = weight ?? FontWeights.Normal, TextTrimming = TextTrimming.CharacterEllipsis,
    };

    /// <summary>MiAgenda's gold button (dark ink on gold), e.g. "Iniciar sesión".</summary>
    protected static Border GoldButton(string text, Action click)
    {
        var label = T(13.5, "NightText", "TextFont", FontWeights.SemiBold);
        label.Foreground = R("NightInk");
        label.Text = text;
        var b = new Border
        {
            Background = R("NightGold"), CornerRadius = new CornerRadius(8), Padding = new Thickness(16, 6, 16, 7),
            HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 10, 0, 0), Cursor = Cursors.Hand, Child = label,
        };
        Clickable(b, click);
        return b;
    }

    /// <summary>Acts on click without starting the card's drag.</summary>
    protected static void Clickable(FrameworkElement e, Action click)
    {
        e.MouseLeftButtonDown += (_, ev) => ev.Handled = true;
        e.MouseLeftButtonUp += (_, ev) => { ev.Handled = true; click(); };
    }

    /// <summary>MiAgenda's header: coral small capitals ("DOMINGO") and an optional grey chip ("S51").</summary>
    protected static (DockPanel Panel, TextBlock Label, TextBlock Chip) Header(string label, string? chip = null)
    {
        var text = T(13, "NightRed", "TextFont", FontWeights.SemiBold);
        text.Text = label;
        text.VerticalAlignment = VerticalAlignment.Center;
        var chipText = T(12, "NightSecondary", "SmallFont", FontWeights.SemiBold);
        chipText.Text = chip ?? "";
        var chipBorder = new Border
        {
            CornerRadius = new CornerRadius(10), Background = R("NightHairline"),
            Padding = new Thickness(8, 1, 8, 2), Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
            Child = chipText, Visibility = chip == null ? Visibility.Collapsed : Visibility.Visible,
        };
        var panel = new DockPanel { Height = 24, LastChildFill = false };
        panel.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children = { text, chipBorder } });
        return (panel, text, chipText);
    }
}

static class Menus
{
    public static MenuItem Item(string text, string icon, Action click)
    {
        var item = new MenuItem { Header = text, Tag = icon };
        item.Click += (_, _) => click();
        return item;
    }

    /// <summary>A toggle: shows a check glyph when on.</summary>
    public static MenuItem Check(string text, bool on, Action click) => Item(text, on ? "\uE73E" : "", click);
}
