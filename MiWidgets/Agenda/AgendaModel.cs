using System.Globalization;
using System.Text.Json.Nodes;
using System.Windows.Media;

namespace MiWidgets.Agenda;

/// <summary>A calendar of the account (Outlook "Calendario", "Cumpleaños", …).</summary>
public sealed record CalendarInfo(string Id, string Name, Color Color);

/// <summary>
/// One event, in local time. Ported from MiAgenda's model.py: an all-day event covers
/// <see cref="FirstDay"/>..<see cref="LastDay"/> (both included); a timed one has Start/End.
/// Subjects and places are shown, never logged.
/// </summary>
public sealed record CalendarEvent(
    string CalendarId, Color Color, string Subject, bool AllDay,
    DateTime? Start, DateTime? End, DateTime FirstDay, DateTime LastDay, string Link, string Location)
{
    public bool Covers(DateTime day) => FirstDay <= day.Date && day.Date <= LastDay;

    /// <summary>The time line for this day. A middle day of a long timed event reads as all day.</summary>
    public string Clock(DateTime day)
    {
        if (AllDay || Start is not { } s) return L.T("Todo el día");
        if (End is not { } e) return Hm(s);
        if (s.Date == day.Date && e.Date == day.Date) return s == e ? Hm(s) : $"{Hm(s)}–{Hm(e)}";
        if (s.Date == day.Date) return L.F("Desde {0}", Hm(s));
        if (e.Date == day.Date && e.TimeOfDay > TimeSpan.Zero) return L.F("Hasta {0}", Hm(e));
        return L.T("Todo el día");
    }

    /// <summary>When it is over: an all-day event ends at the next midnight.</summary>
    public DateTime? FinishAt => AllDay ? LastDay.AddDays(1) : End;

    public bool Finished(DateTime now) => FinishAt is { } f && f <= now;

    public bool Running(DateTime now) =>
        !AllDay && Start is { } s && s <= now && (End is not { } e || now < e);

    /// <summary>Second line: time and place, or "Ahora · hasta 10:30 · Teams" while it runs.</summary>
    public string LineTwo(DateTime day, DateTime now)
    {
        var place = Location.Trim();
        if (Running(now) && day.Date == now.Date)
        {
            var parts = new List<string> { L.T("Ahora") };
            if (End is { } e) parts.Add(L.F("hasta {0}", Hm(e)));
            if (place.Length > 0) parts.Add(place);
            return string.Join(" · ", parts);
        }
        var text = Clock(day);
        return place.Length > 0 ? text + " · " + place : text;
    }

    /// <summary>All-day first, then timed events by start.</summary>
    public (int, DateTime) SortKey => AllDay || Start is null ? (0, FirstDay) : (1, Start.Value);

    static string Hm(DateTime t) => t.ToString("HH:mm", CultureInfo.InvariantCulture);
}

/// <summary>Dates, grids and Graph rows. No network here.</summary>
static class AgendaModel
{
    public const int UpNextDays = 7;

    /// <summary>Fallback colours when Graph sends no hexColor (MiAgenda's palette).</summary>
    static readonly string[] Palette = ["#378ADD", "#1D9E75", "#7F77DD", "#BA7517", "#D4537E", "#D85A30"];

    public static Color ColorFor(string? hex, int index)
    {
        var text = (hex ?? "").Trim().TrimStart('#');
        if (text.Equals("auto", StringComparison.OrdinalIgnoreCase)) text = "";
        if (text.Length != 6 || !int.TryParse(text, NumberStyles.HexNumber, null, out _)) text = Palette[index % Palette.Length][1..];
        int v = int.Parse(text, NumberStyles.HexNumber);
        return Color.FromRgb((byte)(v >> 16), (byte)(v >> 8), (byte)v);
    }

    public static IEnumerable<CalendarEvent> On(IEnumerable<CalendarEvent> events, DateTime day) =>
        events.Where(e => e.Covers(day)).OrderBy(e => e.SortKey);

