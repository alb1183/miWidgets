using System.IO;
using System.Text.Json;
using System.Windows.Media;
using System.Text.RegularExpressions;

namespace MiWidgets.Tasks;

/// <summary>One to-do. <see cref="Group"/> is the "#cliente" it was filed under; null: no group.</summary>
public sealed class TaskItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..10];
    public string Text { get; set; } = "";
    public string Note { get; set; } = "";
    public string? Group { get; set; }
    public DateTime Created { get; set; } = DateTime.Now;
    public DateTime? Due { get; set; }
    public DateTime? Done { get; set; }
    /// <summary>A <see cref="TaskStore.Palette"/> id ("rojo"…); null: the group's colour, if any.</summary>
    public string? Color { get; set; }
    /// <summary>Position in the list (lower first); only the relative order matters.</summary>
    public double Order { get; set; }
}

sealed class TaskFile
{
    public List<TaskItem> Tasks { get; set; } = new();
    /// <summary>Group name → palette id.</summary>
    public Dictionary<string, string> GroupColors { get; set; } = new(StringComparer.CurrentCultureIgnoreCase);
}

/// <summary>
/// The to-do list, shared by every "Tareas" widget. Saved to %LOCALAPPDATA%\MiWidgets\tareas.json
/// on every change; done tasks are dropped 30 days after they were ticked.
/// </summary>
static partial class TaskStore
{
    public const int KeepDoneDays = 30;
    static string FilePath => Path.Combine(AppConfig.Dir, "tareas.json");
    static TaskFile? _data;

    /// <summary>Raised after any change; the widgets refill their lists.</summary>
    public static event Action? Changed;

    public static List<TaskItem> All => Data.Tasks;

    static TaskFile Data
    {
        get
        {
            if (_data != null) return _data;
            _data = Load();
            int before = _data.Tasks.Count;
            _data.Tasks.RemoveAll(t => t.Done is { } d && (DateTime.Now - d).TotalDays > KeepDoneDays);
            if (_data.Tasks.Count != before) Save();
            return _data;
        }
    }

    static TaskFile Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<TaskFile>(File.ReadAllText(FilePath), AppConfig.Json) ?? new TaskFile();
        }
        catch (Exception ex)
        {
            Log.Write("tasks_load_failed " + ex.Message);
            try { File.Copy(FilePath, FilePath + ".bad", true); } catch { }
        }
        return new TaskFile();
    }

    static void Save()
    {
        if (App.PreviewMode || _data == null) return;
        try
        {
            Directory.CreateDirectory(AppConfig.Dir);
            var tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(_data, AppConfig.Json));
            File.Move(tmp, FilePath, true);
        }
        catch (Exception ex) { Log.Write("tasks_save_failed " + ex.Message); }
    }

    /// <summary>Saves and tells the widgets.</summary>
    public static void Commit()
    {
        Save();
        Changed?.Invoke();
    }

    /// <summary>Preview: made-up tasks, never saved.</summary>
    public static void UseForPreview(IEnumerable<TaskItem> tasks) => _data = new TaskFile { Tasks = tasks.ToList() };

    // ================= colours =================

    /// <summary>Label colours: id (saved in tareas.json), shown name, colour (like calendar colours: the user's choice, the same in every theme).</summary>
    public static readonly IReadOnlyList<(string Id, string Name, Color Color)> Palette =
    [
        ("rojo", L.T("Rojo"), C("#E5534B")),
        ("naranja", L.T("Naranja"), C("#E8873A")),
        ("amarillo", L.T("Amarillo"), C("#D9B23A")),
        ("verde", L.T("Verde"), C("#3FA36B")),
        ("turquesa", L.T("Turquesa"), C("#2BA5A5")),
        ("azul", L.T("Azul"), C("#3B8FE0")),
        ("morado", L.T("Morado"), C("#8A6FE0")),
        ("rosa", L.T("Rosa"), C("#D4537E")),
    ];

    static Color C(string hex) => (Color)ColorConverter.ConvertFromString(hex);

    public static Color? ColorOf(string? id) => Palette.FirstOrDefault(p => p.Id == id) is { Id: not null } p ? p.Color : null;

    public static string? GroupColor(string? group) =>
        group != null && Data.GroupColors.TryGetValue(group, out var c) ? c : null;

    /// <summary>The task's own colour, else its group's.</summary>
    public static Color? Effective(TaskItem t) => ColorOf(t.Color) ?? ColorOf(GroupColor(t.Group));

    public static void SetColor(TaskItem t, string? id)
    {
        t.Color = id;
        Commit();
    }

    public static void SetGroupColor(string group, string? id)
    {
        if (id == null) Data.GroupColors.Remove(group);
        else Data.GroupColors[group] = id;
        Commit();
    }

    // ================= groups =================

    [GeneratedRegex(@"(?<![\w#])#([\p{L}\p{N}_\-\.]+)")]
    private static partial Regex Tag();

    /// <summary>
    /// "#acme reiniciar el ordenador" → ("reiniciar el ordenador", "acme"). The first tag is the group;
    /// it takes the spelling of an existing group with the same name ("#ACME" joins "acme").
    /// </summary>
    public static (string Text, string? Group) Parse(string input)
    {
        var m = Tag().Match(input);
        if (!m.Success) return (Clean(input), null);
        var text = Clean(input.Remove(m.Index, m.Length));
        return (text, Canonical(m.Groups[1].Value));
    }

    static string Clean(string s) => Regex.Replace(s, @"\s+", " ").Trim();

    public static string? Canonical(string? group)
    {
        if (string.IsNullOrWhiteSpace(group)) return null;
        group = group.Trim().TrimStart('#');
        return Groups().FirstOrDefault(g => string.Equals(g, group, StringComparison.CurrentCultureIgnoreCase)) ?? group;
    }

    public static bool SameGroup(string? a, string? b) => string.Equals(a ?? "", b ?? "", StringComparison.CurrentCultureIgnoreCase);

    /// <summary>Groups in use, in the order they first appear in the list.</summary>
    public static List<string> Groups() => Data.Tasks.OrderBy(t => t.Order).Select(t => t.Group).OfType<string>()
        .Distinct(StringComparer.CurrentCultureIgnoreCase).ToList();

    // ================= changes =================

    public static TaskItem Add(string text, string? group, string note = "", DateTime? created = null, bool commit = true)
    {
        var t = new TaskItem
        {
            Text = text, Group = Canonical(group), Note = note, Created = created ?? DateTime.Now,
            Order = Data.Tasks.Count == 0 ? 0 : Data.Tasks.Max(x => x.Order) + 1,
        };
        Data.Tasks.Add(t);
        if (commit) Commit();
        return t;
    }

    public static void SetDone(TaskItem t, bool done)
    {
        t.Done = done ? DateTime.Now : null;
        Commit();
    }

    public static void Delete(TaskItem t)
    {
        Data.Tasks.Remove(t);
        Commit();
    }

    public static int ClearDone() 
    {
        int n = Data.Tasks.RemoveAll(t => t.Done != null);
        if (n > 0) Commit();
        return n;
    }

    /// <summary>Puts <paramref name="t"/> just before <paramref name="before"/> (null: at the end), into <paramref name="group"/>.</summary>
    public static void Move(TaskItem t, TaskItem? before, string? group)
    {
        t.Group = Canonical(group);
        var rest = Data.Tasks.Where(x => x != t).OrderBy(x => x.Order).ToList();
        int i = before == null ? rest.Count : Math.Max(0, rest.IndexOf(before));
        rest.Insert(i, t);
        for (int k = 0; k < rest.Count; k++) rest[k].Order = k;
        Commit();
    }
}
