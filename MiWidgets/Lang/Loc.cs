using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Markup;

namespace MiWidgets;

/// <summary>
/// Interface language. The Spanish text is the key: <c>L.T("Ajustes")</c> gives "Settings" in
/// English. Translations live in the <see cref="Tx"/> partial class (one file per area under
/// Lang\, each with one or more <c>(string Es, string En, string Fr)[]</c> fields); a text with no
/// translation is shown in Spanish. The language is chosen once at start-up (config.json
/// "Language": "" follows Windows); changing it in Settings restarts the app.
/// </summary>
static class L
{
    public static readonly string[] Supported = { "es", "en", "fr" };

    /// <summary>"es", "en" or "fr".</summary>
    public static string Lang { get; private set; } = "es";

    /// <summary>Culture for dates and numbers shown to the user (Windows' own if it is in the same language).</summary>
    public static CultureInfo Culture { get; private set; } = CultureInfo.GetCultureInfo("es-ES");

    public static bool Es => Lang == "es";

    static Dictionary<string, string> _map = new();

    /// <summary>The language Windows is in, if supported; English otherwise.</summary>
    // Windows' own cultures, read before Init replaces the thread cultures (field order matters)
    static readonly CultureInfo SystemUI = CultureInfo.CurrentUICulture;
    static readonly CultureInfo SystemFormats = CultureInfo.CurrentCulture;

    public static string SystemLang { get; } =
        Supported.Contains(SystemUI.TwoLetterISOLanguageName) ? SystemUI.TwoLetterISOLanguageName : "en";

    /// <summary>Name of each language in itself, for the selector.</summary>
    public static string NativeName(string lang) => lang switch
    {
        "es" => "Español",
        "en" => "English",
        "fr" => "Français",
        _ => lang,
    };

    /// <param name="setting">config.json "Language": "es", "en", "fr" or ""/null (Windows' language).</param>
    public static void Init(string? setting)
    {
        Lang = Supported.Contains(setting) ? setting! : SystemLang;
        var sys = SystemFormats;
        Culture = sys.TwoLetterISOLanguageName == Lang ? sys : CultureInfo.GetCultureInfo(Lang switch
        {
            "en" => "en-US",
            "fr" => "fr-FR",
            _ => "es-ES",
        });

        _map = new Dictionary<string, string>(StringComparer.Ordinal);
        if (Lang != "es")
        {
            foreach (var f in typeof(Tx).GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public))
            {
                if (f.GetValue(null) is not (string Es, string En, string Fr)[] rows) continue;
                foreach (var r in rows)
                {
                    var text = Lang == "en" ? r.En : r.Fr;
                    if (!string.IsNullOrEmpty(text)) _map[r.Es] = text;
                }
            }
        }

        CultureInfo.DefaultThreadCurrentCulture = Culture;
        CultureInfo.DefaultThreadCurrentUICulture = Culture;
        Thread.CurrentThread.CurrentCulture = Culture;
        Thread.CurrentThread.CurrentUICulture = Culture;
        try
        {
            FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
                new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(Culture.IetfLanguageTag)));
        }
        catch (ArgumentException) { } // already set (Init called twice)
    }

    /// <summary>The text in the interface language.</summary>
    public static string T(string es) => Lang == "es" || !_map.TryGetValue(es, out var t) ? es : t;

    /// <summary><see cref="T"/> + string.Format with the interface culture: <c>L.F("Hace {0} días", n)</c>.</summary>
    public static string F(string es, params object?[] args) => string.Format(Culture, T(es), args);

    /// <summary>Picks the singular or plural text: <c>L.N(n, "{0} tarea", "{0} tareas")</c>.</summary>
    public static string N(long n, string one, string many) => F(n == 1 ? one : many, n);

    /// <summary>For tools\loc-check: every Spanish key and whether it has an English and a French text.</summary>
    public static IEnumerable<(string Es, string En, string Fr)> AllRows() =>
        typeof(Tx).GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
            .Select(f => f.GetValue(null)).OfType<(string, string, string)[]>().SelectMany(r => r);
}

/// <summary>Translations, split by area in Lang\Tx.*.cs.</summary>
static partial class Tx { }

/// <summary>XAML: <c>Text="{l:T 'Ocultar widgets'}"</c> (with xmlns:l="clr-namespace:MiWidgets").</summary>
[MarkupExtensionReturnType(typeof(string))]
public class TExtension : MarkupExtension
{
    public TExtension() { }
    public TExtension(string text) => Text = text;

    [ConstructorArgument("text")]
    public string Text { get; set; } = "";

    public override object ProvideValue(IServiceProvider serviceProvider) => L.T(Text);
}
