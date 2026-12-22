using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MiWidgets.Sounds;

public class Sound
{
    public string Name { get; set; } = "";
    public string AudioPath { get; set; } = "";
    public string ImagePath { get; set; } = "";
    public int Volume { get; set; } = 100;
    public int Row { get; set; }
    public int Col { get; set; }
    /// <summary>Shown on the desktop mini widget (MiWidgets addition).</summary>
    public bool Favorite { get; set; }
}

public class Folder
{
    public string Name { get; set; } = "";
    public List<Sound> Sounds { get; set; } = new();

    public Sound? At(int row, int col) => Sounds.FirstOrDefault(s => s.Row == row && s.Col == col);

    public (int row, int col)? FirstFree(int rows, int cols)
    {
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
                if (At(r, c) == null) return (r, c);
        return null;
    }

    [JsonIgnore] public int Count => Sounds.Count;

    public override string ToString() => Name;
}

/// <summary>The soundboard's data. Saved to %LOCALAPPDATA%\MiWidgets\soundboard.json.</summary>
public class SoundboardConfig
{
    public int Rows { get; set; } = 6;
    public int Columns { get; set; } = 10;
    public string? OutputDevice { get; set; }
    public int MasterVolume { get; set; } = 100;
    public string? LastFolder { get; set; }
    public WindowPlacement Window { get; set; } = new();
    public List<Folder> Folders { get; set; } = new();

    // ---------- persistence ----------

    public static string Dir => MiWidgets.AppConfig.Dir;
    public static string FilePath => Path.Combine(Dir, "soundboard.json");

    /// <summary>The standalone Soundboard's data (L:\Claude\soundboard). Only read, to import it the first time.</summary>
    public static string StandalonePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SimpleSoundboard", "config.json");

    static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
    };

    public static SoundboardConfig Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<SoundboardConfig>(File.ReadAllText(FilePath), JsonOpts) ?? new SoundboardConfig();
        }
        catch (Exception ex)
        {
            // keep a copy of the broken file so nothing is lost
            try { File.Copy(FilePath, FilePath + ".broken", true); } catch { }
            Ui.Warn(null, L.F("No se pudo leer la configuración:\n{0}", ex.Message));
        }

        // first run: copy the standalone Soundboard's data, else Amplitude's, else start empty
        var cfg = TryImportStandalone() ?? AmplitudeImporter.TryImport() ?? new SoundboardConfig();
        if (cfg.Folders.Count == 0) cfg.Folders.Add(new Folder { Name = "General" });
        if (!App.PreviewMode) cfg.Save();
        return cfg;
    }

    public static bool StandaloneAvailable => File.Exists(StandalonePath);

    public static SoundboardConfig? TryImportStandalone()
    {
        try
        {
            if (!StandaloneAvailable) return null;
            var cfg = JsonSerializer.Deserialize<SoundboardConfig>(File.ReadAllText(StandalonePath), JsonOpts);
            if (cfg != null) MiWidgets.Log.Write($"soundboard_imported folders={cfg.Folders.Count}");
            return cfg;
        }
        catch (Exception ex)
        {
            Ui.Warn(null, L.F("No se pudieron importar los datos del Soundboard:\n{0}", ex.Message));
            return null;
        }
    }

    public void Save()
    {
        Directory.CreateDirectory(Dir);
        var tmp = FilePath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(this, JsonOpts));
        File.Move(tmp, FilePath, true);
    }
}