    /// <summary>"Hoy", "Mañana" or the weekday.</summary>
    public static string DayTitle(DateTime day, DateTime today)
    {
        if (day.Date == today) return L.T("Hoy");
        if (day.Date == today.AddDays(1)) return L.T("Mañana");
        return Cap(day.ToString("dddd", L.Culture));
    }

    /// <summary>"Martes 24 de noviembre".</summary>
    public static string LongDay(DateTime day) => Cap(day.ToString(L.T("dddd d 'de' MMMM"), L.Culture));

    public static string MonthTitle(int year, int month) => Cap(new DateTime(year, month, 1).ToString("MMMM yyyy", L.Culture));

    public static string Cap(string s) => s.Length == 0 ? s : char.ToUpper(s[0], L.Culture) + s[1..];

    /// <summary>Monday of the first visible week through the Monday after the last Sunday.</summary>
    public static (DateTime From, DateTime To) MonthGrid(int year, int month)
    {
        var first = new DateTime(year, month, 1);
        var start = first.AddDays(-(((int)first.DayOfWeek + 6) % 7));
        var last = first.AddMonths(1).AddDays(-1);
        var end = last.AddDays(7 - (((int)last.DayOfWeek + 6) % 7));
        return (start, end);
    }

    /// <summary>Today 00:00 through the day after the last day of Up Next.</summary>
    public static (DateTime From, DateTime To) UpNextRange(DateTime today) => (today.Date, today.Date.AddDays(UpNextDays + 1));

    // ---- Graph rows ----

    public static CalendarInfo? ParseCalendar(JsonNode? row, int index)
    {
        if (row?["id"]?.GetValue<string>() is not { Length: > 0 } id) return null;
        var name = row["name"]?.GetValue<string>();
        return new CalendarInfo(id, string.IsNullOrEmpty(name) ? L.T("Calendario") : name, ColorFor(row["hexColor"]?.GetValue<string>(), index));
    }

    public static CalendarEvent? ParseEvent(JsonNode? row, CalendarInfo calendar)
    {
        if (row == null) return null;
        var subject = Str(row["subject"]);
        var link = Str(row["webLink"]);
        var place = PlaceLabel(Str(row["location"]?["displayName"]));
        if (row["isAllDay"]?.GetValue<bool>() == true)
        {
            if (DatePart(row["start"]) is not { } sd || DatePart(row["end"]) is not { } ed || ed <= sd) return null;
            return new CalendarEvent(calendar.Id, calendar.Color, subject, true, null, null, sd, ed.AddDays(-1), link, place);
        }
        if (UtcLocal(row["start"]) is not { } s || UtcLocal(row["end"]) is not { } e || e < s) return null;
        var lastMoment = e == s ? s : e.AddTicks(-1);
        return new CalendarEvent(calendar.Id, calendar.Color, subject, false, s, e, s.Date, lastMoment.Date, link, place);
    }

    /// <summary>A place name. A link becomes "Teams" or "En línea", never the URL.</summary>
    public static string PlaceLabel(string name)
    {
        name = name.Trim();
        if (name.Length == 0) return "";
        var lower = name.ToLowerInvariant();
        if (!lower.Contains("://") && !lower.StartsWith("www.")) return name;
        return lower.Contains("teams.microsoft.com") || lower.Contains("teams.live.com") ? "Teams" : L.T("En línea");
    }

    static string Str(JsonNode? n) => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : "";

    static string? ClockText(JsonNode? value)
    {
        var text = Str(value?["dateTime"]);
        return text.Length >= 19 ? text[..19] : null;
    }

    static DateTime? DatePart(JsonNode? value) =>
        ClockText(value) is { } t && DateTime.TryParseExact(t[..10], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

    /// <summary>Graph sends UTC (no Prefer: outlook.timezone header): convert to local time.</summary>
    static DateTime? UtcLocal(JsonNode? value) =>
        ClockText(value) is { } t && DateTime.TryParseExact(t, "yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var utc)
            ? DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime()
            : null;

    public static string UtcStamp(DateTime localMidnight) =>
        DateTime.SpecifyKind(localMidnight, DateTimeKind.Local).ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
}
