using System.Windows;
using System.Windows.Media;

namespace MiWidgets;

/// <summary>
/// A look for the whole app: the colours of the windows (Soundboard palette keys: Bg, Panel, Accent…),
/// the colours of the widget cards (MiAgenda keys: NightText, NightGold…) and a few style choices
/// (corner radius, border, neon glow, fonts). Missing window colours are derived from the others.
/// </summary>
sealed class ThemeDef
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string Description { get; init; } = "";
    /// <summary>Heading of the theme's block in the Temas page.</summary>
    public string Group { get; init; } = "OSCUROS";

    /// <summary>Resource key → colour. Brush keys get a SolidColorBrush; "NightCardColor" also a Color.</summary>
    public required Dictionary<string, Color> Colors { get; init; }

    /// <summary>Neon halo around every card and behind the big numbers; null: none.</summary>
    public Color? Glow { get; init; }
    public double GlowRadius { get; init; } = 20;
    public double GlowOpacity { get; init; } = 0.7;
    public double Corner { get; init; } = 12;
    public double BorderWidth { get; init; } = 1;
    /// <summary>Line colours of the charts (sensor graph, network), in order.</summary>
    public Color[] Series { get; init; } = [];
    /// <summary>Widget fonts; null keeps Segoe UI Variable.</summary>
    public string? Display { get; init; }
    public string? DisplayLight { get; init; }
    public string? Text { get; init; }
    public string? Small { get; init; }

    public Color this[string key] => Colors[key];
}

static class Themes
{
    static Color C(string hex) => (Color)ColorConverter.ConvertFromString(hex);
    static Color Mix(Color a, Color b, double t) => Color.FromRgb(
        (byte)Math.Round(a.R + (b.R - a.R) * t), (byte)Math.Round(a.G + (b.G - a.G) * t), (byte)Math.Round(a.B + (b.B - a.B) * t));

    /// <summary>Raised after a theme is applied; every widget and window repaints itself.</summary>
    public static event Action? Changed;

    public static ThemeDef Current { get; private set; } = null!;

    /// <summary>Builds a theme from "key=#hex" pairs, filling in the derived colours.</summary>
    static ThemeDef Make(string id, string name, string description, string colors,
                         Color? glow = null, double glowRadius = 20, double glowOpacity = 0.7,
                         double corner = 12, double border = 1, string? series = null,
                         string? display = null, string? displayLight = null, string? text = null, string? small = null,
                         string? group = null)
    {
        var d = new Dictionary<string, Color>();
        foreach (var pair in colors.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = pair.Split('=');
            d[kv[0]] = C(kv[1]);
        }
        void Default(string key, Func<Color> make) { if (!d.ContainsKey(key)) d[key] = make(); }
        // windows
        Default("Input", () => Mix(d["Bg"], Colors.Black, 0.18));
        Default("TileHover", () => Mix(d["Tile"], d["Fg"], 0.08));
        Default("Hover", () => d["Line"]);
        Default("AccentHover", () => Mix(d["Accent"], Colors.White, 0.15));
        Default("Danger", () => C("#C8455A"));
        Default("ButtonBg", () => Mix(d["Tile"], d["Fg"], 0.04));
        Default("Selected", () => Mix(d["Panel"], d["Accent"], 0.35));
        Default("BorderHover", () => Mix(d["Line"], d["Fg"], 0.14));
        Default("Track", () => Mix(d["Tile"], d["Fg"], 0.1));
        Default("ScrollThumbBg", () => Mix(d["Line"], d["Fg"], 0.14));
        Default("ScrollThumbHoverBg", () => Mix(d["Line"], d["Fg"], 0.28));
        Default("CaptionHover", () => Mix(d["Panel"], d["Fg"], 0.1));
        Default("GhostHover", () => Color.FromArgb(0x33, 0xFF, 0xFF, 0xFF));
        // widgets
        Default("NightBright", () => Colors.White);
        Default("NightInk", () => d["NightCard"]);
        Default("NightBorder", () => d["NightHairline"]);
        d["NightCardColor"] = d["NightCard"];

        var lines = series?.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(C).ToArray()
                    ?? [d["NightGold"], d["NightRed"], C("#9C8FF5"), C("#6CC4B0")];
        return new ThemeDef
        {
            Id = id, Name = name, Description = description, Group = group ?? L.T("OSCUROS"), Colors = d,
            Glow = glow, GlowRadius = glowRadius, GlowOpacity = glowOpacity, Corner = corner, BorderWidth = border,
            Series = lines, Display = display, DisplayLight = displayLight, Text = text, Small = small,
        };
    }

