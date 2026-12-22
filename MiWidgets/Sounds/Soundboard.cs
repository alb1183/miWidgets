using System.Windows;

namespace MiWidgets.Sounds;

/// <summary>
/// The soundboard shared by its window and the desktop mini widgets: one config, one audio engine
/// (so "Parar todo" stops everything, wherever it was started) and a change notification.
/// Loaded on first use, so the app does not touch the soundboard data until it is needed.
/// </summary>
static class Soundboard
{
    static SoundboardConfig? _cfg;
    static AudioEngine? _audio;
    static SoundboardWindow? _window;

    public static SoundboardConfig Config => _cfg ??= SoundboardConfig.Load();

    public static AudioEngine Audio => _audio ??= new AudioEngine
    {
        DeviceName = Config.OutputDevice,
        Master = Config.MasterVolume / 100f,
    };

    /// <summary>Sounds, folders or favourites changed (the widgets rebuild).</summary>
    public static event Action? Changed;

    public static void Save()
    {
        if (App.PreviewMode || _cfg == null) return;
        try { _cfg.Save(); }
        catch (Exception ex) { Log.Write("soundboard_save_failed " + ex.Message); }
    }

    public static void NotifyChanged() => Changed?.Invoke();

    /// <summary>Favourites in folder order, then row by row.</summary>
    public static List<Sound> Favorites() =>
        Config.Folders.SelectMany(f => f.Sounds.OrderBy(s => s.Row).ThenBy(s => s.Col)).Where(s => s.Favorite).ToList();

    public static Folder? FolderNamed(string name) => Config.Folders.FirstOrDefault(f => f.Name == name);

    /// <summary>Plays a clip from the start (pressing it again restarts it).</summary>
    public static void Play(Sound s, Window? owner = null)
    {
        try
        {
            Audio.Stop(s);
            Audio.Play(s);
        }
        catch (Exception ex)
        {
            Ui.Warn(owner, ex.Message, L.T("No se puede reproducir"));
        }
    }

    public static void StopAll() => _audio?.StopAll();

    public static void SetFavorite(Sound s, bool on)
    {
        s.Favorite = on;
        Save();
        NotifyChanged();
    }

    public static void Open()
    {
        if (_window == null)
        {
            _window = new SoundboardWindow();
            _window.Closed += (_, _) => _window = null;
        }
        _window.Show();
        if (_window.WindowState == WindowState.Minimized) _window.WindowState = WindowState.Normal;
        _window.Activate();
    }

    public static void Shutdown()
    {
        _window?.Close();
        _audio?.StopAll();
        Save();
    }

    /// <summary>--preview: a made-up board instead of the user's.</summary>
    internal static void UseForPreview(SoundboardConfig cfg) => _cfg = cfg;
    internal static SoundboardWindow? Window => _window;
}
