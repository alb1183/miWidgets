using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace MiWidgets.Calc;

enum Dim { Length, Mass, Volume, Time, Data, Temp, Area, Speed, Money }

/// <summary>A unit: value in the base unit of its dimension = n × Factor + Offset (the offset is only for temperatures).</summary>
sealed record Unit(string Name, Dim Dim, double Factor, double Offset = 0, string? Singular = null)
{
    public string Show(double n) => Singular != null && Math.Abs(n) == 1 ? Singular : Name;
}

/// <summary>A number (maybe with a unit or a "%"), or a date.</summary>
readonly record struct Val(double Num, Unit? Unit = null, DateTime? Date = null, bool Percent = false, bool Guessed = false)
{
    public bool IsDate => Date != null;
}

sealed class CalcError(string message) : Exception(message);

/// <summary>Currency rates are not here yet: the caller fetches them and evaluates again.</summary>
sealed class NeedRates() : Exception("Cargando el cambio de moneda…");

/// <summary>What the line evaluates to: the text to show and the plain number (for "ans" and copying).</summary>
sealed record CalcResult(string Text, double? Number, string Copy);

/// <summary>
/// The calculator's language, Spanish style: "1.250,5 * 3", "350 - 15%", "(2+3)^2", "raiz(2)",
/// units and conversions ("5 GB en MB", "72 F en C", "1 h 30 min en min", "100 USD en EUR")
/// and dates ("hoy + 45 días", "días hasta 15/03", "24/12/2026 - hoy").
/// </summary>
static class Calculator
{
    static readonly CultureInfo Es = new("es-ES");

    // ================= units =================

    static readonly Dictionary<string, Unit> Exact = new(StringComparer.Ordinal);
    static readonly Dictionary<string, Unit> Loose = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Currencies the rates service knows (Frankfurter, ECB reference rates).</summary>
    public static readonly string[] Currencies =
        ["EUR", "USD", "GBP", "CHF", "JPY", "CNY", "CAD", "AUD", "NZD", "SEK", "NOK", "DKK", "PLN", "CZK", "HUF", "RON", "BGN",
         "TRY", "MXN", "BRL", "INR", "KRW", "HKD", "SGD", "ZAR", "ILS", "THB", "IDR", "MYR", "PHP", "ISK"];