    public static readonly IReadOnlyList<ThemeDef> All =
    [
        Make("noche", L.T("Noche"), L.T("El de siempre: grafito, marfil, dorado y coral."),
            "Bg=#1C1C21 Panel=#24242B Line=#34343E Input=#17171C Tile=#2E2E38 TileHover=#3A3A46 Hover=#34343E " +
            "Accent=#7C6CF2 AccentHover=#8E80F5 Danger=#C8455A Fg=#ECECF1 FgDim=#9A9AA8 " +
            "ButtonBg=#32323C Selected=#3B3760 BorderHover=#4A4A56 Track=#3E3E4A ScrollThumbBg=#4A4A56 ScrollThumbHoverBg=#62626F CaptionHover=#3A3A45 " +
            "NightCard=#16161A NightText=#EDE9E3 NightSecondary=#A8A29A NightMuted=#726D67 NightFaint=#47433F " +
            "NightHairline=#2B2A2E NightHover=#232227 NightRed=#E8806F NightGold=#CDA869"),

        Make("medianoche", L.T("Medianoche"), L.T("Noche en azul tinta: marfil y dorado sobre marino."),
            "Bg=#141A26 Panel=#1A2232 Line=#2A3448 Tile=#222B3E Accent=#5B7BE0 Fg=#E8ECF4 FgDim=#94A0B8 " +
            "NightCard=#0F1420 NightText=#E9E6DF NightSecondary=#A3A9B6 NightMuted=#6B7385 NightFaint=#3E4556 " +
            "NightHairline=#232B3A NightHover=#182030 NightRed=#E8806F NightGold=#D9B56E",
            series: "#D9B56E #E8806F #7FA6F0 #6CC4B0"),

        Make("obsidiana", L.T("Obsidiana"), L.T("Casi negro puro, para pantallas OLED; ámbar y coral."),
            "Bg=#101012 Panel=#17171A Line=#26262B Tile=#1E1E22 Accent=#6E5CE0 Fg=#EDEDF0 FgDim=#8F8F99 " +
            "NightCard=#0A0A0B NightText=#E8E6E1 NightSecondary=#9C9993 NightMuted=#66635E NightFaint=#383633 " +
            "NightHairline=#1D1D20 NightHover=#141416 NightRed=#E8806F NightGold=#E0A84F",
            series: "#E0A84F #E8806F #9C8FF5 #6CC4B0"),

        Make("espresso", L.T("Espresso"), L.T("Café tostado, crema y caramelo."),
            "Bg=#1E1814 Panel=#272019 Line=#3A3027 Tile=#30281F Accent=#A8703F Fg=#F1E9DF FgDim=#A8998A " +
            "NightCard=#17120E NightText=#F0E6D8 NightSecondary=#B3A493 NightMuted=#7C6F62 NightFaint=#4A4038 " +
            "NightHairline=#2E2620 NightHover=#221B16 NightRed=#E07B5F NightGold=#D9A35C",
            corner: 14, series: "#D9A35C #E07B5F #A3B88A #C9A0D9"),

        Make("ambar", L.T("Ámbar"), L.T("Negro cálido con luz de ámbar, como una lámpara de noche."),
            "Bg=#17140F Panel=#1F1B14 Line=#322B20 Tile=#28231A Accent=#B57A22 Fg=#F4ECDD FgDim=#A99B83 " +
            "NightCard=#110E09 NightText=#F5E9D2 NightSecondary=#B8A687 NightMuted=#7E7058 NightFaint=#4A4233 " +
            "NightHairline=#28221A NightHover=#1B1711 NightRed=#E8806F NightGold=#F0B54A",
            series: "#F0B54A #E8806F #D9D2C0 #8FB8A0"),

        Make("burdeos", L.T("Burdeos"), L.T("Vino tinto oscuro, rosa viejo y oro."),
            "Bg=#1E1418 Panel=#281A20 Line=#3E2A32 Tile=#322128 Accent=#A83A58 Fg=#F3E8EB FgDim=#AE969D " +
            "NightCard=#170E12 NightText=#F2E6E2 NightSecondary=#B8A1A3 NightMuted=#806A6E NightFaint=#4D3C40 " +
            "NightHairline=#2E1F25 NightHover=#21151A NightRed=#F08A8A NightGold=#D8B26E",
            series: "#D8B26E #F08A8A #A79BE8 #7CC2A8"),

        Make("ciruela", L.T("Ciruela"), L.T("Morado apagado y lila, sin neón."),
            "Bg=#1C1520 Panel=#251C2B Line=#3A2D42 Tile=#2F2436 Accent=#8E52B8 Fg=#F1E9F4 FgDim=#A796AE " +
            "NightCard=#161019 NightText=#EFE6EE NightSecondary=#B3A2B5 NightMuted=#7C6B80 NightFaint=#4A3D4E " +
            "NightHairline=#2C2131 NightHover=#1F1723 NightRed=#E8806F NightGold=#D6A8E0",
            series: "#D6A8E0 #E8806F #CDA869 #7CC2A8"),

        Make("indigo", L.T("Índigo"), L.T("Azul violáceo profundo con lavanda y rosa."),
            "Bg=#16152A Panel=#1D1C36 Line=#2E2C50 Tile=#252443 Accent=#6C63FF Fg=#ECEBFA FgDim=#9C9AC2 " +
            "NightCard=#111024 NightText=#ECEAF8 NightSecondary=#A9A6CC NightMuted=#716E96 NightFaint=#423F63 " +
            "NightHairline=#232142 NightHover=#191830 NightRed=#F2879A NightGold=#B9A6FF",
            series: "#B9A6FF #F2879A #7FD1C7 #E8C77A"),

        Make("pizarra", L.T("Pizarra"), L.T("Gris azulado de pizarra con verde agua."),
            "Bg=#1A1F24 Panel=#21282E Line=#323B44 Tile=#29323A Accent=#3A8792 Fg=#E7ECEF FgDim=#97A3AC " +
            "NightCard=#14181C NightText=#E6EAEC NightSecondary=#A0AAB1 NightMuted=#6B767E NightFaint=#3F474E " +
            "NightHairline=#262D33 NightHover=#1B2126 NightRed=#E8806F NightGold=#7FC4C4",
            corner: 10, series: "#7FC4C4 #E8806F #CDA869 #A79BE8"),

        Make("abismo", L.T("Abismo"), L.T("Fondo marino: petróleo, aguamarina y coral."),
            "Bg=#0F1C20 Panel=#14252A Line=#21393F Tile=#1A2F35 Accent=#258A7E Fg=#E4F0EF FgDim=#8FAAA8 " +
            "NightCard=#0B1619 NightText=#E3EEEB NightSecondary=#9DB5B1 NightMuted=#637C79 NightFaint=#354A49 " +
            "NightHairline=#1A2D31 NightHover=#112125 NightRed=#F28C6F NightGold=#7FD6C2",
            series: "#7FD6C2 #F28C6F #E9C46A #8FA8F0"),

        Make("salvia", L.T("Salvia"), L.T("Gris humo con verde salvia, suave a la vista."),
            "Bg=#1B1D1B Panel=#232623 Line=#353935 Tile=#2C2F2C Accent=#5F8063 Fg=#ECEEE9 FgDim=#9EA39B " +
            "NightCard=#151715 NightText=#ECEAE3 NightSecondary=#A6A89F NightMuted=#6F726A NightFaint=#41443E " +
            "NightHairline=#282B27 NightHover=#1C1F1C NightRed=#E39B7B NightGold=#B9C9A0",
            series: "#B9C9A0 #E39B7B #CDA869 #9DB4D8"),

        Make("nordico", L.T("Nórdico"), L.T("Azules fríos y escarcha, tranquilo y sin brillo."),
            "Bg=#2E3440 Panel=#3B4252 Line=#4C566A Tile=#434C5E Accent=#5E81AC Fg=#ECEFF4 FgDim=#A3ADC2 Input=#272C36 " +
            "NightCard=#2E3440 NightText=#ECEFF4 NightSecondary=#C0C8D6 NightMuted=#8690A3 NightFaint=#5A6275 " +
            "NightHairline=#3B4252 NightHover=#353C4A NightRed=#D08770 NightGold=#88C0D0",
            corner: 10, series: "#88C0D0 #D08770 #B48EAD #A3BE8C"),

        Make("bosque", L.T("Bosque"), L.T("Verdes de musgo y un toque de ámbar."),
            "Bg=#141C16 Panel=#1B261D Line=#2C3B2E Tile=#243226 Accent=#4E9A5B Fg=#E8EFE4 FgDim=#9AAA98 " +
            "NightCard=#111A14 NightText=#E8EFE4 NightSecondary=#A9B8A2 NightMuted=#6E7D69 NightFaint=#404C3D " +
            "NightHairline=#22301F NightHover=#1A2619 NightRed=#E39B6B NightGold=#A8D08D",
            corner: 14, series: "#A8D08D #E39B6B #7FB5E6 #E6D27F"),

        Make("grafito", L.T("Grafito"), L.T("Blanco y negro puro, minimalista."),
            "Bg=#161616 Panel=#1E1E1E Line=#303030 Tile=#262626 Accent=#5C5C66 Fg=#F2F2F2 FgDim=#9C9C9C " +
            "NightCard=#0F0F10 NightText=#F2F2F2 NightSecondary=#A8A8A8 NightMuted=#6E6E6E NightFaint=#3F3F3F " +
            "NightHairline=#262626 NightHover=#1C1C1C NightRed=#FF6B6B NightGold=#FFFFFF",
            corner: 8, series: "#FFFFFF #FF6B6B #9C9C9C #6BB8FF"),
        Make("neon-morado", L.T("Neón morado"), L.T("Tubos de neón violeta y rosa sobre negro."),
            "Bg=#120C1C Panel=#1A1228 Line=#2E2045 Tile=#241838 Accent=#A62CFF Fg=#F1E6FF FgDim=#A48DC4 " +
            "NightCard=#0E0818 NightText=#F3E9FF NightSecondary=#BFA6E0 NightMuted=#7E6A9E NightFaint=#4B3C66 " +
            "NightHairline=#2A1D40 NightHover=#1C1230 NightRed=#FF4FD8 NightGold=#C77DFF NightBorder=#A855F7",
            glow: C("#B026FF"), glowRadius: 22, glowOpacity: 0.8, corner: 14, border: 1.5,
            series: "#C77DFF #FF4FD8 #4CC9F0 #7CFFCB",
            group: L.T("NEÓN Y COLOR")),

        Make("neon-rosa", L.T("Neón rosa"), L.T("Rosa chicle de neón y un guiño cian, sobre negro."),
            "Bg=#1A0B16 Panel=#241020 Line=#3E1C36 Tile=#2E1429 Accent=#D81B7F Fg=#FFE6F4 FgDim=#C08DAE " +
            "NightCard=#14060F NightText=#FFE8F5 NightSecondary=#E0A3C6 NightMuted=#9A6687 NightFaint=#5A3550 " +
            "NightHairline=#36182D NightHover=#22101C NightRed=#FF3DA5 NightGold=#FF9AD5 NightBorder=#FF2D95",
            glow: C("#FF2D95"), glowRadius: 22, glowOpacity: 0.8, corner: 14, border: 1.5,
            series: "#FF3DA5 #FFB3E1 #7DF9FF #FFE066",
            group: L.T("NEÓN Y COLOR")),

        Make("ciberpunk", L.T("Ciberpunk"), L.T("Cian eléctrico y magenta, como una ciudad de noche."),
            "Bg=#08141A Panel=#0C1C24 Line=#173540 Tile=#12262F Accent=#00A9C4 Fg=#E0FBFF FgDim=#86AEB8 " +
            "NightCard=#061218 NightText=#E0FBFF NightSecondary=#8EC9D4 NightMuted=#5A8590 NightFaint=#2F4D55 " +
            "NightHairline=#12303A NightHover=#0C2029 NightRed=#FF2E88 NightGold=#00E5FF NightInk=#04161C NightBorder=#00C8E0",
            glow: C("#00E5FF"), glowRadius: 20, glowOpacity: 0.7, corner: 6, border: 1.5,
            series: "#00E5FF #FF2E88 #F5E663 #9D7BFF",
            group: L.T("NEÓN Y COLOR")),

        Make("synthwave", L.T("Synthwave"), L.T("Atardecer ochentero: rosa, naranja y violeta."),
            "Bg=#1A1029 Panel=#221536 Line=#3A2856 Tile=#2C1D45 Accent=#E83E9C Fg=#FFE9F7 FgDim=#B897C0 " +
            "NightCard=#1A0F2E NightText=#FFE9F7 NightSecondary=#D6A6C9 NightMuted=#8D6A93 NightFaint=#503E62 " +
            "NightHairline=#33224D NightHover=#251840 NightRed=#FF6AD5 NightGold=#FFB86C NightBorder=#FF6AD5",
            glow: C("#FF4FA3"), glowRadius: 18, glowOpacity: 0.6, corner: 16, border: 1.5,
            series: "#FFB86C #FF6AD5 #8BE9FD #C792EA",
            group: L.T("NEÓN Y COLOR")),

        Make("terminal", L.T("Terminal"), L.T("Fósforo verde y letra de máquina, sin adornos."),
            "Bg=#050C07 Panel=#0A160D Line=#173A20 Tile=#0F2215 Accent=#1E9E4C Fg=#C8FFD4 FgDim=#6FA47C " +
            "NightCard=#030A05 NightText=#B8FFC8 NightSecondary=#6FD38A NightMuted=#3F8A55 NightFaint=#24502F " +
            "NightHairline=#0F2A17 NightHover=#0A1D10 NightRed=#FFB000 NightGold=#39FF6A NightBright=#D8FFE0 NightBorder=#1E6B33",
            glow: C("#39FF6A"), glowRadius: 12, glowOpacity: 0.35, corner: 3, border: 1,
            series: "#39FF6A #FFB000 #4DD0E1 #E0E0E0",
            display: "Cascadia Mono, Consolas", displayLight: "Cascadia Mono Light, Cascadia Mono, Consolas",
            text: "Cascadia Mono, Consolas", small: "Cascadia Mono, Consolas",
            group: L.T("NEÓN Y COLOR")),

        Make("neon-azul", L.T("Neón azul"), L.T("Azul eléctrico y cian, como un letrero de motel."),
            "Bg=#080E1C Panel=#0C1528 Line=#1A2A4A Tile=#111E38 Accent=#1F6FFF Fg=#E4EEFF FgDim=#8BA3CC " +
            "NightCard=#050B18 NightText=#E6F0FF NightSecondary=#9DB6E0 NightMuted=#5E77A0 NightFaint=#30425F " +
            "NightHairline=#132444 NightHover=#0A162C NightRed=#FF5C8A NightGold=#3DB8FF NightInk=#041026 NightBorder=#2F7BFF",
            glow: C("#2F7BFF"), glowRadius: 22, glowOpacity: 0.8, corner: 14, border: 1.5,
            series: "#3DB8FF #FF5C8A #9DFF6A #C79BFF",
            group: L.T("NEÓN Y COLOR")),

        Make("acido", L.T("Ácido"), L.T("Verde lima radiactivo con un golpe de magenta."),
            "Bg=#0A1008 Panel=#0F180C Line=#203418 Tile=#152311 Accent=#4C9A12 Fg=#EEFFE0 FgDim=#9CB88A " +
            "NightCard=#070C05 NightText=#F0FFE4 NightSecondary=#AFCF96 NightMuted=#6B8A58 NightFaint=#384A2C " +
            "NightHairline=#1A2C12 NightHover=#0E180A NightRed=#FF3DCB NightGold=#B6FF2E NightBorder=#8CFF1A",
            glow: C("#9DFF1F"), glowRadius: 18, glowOpacity: 0.6, corner: 10, border: 1.5,
            series: "#B6FF2E #FF3DCB #2EE6FF #FFE14D",
            group: L.T("NEÓN Y COLOR")),

        Make("laser", L.T("Láser"), L.T("Rojo láser y naranja incandescente sobre negro."),
            "Bg=#140809 Panel=#1E0C0E Line=#3A1A1D Tile=#281114 Accent=#D42A3A Fg=#FFE8E6 FgDim=#C29490 " +
            "NightCard=#100506 NightText=#FFEAE6 NightSecondary=#E0A8A0 NightMuted=#946560 NightFaint=#55332F " +
            "NightHairline=#2E1215 NightHover=#1C0A0C NightRed=#FF3B4E NightGold=#FF9A3D NightBorder=#FF2A40",
            glow: C("#FF2A40"), glowRadius: 20, glowOpacity: 0.75, corner: 8, border: 1.5,
            series: "#FF9A3D #FF3B4E #FFE066 #5CE1FF",
            group: L.T("NEÓN Y COLOR")),

        Make("aurora", L.T("Aurora"), L.T("Luces del norte: verde agua y violeta sobre azul noche."),
            "Bg=#0A1218 Panel=#0F1A22 Line=#1E3240 Tile=#14242F Accent=#16A08A Fg=#E4FFF8 FgDim=#8DB3AE " +
            "NightCard=#071016 NightText=#E6FFF8 NightSecondary=#9CCFC4 NightMuted=#5E8A86 NightFaint=#2F4A4C " +
            "NightHairline=#142A33 NightHover=#0C1B22 NightRed=#C77DFF NightGold=#3DF5C8 NightBorder=#2EE6B8",
            glow: C("#2EE6B8"), glowRadius: 24, glowOpacity: 0.65, corner: 16, border: 1.5,
            series: "#3DF5C8 #C77DFF #6AB8FF #F5E36A",
            group: L.T("NEÓN Y COLOR")),

        Make("arcade", L.T("Arcade"), L.T("Recreativa de los 80: amarillo, cian y rosa sobre azul profundo."),
            "Bg=#0B0B24 Panel=#111134 Line=#22225A Tile=#181844 Accent=#3A3AD8 Fg=#F0F0FF FgDim=#9A9AD0 " +
            "NightCard=#08081C NightText=#FFFBE6 NightSecondary=#B8B4E0 NightMuted=#6E6AA6 NightFaint=#363468 " +
            "NightHairline=#1A1A48 NightHover=#10102C NightRed=#FF4FA0 NightGold=#FFE53D NightBorder=#4DE8FF",
            glow: C("#4DE8FF"), glowRadius: 16, glowOpacity: 0.65, corner: 4, border: 2,
            series: "#FFE53D #FF4FA0 #4DE8FF #7CFF6A",
            group: L.T("NEÓN Y COLOR")),

        Make("claro", L.T("Claro"), L.T("Papel cálido y tinta oscura, para fondos de escritorio claros."),
            "Bg=#F3F1EE Panel=#E9E6E1 Line=#D6D1CA Input=#FFFFFF Tile=#FFFFFF TileHover=#F6F3EF Hover=#DEDAD4 " +
            "Accent=#A597F5 AccentHover=#B5A9F7 Fg=#23211F FgDim=#6E6862 ButtonBg=#E2DED8 Selected=#D9D3FA " +
            "BorderHover=#B9B2AA Track=#D6D1CA ScrollThumbBg=#C4BEB6 ScrollThumbHoverBg=#A9A29A CaptionHover=#DCD8D2 GhostHover=#14000000 " +
            "NightCard=#FBF9F6 NightText=#2A2622 NightSecondary=#6F6860 NightMuted=#9A928A NightFaint=#C9C2BA " +
            "NightHairline=#E6E1DA NightHover=#F1EDE7 NightRed=#C8553D NightGold=#A87B2F NightBright=#1E1B18 NightInk=#FFFFFF NightBorder=#E0DAD2",
            corner: 12, series: "#A87B2F #C8553D #6D5FD6 #2E9C83",
            group: L.T("CLAROS")),

        Make("nieve", L.T("Nieve"), L.T("Blanco frío y azul hielo, limpio y luminoso."),
            "Bg=#EEF2F6 Panel=#E3E9EF Line=#CCD5DE Input=#FFFFFF Tile=#FFFFFF TileHover=#F3F6F9 Hover=#D8E0E8 " +
            "Accent=#8FB4F0 AccentHover=#A3C2F3 Fg=#1D2530 FgDim=#5F6B7A ButtonBg=#DCE3EA Selected=#CFE0FA " +
            "BorderHover=#AAB6C3 Track=#CCD5DE ScrollThumbBg=#B9C4CF ScrollThumbHoverBg=#9AA7B5 CaptionHover=#D6DEE6 GhostHover=#14000000 " +
            "NightCard=#F8FAFC NightText=#1F2733 NightSecondary=#5C6878 NightMuted=#8C97A5 NightFaint=#C3CCD6 NightHairline=#E1E7EE NightHover=#EEF2F7 NightRed=#D0534A NightGold=#2F6FC4 NightBright=#141A22 NightInk=#FFFFFF NightBorder=#DAE1E9",
            corner: 12, series: "#2F6FC4 #D0534A #2E9C83 #9A6AD0", group: L.T("CLAROS")),

        Make("arena", L.T("Arena"), L.T("Beige de duna y terracota, cálido y tranquilo."),
            "Bg=#F2ECE2 Panel=#E8E0D3 Line=#D3C8B7 Input=#FFFDF9 Tile=#FFFDF9 TileHover=#F7F1E8 Hover=#DED4C4 " +
            "Accent=#E0A47C AccentHover=#E6B391 Fg=#2B241C FgDim=#74685A ButtonBg=#E1D8CA Selected=#F0D6C3 " +
            "BorderHover=#BBAD99 Track=#D3C8B7 ScrollThumbBg=#C6B9A6 ScrollThumbHoverBg=#AB9D88 CaptionHover=#DCD3C5 GhostHover=#14000000 " +
            "NightCard=#FAF5EE NightText=#2E261D NightSecondary=#72665A NightMuted=#A0937F NightFaint=#D2C6B4 NightHairline=#E8DFD1 NightHover=#F2EBE0 NightRed=#B8532E NightGold=#9A6B2A NightBright=#211B14 NightInk=#FFFFFF NightBorder=#E2D8C8",
            corner: 14, series: "#9A6B2A #B8532E #4F8A6E #6A72B8", group: L.T("CLAROS")),

        Make("menta", L.T("Menta"), L.T("Verde menta muy suave y verde pino."),
            "Bg=#EBF3EF Panel=#E0EBE5 Line=#C8D8CF Input=#FFFFFF Tile=#FFFFFF TileHover=#F2F8F5 Hover=#D5E3DB " +
            "Accent=#86CBA8 AccentHover=#9CD5B8 Fg=#1B2A23 FgDim=#5B6F65 ButtonBg=#D8E5DE Selected=#C9EAD8 " +
            "BorderHover=#A5BAAE Track=#C8D8CF ScrollThumbBg=#B4C7BC ScrollThumbHoverBg=#95AB9F CaptionHover=#D3E2DA GhostHover=#14000000 " +
            "NightCard=#F7FBF9 NightText=#1D2B24 NightSecondary=#58695F NightMuted=#89998F NightFaint=#C0D0C6 NightHairline=#DFEAE4 NightHover=#EDF5F0 NightRed=#C9574A NightGold=#2A7F5B NightBright=#13201A NightInk=#FFFFFF NightBorder=#D6E3DC",
            corner: 14, series: "#2A7F5B #C9574A #3D78C4 #B5852E", group: L.T("CLAROS")),

        Make("lavanda", L.T("Lavanda"), L.T("Lila claro y violeta, como un campo de lavanda."),
            "Bg=#F1EEF6 Panel=#E7E2F0 Line=#D2CBE0 Input=#FFFFFF Tile=#FFFFFF TileHover=#F6F3FA Hover=#DDD6EA " +
            "Accent=#B4A0EE AccentHover=#C2B2F1 Fg=#241F30 FgDim=#675F78 ButtonBg=#E0DAEB Selected=#DDD2FA " +
            "BorderHover=#B3A9C6 Track=#D2CBE0 ScrollThumbBg=#C1B8D3 ScrollThumbHoverBg=#A399BA CaptionHover=#DCD5E8 GhostHover=#14000000 " +
            "NightCard=#FAF8FD NightText=#27213A NightSecondary=#665D7A NightMuted=#978EAA NightFaint=#CDC5DC NightHairline=#E7E1F0 NightHover=#F1EDF8 NightRed=#C4507A NightGold=#6A4FC4 NightBright=#1A1528 NightInk=#FFFFFF NightBorder=#E1DAEC",
            corner: 16, series: "#6A4FC4 #C4507A #2E9C9C #B8862E", group: L.T("CLAROS")),

        Make("petalo", L.T("Pétalo"), L.T("Rosa palo y melocotón, suave y cálido."),
            "Bg=#F7EEEE Panel=#EFE2E2 Line=#DCCACA Input=#FFFFFF Tile=#FFFFFF TileHover=#FBF4F4 Hover=#E6D6D6 " +
            "Accent=#EFA3A8 AccentHover=#F2B3B7 Fg=#2E2022 FgDim=#776165 ButtonBg=#EADCDC Selected=#F6D3D5 " +
            "BorderHover=#C4AEB0 Track=#DCCACA ScrollThumbBg=#CDB8BA ScrollThumbHoverBg=#B29B9E CaptionHover=#E6D8D8 GhostHover=#14000000 " +
            "NightCard=#FDF8F7 NightText=#33232A NightSecondary=#78626A NightMuted=#A69098 NightFaint=#DCC9CE NightHairline=#F0E2E2 NightHover=#F8EDEC NightRed=#C94A5C NightGold=#B5654A NightBright=#24171B NightInk=#FFFFFF NightBorder=#EBDADB",
            corner: 16, series: "#B5654A #C94A5C #6A7FC4 #4F9A7E", group: L.T("CLAROS")),

    ];