/// <summary>Reads the data of Amplitude Soundboard (%LOCALAPPDATA%\amplitude-soundboard).</summary>
public static class AmplitudeImporter
{
    public static string Dir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "amplitude-soundboard");

    public static bool Available => File.Exists(Path.Combine(Dir, "soundclips.json"));

    public static SoundboardConfig? TryImport()
    {
        try { return Available ? Import() : null; }
        catch (Exception ex)
        {
            Ui.Warn(null, L.F("No se pudo importar desde Amplitude:\n{0}", ex.Message));
            return null;
        }
    }

    public static SoundboardConfig Import()
    {
        var cfg = new SoundboardConfig();

        // clips
        var clips = new Dictionary<string, JsonElement>();
        using var clipsDoc = JsonDocument.Parse(File.ReadAllText(Path.Combine(Dir, "soundclips.json")));
        foreach (var p in clipsDoc.RootElement.EnumerateObject()) clips[p.Name] = p.Value;

        // output device (default profile, first device)
        var profilesPath = Path.Combine(Dir, "profiles.json");
        if (File.Exists(profilesPath))
        {
            using var prof = JsonDocument.Parse(File.ReadAllText(profilesPath));
            if (prof.RootElement.TryGetProperty("DEFAULT", out var def) &&
                def.TryGetProperty("OutputSettings", out var outs) && outs.GetArrayLength() > 0 &&
                outs[0].TryGetProperty("DeviceName", out var dn) && dn.GetString() is { Length: > 0 } name &&
                name != "Default")
                cfg.OutputDevice = name;
        }

        // grid layout
        var optionsPath = Path.Combine(Dir, "options.json");
        if (File.Exists(optionsPath))
        {
            using var opt = JsonDocument.Parse(File.ReadAllText(optionsPath));
            var root = opt.RootElement;
            if (root.TryGetProperty("GridRows", out var gr)) cfg.Rows = gr.GetInt32();
            if (root.TryGetProperty("GridColumns", out var gc)) cfg.Columns = gc.GetInt32();
            if (root.TryGetProperty("LastFolder", out var lf)) cfg.LastFolder = lf.GetString();

            if (root.TryGetProperty("GridSoundClipIdsFolder", out var folders) && folders.ValueKind == JsonValueKind.Object)
            {
                foreach (var f in folders.EnumerateObject())
                    cfg.Folders.Add(ReadGrid(f.Name, f.Value, clips));
            }
            else if (root.TryGetProperty("GridSoundClipIds", out var grid) && grid.ValueKind == JsonValueKind.Array)
            {
                cfg.Folders.Add(ReadGrid("General", grid, clips));
            }
        }

        // clips that were not placed in any grid go to their own folder
        var placed = cfg.Folders.SelectMany(f => f.Sounds).Select(s => s.AudioPath + "|" + s.Name).ToHashSet();
        var loose = new Folder { Name = "Sin colocar" };
        foreach (var (_, c) in clips)
        {
            var s = ToSound(c);
            if (placed.Contains(s.AudioPath + "|" + s.Name)) continue;
            var free = loose.FirstFree(cfg.Rows, cfg.Columns);
            if (free == null) break;
            (s.Row, s.Col) = free.Value;
            loose.Sounds.Add(s);
        }
        if (loose.Sounds.Count > 0) cfg.Folders.Add(loose);

        if (cfg.LastFolder == null || cfg.Folders.All(f => f.Name != cfg.LastFolder))
            cfg.LastFolder = cfg.Folders.FirstOrDefault()?.Name;
        return cfg;
    }

    static Folder ReadGrid(string name, JsonElement rows, Dictionary<string, JsonElement> clips)
    {
        var folder = new Folder { Name = name };
        int r = 0;
        foreach (var row in rows.EnumerateArray())
        {
            int c = 0;
            foreach (var cell in row.EnumerateArray())
            {
                if (cell.ValueKind == JsonValueKind.String && clips.TryGetValue(cell.GetString()!, out var clip))
                {
                    var s = ToSound(clip);
                    s.Row = r; s.Col = c;
                    folder.Sounds.Add(s);
                }
                c++;
            }
            r++;
        }
        return folder;
    }

    static Sound ToSound(JsonElement c) => new()
    {
        Name = c.TryGetProperty("Name", out var n) ? n.GetString() ?? "" : "",
        AudioPath = c.TryGetProperty("AudioFilePath", out var a) ? a.GetString() ?? "" : "",
        ImagePath = c.TryGetProperty("ImageFilePath", out var i) ? i.GetString() ?? "" : "",
        Volume = c.TryGetProperty("Volume", out var v) && v.TryGetInt32(out var vi) ? vi : 100,
    };
}