    static Calculator()
    {
        void U(Unit u, params string[] names) { foreach (var n in names) Loose[n] = u; }
        void X(Unit u, params string[] names) { foreach (var n in names) Exact[n] = u; }

        // length (m)
        U(new("mm", Dim.Length, 0.001), "mm", "milímetro", "milímetros", "milimetros");
        U(new("cm", Dim.Length, 0.01), "cm", "centímetro", "centímetros", "centimetros");
        U(new("m", Dim.Length, 1), "m", "metro", "metros");
        U(new("km", Dim.Length, 1000), "km", "kilómetro", "kilómetros", "kilometros");
        U(new("in", Dim.Length, 0.0254), "in", "pulgada", "pulgadas", "\"");
        U(new("ft", Dim.Length, 0.3048), "ft", "pie", "pies");
        U(new("yd", Dim.Length, 0.9144), "yd", "yarda", "yardas");
        U(new("millas", Dim.Length, 1609.344, Singular: "milla"), "mi", "milla", "millas");
        U(new("millas náuticas", Dim.Length, 1852, Singular: "milla náutica"), "nmi", "mn");
        // mass (g)
        U(new("mg", Dim.Mass, 0.001), "mg");
        U(new("g", Dim.Mass, 1), "g", "gramo", "gramos");
        U(new("kg", Dim.Mass, 1000), "kg", "kilo", "kilos", "kilogramo", "kilogramos");
        U(new("t", Dim.Mass, 1e6), "t", "tonelada", "toneladas");
        U(new("lb", Dim.Mass, 453.59237), "lb", "lbs", "libra", "libras");
        U(new("oz", Dim.Mass, 28.349523125), "oz", "onza", "onzas");
        // volume (l)
        U(new("ml", Dim.Volume, 0.001), "ml");
        U(new("cl", Dim.Volume, 0.01), "cl");
        U(new("l", Dim.Volume, 1), "l", "litro", "litros");
        U(new("m³", Dim.Volume, 1000), "m3", "m³");
        U(new("gal", Dim.Volume, 3.785411784), "gal", "galón", "galones");
        // area (m²)
        U(new("m²", Dim.Area, 1), "m2", "m²");
        U(new("km²", Dim.Area, 1e6), "km2", "km²");
        U(new("ha", Dim.Area, 1e4), "ha", "hectárea", "hectáreas");
        U(new("ft²", Dim.Area, 0.09290304), "ft2", "ft²");
        // time (s)
        U(new("ms", Dim.Time, 0.001), "ms");
        U(new("s", Dim.Time, 1), "s", "seg", "segundo", "segundos");
        U(new("min", Dim.Time, 60), "min", "mins", "minuto", "minutos");
        U(new("h", Dim.Time, 3600), "h", "hora", "horas");
        U(new("días", Dim.Time, 86400, Singular: "día"), "d", "día", "días", "dia", "dias");
        U(new("semanas", Dim.Time, 604800, Singular: "semana"), "sem", "semana", "semanas");
        U(new("meses", Dim.Time, 2629746, Singular: "mes"), "mes", "meses");
        U(new("años", Dim.Time, 31556952, Singular: "año"), "año", "años", "anio", "anios");
        // speed (m/s)
        U(new("km/h", Dim.Speed, 1 / 3.6), "km/h", "kmh");
        U(new("m/s", Dim.Speed, 1), "m/s");
        U(new("mph", Dim.Speed, 0.44704), "mph");
        U(new("nudos", Dim.Speed, 1852 / 3600.0, Singular: "nudo"), "nudo", "nudos", "kn");
        // temperature (K)
        U(new("°C", Dim.Temp, 1, 273.15), "c", "°c", "ºc", "celsius", "grados");
        U(new("°F", Dim.Temp, 5 / 9.0, 273.15 - 32 * 5 / 9.0), "f", "°f", "ºf", "fahrenheit");
        U(new("K", Dim.Temp, 1), "k", "kelvin");
        // data (bytes): like Windows, KB = 1024 B; with a capital B they are bytes, with a small b bits
        X(new("B", Dim.Data, 1), "B");
        X(new("bits", Dim.Data, 0.125, Singular: "bit"), "b");
        U(new("bits", Dim.Data, 0.125, Singular: "bit"), "bit", "bits");
        U(new("bytes", Dim.Data, 1, Singular: "byte"), "byte", "bytes");
        string[] prefixes = ["K", "M", "G", "T", "P"];
        for (int i = 0; i < prefixes.Length; i++)
        {
            var p = prefixes[i];
            var bytes = new Unit(p + "B", Dim.Data, Math.Pow(1024, i + 1));
            var bits = new Unit(p + "b", Dim.Data, Math.Pow(1000, i + 1) / 8);
            U(bytes, p + "B", p + "iB");     // case-insensitive: "mb" and "gb" are bytes too
            X(bits, p + "b");                // exact: "Mb" is megabits
            U(bits, p + "bit", p + "bits", p + "bps");
        }
        // money (EUR; the factors come from the rates)
        foreach (var c in Currencies) U(new(c, Dim.Money, double.NaN), c);
        U(Loose["EUR"], "€", "euro", "euros");
        U(Loose["USD"], "$", "dólar", "dólares", "dolar", "dolares");
        U(Loose["GBP"], "£");
        U(Loose["JPY"], "¥", "yen", "yenes");
    }

    static Unit? FindUnit(string name) =>
        Exact.TryGetValue(name, out var u) ? u : Loose.TryGetValue(name, out u) ? u : null;

    /// <summary>EUR per unit of the currency, from <see cref="Rates"/>; throws <see cref="NeedRates"/> until they arrive.</summary>
    static double MoneyFactor(Unit u)
    {
        if (u.Name == "EUR") return 1;
        var rates = Rates.Current ?? throw new NeedRates();
        if (!rates.TryGetValue(u.Name, out var perEuro) || perEuro <= 0) throw new CalcError($"No tengo el cambio de {u.Name}");
        return 1 / perEuro;
    }