    public static ThemeDef Find(string? id) => All.FirstOrDefault(t => t.Id == id) ?? All[0];

    /// <summary>
    /// Puts the theme's brushes and fonts at the top of the application resources, where they win over
    /// Theme.xaml. Styles use DynamicResource, so open windows update at once; widgets rebuild on <see cref="Changed"/>.
    /// </summary>
    public static void Apply(string? id)
    {
        var theme = Find(id);
        var res = Application.Current.Resources;
        foreach (var (key, color) in theme.Colors)
        {
            if (key == "NightCardColor") { res[key] = color; continue; }
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            res[key] = brush;
        }
        res["Display"] = new FontFamily(theme.Display ?? "Segoe UI Variable Display, Segoe UI");
        res["DisplayLight"] = new FontFamily(theme.DisplayLight ?? "Segoe UI Variable Display Light, Segoe UI Light");
        res["TextFont"] = new FontFamily(theme.Text ?? "Segoe UI Variable Text, Segoe UI");
        res["SmallFont"] = new FontFamily(theme.Small ?? "Segoe UI Variable Small, Segoe UI");
        bool changed = Current != null && Current != theme;
        Current = theme;
        if (changed) Changed?.Invoke();
    }

    /// <summary>The neon halo for big numbers and lit things, or null in themes without glow.</summary>
    public static System.Windows.Media.Effects.DropShadowEffect? TextGlow(double radius = 14, double opacity = 0.75)
    {
        if (Current.Glow is not { } g) return null;
        return new System.Windows.Media.Effects.DropShadowEffect
        {
            Color = g, BlurRadius = radius, ShadowDepth = 0, Opacity = opacity * Math.Min(1, Current.GlowOpacity / 0.7),
        };
    }
}