    static double ToBase(double n, Unit u) => u.Dim == Dim.Money ? n * MoneyFactor(u) : n * u.Factor + u.Offset;
    static double FromBase(double b, Unit u) => u.Dim == Dim.Money ? b / MoneyFactor(u) : (b - u.Offset) / u.Factor;

    static Val ConvertTo(Val v, Unit target)
    {
        if (v.IsDate) throw new CalcError("Una fecha no se convierte");
        if (v.Unit == null) return v with { Unit = target, Percent = false };
        if (v.Unit.Dim != target.Dim) throw new CalcError($"No se puede pasar {v.Unit.Name} a {target.Name}");
        return new Val(FromBase(ToBase(v.Num, v.Unit), target), target);
    }

    // ================= lexer =================

    enum K { Num, Word, Op, Date, End }
    readonly record struct Tok(K Kind, string Text, double Num = 0, DateTime Date = default, bool Guessed = false);

    static readonly Regex FullDate = new(@"^(\d{1,2})/(\d{1,2})/(\d{4})(?!\d)");
    static readonly Regex ShortDate = new(@"^(\d{1,2})/(\d{1,2})(?:/(\d{2}))?(?![\d/])");
    static readonly Regex DateWords = new(@"\b(hoy|mañana|manana|ayer|hasta|desde|d[ií]as?|semanas?|mes(es)?|años?)\b", RegexOptions.IgnoreCase);

    static List<Tok> Lex(string s)
    {
        var list = new List<Tok>();
        bool dateContext = DateWords.IsMatch(s);
        int i = 0;
        while (i < s.Length)
        {
            char c = s[i];
            if (char.IsWhiteSpace(c)) { i++; continue; }
            if (char.IsDigit(c) || (c is ',' or '.' && i + 1 < s.Length && char.IsDigit(s[i + 1])))
            {
                var rest = s[i..];
                var m = FullDate.Match(rest);
                if (!m.Success && dateContext) m = ShortDate.Match(rest);
                if (m.Success)
                {
                    list.Add(new Tok(K.Date, m.Value, Date: MakeDate(m), Guessed: !(m.Groups[3].Success && m.Groups[3].Value != "")));
                    i += m.Length;
                    continue;
                }
                int start = i;
                while (i < s.Length && (char.IsDigit(s[i]) || s[i] is ',' or '.')) i++;
                // scientific: 1e6, 2,5e-3
                if (i + 1 < s.Length && s[i] is 'e' or 'E' && (char.IsDigit(s[i + 1]) || s[i + 1] is '-' or '+' && i + 2 < s.Length && char.IsDigit(s[i + 2])))
                {
                    int j = i + 2;
                    while (j < s.Length && char.IsDigit(s[j])) j++;
                    if (j >= s.Length || !char.IsLetter(s[j]))
                    {
                        double mant = ParseNumber(s[start..i]);
                        int exp = int.Parse(s[(i + 1)..j], CultureInfo.InvariantCulture);
                        list.Add(new Tok(K.Num, s[start..j], mant * Math.Pow(10, exp)));
                        i = j;
                        continue;
                    }
                }
                list.Add(new Tok(K.Num, s[start..i], ParseNumber(s[start..i])));
                continue;
            }
            if (char.IsLetter(c) || c is '°' or 'º' or '€' or '$' or '£' or '¥' or '"' or '³' or '²' or 'π')
            {
                int start = i;
                if (c is '€' or '$' or '£' or '¥' or '"' or 'π') i++;
                else
                {
                    i++;
                    while (i < s.Length && (char.IsLetter(s[i]) || s[i] is '²' or '³')) i++;
                    // digits only in units like "m2", "km2", "m3" ("1h30min" is 1 h + 30 min)
                    int j = i;
                    while (j < s.Length && char.IsDigit(s[j])) j++;
                    if (j > i && FindUnit(s[start..j]) != null) i = j;
                }
                var word = s[start..i];
                // "km/h", "m/s": a unit with a slash
                if (i + 1 < s.Length && s[i] == '/' && char.IsLetter(s[i + 1]))
                {
                    int j = i + 1;
                    while (j < s.Length && char.IsLetter(s[j])) j++;
                    var joined = word + "/" + s[(i + 1)..j];
                    if (FindUnit(joined) != null) { word = joined; i = j; }
                }
                list.Add(new Tok(K.Word, word));
                continue;
            }
            if (c == '-' && i + 1 < s.Length && s[i + 1] == '>') { list.Add(new Tok(K.Word, "en")); i += 2; continue; }
            if ("+-*/^()%×÷·−–:".IndexOf(c) >= 0)
            {
                string op = c switch { '×' or '·' => "*", '÷' or ':' => "/", '−' or '–' => "-", _ => c.ToString() };
                list.Add(new Tok(K.Op, op));
                i++;
                continue;
            }
            throw new CalcError($"No entiendo «{c}»");
        }
        list.Add(new Tok(K.End, ""));
        return list;
    }

    static DateTime MakeDate(Match m)
    {
        int d = int.Parse(m.Groups[1].Value), mo = int.Parse(m.Groups[2].Value);
        int y;
        if (m.Groups[3].Success && m.Groups[3].Value != "")
        {
            y = int.Parse(m.Groups[3].Value);
            if (y < 100) y += 2000;
        }
        else
        {
            // no year: this year, or next year if it already went by more than two months ago
            y = DateTime.Today.Year;
            if (mo >= 1 && mo <= 12 && d >= 1 && d <= DateTime.DaysInMonth(y, mo) && new DateTime(y, mo, d) < DateTime.Today.AddMonths(-2)) y++;
        }
        if (mo < 1 || mo > 12 || d < 1 || d > DateTime.DaysInMonth(y, mo)) throw new CalcError($"«{m.Value}» no es una fecha");
        return new DateTime(y, mo, d);
    }

    /// <summary>
    /// Spanish numbers: the comma is the decimal mark ("2,5"); dots are thousands ("1.250", "1.000.000").
    /// A single dot that is not followed by exactly three digits is a decimal point ("2.5", "0.125").
    /// </summary>
    internal static double ParseNumber(string raw)
    {
        string s = raw;
        int commas = s.Count(ch => ch == ',');
        if (commas > 1) throw new CalcError($"«{raw}» no es un número");
        if (commas == 1) s = s.Replace(".", "").Replace(',', '.');
        else
        {
            var parts = s.Split('.');
            bool thousands = parts.Length > 2
                ? parts.Skip(1).All(p => p.Length == 3)
                : parts.Length == 2 && parts[1].Length == 3 && parts[0].Length is >= 1 and <= 3 && parts[0] != "0";
            if (parts.Length > 2 && !thousands) throw new CalcError($"«{raw}» no es un número");
            if (thousands) s = s.Replace(".", "");
        }
        if (!double.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var v))
            throw new CalcError($"«{raw}» no es un número");
        return v;
    }

    // ================= parser =================

    sealed class Parser(List<Tok> toks, double? ans)
    {
        int _p;
        Tok Peek => toks[_p];
        Tok Next() => toks[_p++];
        bool IsOp(string op) => Peek.Kind == K.Op && Peek.Text == op;
        bool IsWord(params string[] words) => Peek.Kind == K.Word && words.Any(w => string.Equals(w, Peek.Text, StringComparison.OrdinalIgnoreCase));

        public Val Parse()
        {
            if (Peek.Kind == K.End) throw new CalcError("");
            var v = Conversion();
            if (Peek.Kind != K.End) throw new CalcError(Peek.Kind == K.Op && Peek.Text == ")" ? "Sobra un «)»" : $"No entiendo «{Peek.Text}»");
            return v;
        }

        Val Conversion()
        {
            var v = Sum();
            while (IsWord("en", "a", "to", "in"))
            {
                Next();
                if (Peek.Kind == K.End) throw new CalcError("¿A qué unidad?");
                if (Peek.Kind != K.Word || FindUnit(Peek.Text) is not { } target) throw new CalcError($"No conozco la unidad «{Peek.Text}»");
                Next();
                v = ConvertTo(v, target);
            }
            return v;
        }

        Val Sum()
        {
            var v = Product();
            while (true)
            {
                int sign;
                if (IsOp("+") || IsWord("más", "mas")) sign = 1;
                else if (IsOp("-") || IsWord("menos")) sign = -1;
                else return v;
                Next();
                var r = Product();
                v = r.Percent && !v.IsDate ? v with { Num = v.Num * (1 + sign * r.Num / 100), Percent = false } : Add(v, r, sign);
            }
        }

        Val Product()
        {
            var v = Unary();
            while (true)
            {
                bool mul;
                if (IsOp("*") || IsWord("x", "por")) mul = true;
                else if (IsOp("/") || IsWord("entre")) mul = false;
                else if (IsWord("mod"))
                {
                    Next();
                    var m = Plain(Unary());
                    if (m == 0) throw new CalcError("División por cero");
                    v = v with { Num = v.Num - m * Math.Floor(v.Num / m) };
                    continue;
                }
                else return v;
                Next();
                var r = Unary();
                if (r.Percent) r = new Val(r.Num / 100);
                if (v.Percent) v = new Val(v.Num / 100);
                v = mul ? Multiply(v, r) : Divide(v, r);
            }
        }

        Val Unary()
        {
            if (IsOp("-")) { Next(); var v = Unary(); if (v.IsDate) throw new CalcError("Una fecha no puede ser negativa"); return v with { Num = -v.Num }; }
            if (IsOp("+")) { Next(); return Unary(); }
            return Power();
        }

        Val Power()
        {
            var b = Postfix();
            if (!IsOp("^")) return b;
            Next();
            var e = Plain(Unary());
            if (b.IsDate) throw new CalcError("Una fecha no se eleva");
            return b with { Num = Math.Pow(b.Num, e), Percent = false };
        }

        /// <summary>A value, then "%" or a unit; "1 h 30 min" adds up.</summary>
        Val Postfix()
        {
            var v = Primary();
            if (IsOp("%")) { Next(); return v with { Percent = true }; }
            if (!v.IsDate && v.Unit == null && Peek.Kind == K.Word && !IsWord("en", "a", "to", "in", "x", "por", "entre", "mod", "más", "mas", "menos")
                && FindUnit(Peek.Text) is { } unit)
            {
                Next();
                v = v with { Unit = unit };
                // "1 h 30 min", "5 pies 3 pulgadas"
                while (Peek.Kind == K.Num && _p + 1 < toks.Count && toks[_p + 1].Kind == K.Word && FindUnit(toks[_p + 1].Text) is { } more && more.Dim == unit.Dim)
                {
                    double n = Next().Num;
                    Next();
                    v = Add(v, new Val(n, more), 1);
                }
            }
            return v;
        }

        Val Primary()
        {
            var t = Peek;
            switch (t.Kind)
            {
                case K.Num: Next(); return new Val(t.Num);
                case K.Date: Next(); return new Val(0, Date: t.Date, Guessed: t.Guessed);
                case K.Op when t.Text == "(":
                {
                    Next();
                    var v = Conversion();
                    if (IsOp(")")) Next();          // a missing ")" at the end is forgiven
                    else if (Peek.Kind != K.End) throw new CalcError("Falta un «)»");
                    return v;
                }
                case K.Word:
                {
                    var w = t.Text.ToLowerInvariant();
                    Next();
                    switch (w)
                    {
                        case "ans": return new Val(ans ?? throw new CalcError("Todavía no hay resultado anterior"));
                        case "pi" or "π": return new Val(Math.PI);
                        case "hoy": return new Val(0, Date: DateTime.Today);
                        case "mañana" or "manana": return new Val(0, Date: DateTime.Today.AddDays(1));
                        case "ayer": return new Val(0, Date: DateTime.Today.AddDays(-1));
                        case "días" or "dias" or "semanas" or "meses" when IsWord("hasta", "desde", "entre"):
                            return Span(w);
                    }
                    if (Functions.TryGetValue(w, out var f))
                    {
                        if (!IsOp("(")) throw new CalcError($"Escribe {w}(…)");
                        return new Val(f(Plain(Primary())));
                    }
                    // "$100", "€ 20"
                    if (FindUnit(t.Text) is { Dim: Dim.Money } money && Peek.Kind == K.Num)
                        return new Val(Next().Num, money);
                    if (FindUnit(t.Text) != null) throw new CalcError($"Falta el número antes de «{t.Text}»");
                    throw new CalcError($"No conozco «{t.Text}»");
                }
                case K.End: throw new CalcError("");
                default: throw new CalcError($"No entiendo «{t.Text}»");
            }
        }

        /// <summary>"días hasta 15/03", "semanas desde 1/1", "días entre 1/1 y 15/3".</summary>
        Val Span(string unitWord)
        {
            var how = Next().Text.ToLowerInvariant();
            var a = Sum();
            if (!a.IsDate) throw new CalcError("Después de «" + how + "» va una fecha");
            DateTime from = DateTime.Today, to = a.Date!.Value;
            // "desde 1/1" without a year is the last 1 January, not the next one
            if (how == "desde") (from, to) = (a.Guessed && to > DateTime.Today ? to.AddYears(-1) : to, from);
            else if (how == "entre")
            {
                if (!IsWord("y")) throw new CalcError("Escribe: días entre 1/1 y 15/3");
                Next();
                var b = Sum();
                if (!b.IsDate) throw new CalcError("Falta la segunda fecha");
                (from, to) = (a.Date.Value, b.Date!.Value);
            }
            double days = (to - from).TotalDays;
            var unit = FindUnit(unitWord)!;
            return unitWord.StartsWith("mes")
                ? new Val(Math.Round(days / 30.436875, 1), unit)
                : new Val(days * 86400 / unit.Factor, unit);
        }

        static double Plain(Val v)
        {
            if (v.IsDate) throw new CalcError("Aquí no va una fecha");
            return v.Percent ? v.Num / 100 : v.Num;
        }

        static Val Add(Val a, Val b, int sign)
        {
            if (a.IsDate && b.IsDate)
            {
                if (sign > 0) throw new CalcError("Dos fechas no se suman");
                return new Val((a.Date!.Value - b.Date!.Value).TotalDays, FindUnit("días"));
            }
            if (a.IsDate) return new Val(0, Date: Shift(a.Date!.Value, b, sign));
            if (b.IsDate)
            {
                if (sign < 0) throw new CalcError("No se puede restar una fecha a un número");
                return new Val(0, Date: Shift(b.Date!.Value, a, 1));
            }
            if (a.Unit != null && b.Unit != null)
            {
                if (a.Unit.Dim != b.Unit.Dim) throw new CalcError($"No se puede sumar {a.Unit.Name} y {b.Unit.Name}");
                double bb = a.Unit.Dim == Dim.Temp ? b.Num * b.Unit.Factor / a.Unit.Factor : FromBase(ToBase(b.Num, b.Unit), a.Unit);
                return new Val(a.Num + sign * bb, a.Unit);
            }
            return new Val(a.Num + sign * b.Num, a.Unit ?? b.Unit);
        }

        /// <summary>A date moved by a time span: months and years by the calendar, the rest by days.</summary>
        static DateTime Shift(DateTime d, Val by, int sign)
        {
            if (by.Unit == null) return d.AddDays(sign * by.Num);
            if (by.Unit.Dim != Dim.Time) throw new CalcError($"A una fecha no se le suman {by.Unit.Name}");
            double n = sign * by.Num;
            if (by.Unit.Name == "meses" && n == Math.Round(n)) return d.AddMonths((int)n);
            if (by.Unit.Name == "años" && n == Math.Round(n)) return d.AddYears((int)n);
            var r = d.AddSeconds(n * by.Unit.Factor);
            return by.Unit.Factor >= 86400 ? r.Date : r;
        }

        static Val Multiply(Val a, Val b)
        {
            if (a.IsDate || b.IsDate) throw new CalcError("Una fecha no se multiplica");
            if (a.Unit != null && b.Unit != null) throw new CalcError("No sé multiplicar dos unidades");
            return new Val(a.Num * b.Num, a.Unit ?? b.Unit);
        }

        static Val Divide(Val a, Val b)
        {
            if (a.IsDate || b.IsDate) throw new CalcError("Una fecha no se divide");
            if (b.Num == 0) throw new CalcError("División por cero");
            if (a.Unit != null && b.Unit != null)
            {
                if (a.Unit.Dim != b.Unit.Dim) throw new CalcError("No sé dividir esas unidades");
                return new Val(ToBase(a.Num, a.Unit) / ToBase(b.Num, b.Unit));
            }
            if (b.Unit != null) throw new CalcError($"No sé dividir entre {b.Unit.Name}");
            return new Val(a.Num / b.Num, a.Unit);
        }
    }

    static readonly Dictionary<string, Func<double, double>> Functions = new()
    {
        ["raiz"] = Math.Sqrt, ["raíz"] = Math.Sqrt, ["sqrt"] = Math.Sqrt,
        ["abs"] = Math.Abs, ["redondear"] = Math.Round, ["round"] = Math.Round,
        ["log"] = Math.Log10, ["ln"] = Math.Log, ["exp"] = Math.Exp,
        ["sen"] = x => Math.Sin(x * Math.PI / 180), ["sin"] = x => Math.Sin(x * Math.PI / 180),
        ["cos"] = x => Math.Cos(x * Math.PI / 180), ["tan"] = x => Math.Tan(x * Math.PI / 180),
    };

    // ================= entry point =================

    /// <summary>
    /// Evaluates a line. Throws <see cref="CalcError"/> (message "" for an empty or unfinished line)
    /// or <see cref="NeedRates"/>.
    /// </summary>
    public static CalcResult Evaluate(string input, double? ans)
    {
        var text = input.Trim().TrimEnd('=').Trim();
        var v = new Parser(Lex(text), ans).Parse();
        if (v.IsDate)
        {
            var d = v.Date!.Value;
            var shown = d.ToString(d.TimeOfDay == TimeSpan.Zero ? "dddd, d 'de' MMMM 'de' yyyy" : "dddd, d 'de' MMMM 'de' yyyy, HH:mm", Es);
            return new CalcResult(char.ToUpper(shown[0], Es) + shown[1..], null, d.ToString("dd/MM/yyyy", Es));
        }
        double n = v.Percent ? v.Num / 100 : v.Num;
        if (double.IsNaN(n)) throw new CalcError("No es un número");
        if (double.IsInfinity(n)) throw new CalcError("Demasiado grande");
        bool money = v.Unit?.Dim == Dim.Money;
        var num = Format(n, money, significant: v.Unit == null ? 10 : 7);
        return new CalcResult(v.Unit == null ? num : $"{num} {v.Unit.Show(n)}", n, Format(n, money, thousands: false, significant: v.Unit == null ? 10 : 7));
    }

    /// <summary>Spanish format: "1.234.567,89"; up to 10 significant digits; money with 2 decimals.</summary>
    public static string Format(double n, bool money = false, bool thousands = true, int significant = 10)
    {
        if (n == 0) return "0";
        double a = Math.Abs(n);
        if (a >= 1e15 || a < 1e-9) return n.ToString("0.######E+0", Es);
        if (money) return n.ToString(thousands ? "#,##0.00" : "0.00", Es);
        int digits = Math.Max(0, significant - (int)Math.Floor(Math.Log10(a)) - 1);
        double r = Math.Round(n, Math.Min(digits, 12));
        var pattern = (thousands ? "#,##0" : "0") + (digits > 0 ? "." + new string('#', Math.Min(digits, 12)) : "");
        return r.ToString(pattern, Es);
    }

    /// <summary>For `--calc-check`: each line of the file, evaluated.</summary>
    public static string Check(IEnumerable<string> lines)
    {
        var sb = new StringBuilder();
        double? ans = null;
        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            string result;
            try { var r = Evaluate(line, ans); ans = r.Number ?? ans; result = r.Text; }
            catch (NeedRates) { result = "(faltan los cambios)"; }
            catch (CalcError e) { result = "ERROR " + e.Message; }
            sb.AppendLine($"{line,-34} → {result}");
        }
        return sb.ToString();
    }
}
