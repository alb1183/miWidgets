using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Media.Control;
using WinApp = Windows.ApplicationModel.AppInfo;

namespace MiWidgets.Media;

/// <summary>What is playing now, as one immutable picture for the widgets.</summary>
sealed record NowPlaying(
    string SessionId, string App, string Title, string Artist, string Album, ImageSource? Art,
    bool Playing, bool CanPrevious, bool CanNext, bool CanPlayPause, bool CanSeek,
    TimeSpan Position, TimeSpan Duration, DateTime PositionAt, double Rate)
{
    /// <summary>The position now: the last one Windows gave, moved on by the time since, while playing.</summary>
    public TimeSpan PositionNow
    {
        get
        {
            if (!Playing || Duration <= TimeSpan.Zero) return Position;
            var p = Position + TimeSpan.FromTicks((long)((DateTime.UtcNow - PositionAt).Ticks * Rate));
            return p < TimeSpan.Zero ? TimeSpan.Zero : p > Duration ? Duration : p;
        }
    }

    public bool HasTimeline => Duration > TimeSpan.FromSeconds(1);
}

/// <summary>
/// The Windows media controls (SMTC, the same as the volume flyout): follows the session Windows
/// considers current, or the one chosen in the widget's menu, and sends play/pause, next, previous and seek.
/// Shared by every media widget. Events of WinRT come on other threads: all state changes on the UI thread.
/// </summary>
static class MediaHub
{
    static GlobalSystemMediaTransportControlsSessionManager? _manager;
    static GlobalSystemMediaTransportControlsSession? _session;
    static bool _started, _preview;
    static int _refreshing; // generation, so a slow thumbnail of an old song never wins
    static string? _artKey;
    static ImageSource? _art;

    public static NowPlaying? Current { get; private set; }
    /// <summary>App ids of every media session, with a friendly name (for the menu).</summary>
    public static IReadOnlyList<(string Id, string Name)> Sessions { get; private set; } = [];
    /// <summary>The session the user chose; null follows Windows' current one. Not saved.</summary>
    public static string? Pinned { get; private set; }

    public static event Action? Changed;

    public static void Start()
    {
        if (_started) return;
        _started = true;
        if (_preview) return;
        _ = Connect();
    }

    static async Task Connect()
    {
        try
        {
            _manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            _manager.CurrentSessionChanged += (_, _) => OnUi(Pick);
            _manager.SessionsChanged += (_, _) => OnUi(Pick);
            Pick();
        }
        catch (Exception ex)
        {
            Log.Write("media_start " + ex.GetType().Name + " " + ex.Message);
        }
    }

    static void OnUi(Action a) => Application.Current?.Dispatcher.BeginInvoke(a);

    /// <summary>Chooses the session to follow and listens to it.</summary>
    static void Pick()
    {
        if (_manager == null) return;
        IReadOnlyList<GlobalSystemMediaTransportControlsSession> all;
        try { all = _manager.GetSessions(); }
        catch (Exception) { all = []; }
        Sessions = all.Select(s => s.SourceAppUserModelId).Where(id => !string.IsNullOrEmpty(id)).Distinct()
                      .Select(id => (id, FriendlyName(id))).ToList();
        if (Pinned != null && all.All(s => s.SourceAppUserModelId != Pinned)) Pinned = null; // the app closed

        GlobalSystemMediaTransportControlsSession? next = null;
        try
        {
            next = Pinned != null ? all.First(s => s.SourceAppUserModelId == Pinned)
                : _manager.GetCurrentSession() ?? all.FirstOrDefault(IsPlaying) ?? all.FirstOrDefault();
        }
        catch (Exception) { }

        if (!ReferenceEquals(next, _session))
        {
            if (_session != null)
            {
                _session.MediaPropertiesChanged -= OnMedia;
                _session.PlaybackInfoChanged -= OnPlayback;
                _session.TimelinePropertiesChanged -= OnTimeline;
            }
            _session = next;
            if (_session != null)
            {
                _session.MediaPropertiesChanged += OnMedia;
                _session.PlaybackInfoChanged += OnPlayback;
                _session.TimelinePropertiesChanged += OnTimeline;
            }
        }
        _ = Refresh();
    }

    static bool IsPlaying(GlobalSystemMediaTransportControlsSession s)
    {
        try { return s.GetPlaybackInfo()?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing; }
        catch (Exception) { return false; }
    }

    static void OnMedia(GlobalSystemMediaTransportControlsSession s, MediaPropertiesChangedEventArgs e) => OnUi(() => _ = Refresh());
    static void OnPlayback(GlobalSystemMediaTransportControlsSession s, PlaybackInfoChangedEventArgs e) => OnUi(() => _ = Refresh());
    static void OnTimeline(GlobalSystemMediaTransportControlsSession s, TimelinePropertiesChangedEventArgs e) => OnUi(() => _ = Refresh());

    /// <summary>Reads everything again from the followed session (title, art, state, timeline).</summary>
    static async Task Refresh()
    {
        int generation = ++_refreshing;
        var session = _session;
        if (session == null) { Set(null); return; }
        try
        {
            var props = await session.TryGetMediaPropertiesAsync();
            var info = session.GetPlaybackInfo();
            var line = session.GetTimelineProperties();
            if (generation != _refreshing) return;

            string title = props?.Title ?? "", artist = props?.Artist ?? "", album = props?.AlbumTitle ?? "";
            if (string.IsNullOrEmpty(artist)) artist = props?.AlbumArtist ?? "";
            var key = session.SourceAppUserModelId + "\n" + title + "\n" + artist + "\n" + album;
            if (key != _artKey)
            {
                var art = await LoadArt(props);
                if (generation != _refreshing) return;
                // some apps send the picture a moment after the title: keep looking until we have one
                _artKey = art != null || props?.Thumbnail == null ? key : null;
                _art = art;
            }

            var controls = info?.Controls;
            var position = line?.Position ?? TimeSpan.Zero;
            var duration = line != null ? line.EndTime - line.StartTime : TimeSpan.Zero;
            var updated = line != null && line.LastUpdatedTime.Year > 2000 ? line.LastUpdatedTime.UtcDateTime : DateTime.UtcNow;
            if (updated > DateTime.UtcNow) updated = DateTime.UtcNow;
            Set(new NowPlaying(
                session.SourceAppUserModelId, FriendlyName(session.SourceAppUserModelId), title, artist, album, _art,
                info?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing,
                controls?.IsPreviousEnabled == true, controls?.IsNextEnabled == true,
                controls?.IsPlayPauseToggleEnabled == true || controls?.IsPlayEnabled == true || controls?.IsPauseEnabled == true,
                controls?.IsPlaybackPositionEnabled == true,
                position - (line?.StartTime ?? TimeSpan.Zero), duration, updated, info?.PlaybackRate ?? 1.0));
        }
        catch (Exception ex)
        {
            // the app may close in the middle of a read
            Log.Write("media_refresh " + ex.GetType().Name);
        }
    }

    static async Task<ImageSource?> LoadArt(GlobalSystemMediaTransportControlsSessionMediaProperties? props)
    {
        if (props?.Thumbnail == null) return null;
        try
        {
            using var winStream = await props.Thumbnail.OpenReadAsync();
            using var stream = winStream.AsStreamForRead();
            var copy = new MemoryStream();
            await stream.CopyToAsync(copy);
            if (copy.Length == 0) return null;
            copy.Position = 0;
            var img = new BitmapImage();
            img.BeginInit();
            img.CacheOption = BitmapCacheOption.OnLoad;
            img.DecodePixelWidth = 240;
            img.StreamSource = copy;
            img.EndInit();
            img.Freeze();
            return img;
        }
        catch (Exception) { return null; }
    }

    static void Set(NowPlaying? now)
    {
        Current = now;
        Changed?.Invoke();
    }

    // ---- commands ----

    public static void PlayPause() => Send(s => s.TryTogglePlayPauseAsync().AsTask());
    public static void Next() => Send(s => s.TrySkipNextAsync().AsTask());
    public static void Previous() => Send(s => s.TrySkipPreviousAsync().AsTask());

    public static void Seek(TimeSpan to)
    {
        if (Current is { } c)
            Set(c with { Position = to, PositionAt = DateTime.UtcNow }); // move the bar at once
        Send(s =>
        {
            var start = s.GetTimelineProperties()?.StartTime ?? TimeSpan.Zero;
            return s.TryChangePlaybackPositionAsync((start + to).Ticks).AsTask();
        });
    }

    static async void Send(Func<GlobalSystemMediaTransportControlsSession, Task<bool>> command)
    {
        if (_preview || _session == null) return;
        try { await command(_session); }
        catch (Exception ex) { Log.Write("media_command " + ex.GetType().Name); }
    }

    /// <summary>Follow this app's session (null: whatever Windows considers current).</summary>
    public static void Follow(string? appId)
    {
        Pinned = appId;
        _artKey = null;
        Pick();
    }

    /// <summary>"Spotify", "Google Chrome", "Reproductor multimedia"… from the app id Windows gives.</summary>
    static readonly Dictionary<string, string> Names = new();
    public static string FriendlyName(string appId)
    {
        if (string.IsNullOrEmpty(appId)) return "";
        if (Names.TryGetValue(appId, out var known)) return known;
        string name = "";
        try { name = WinApp.GetFromAppUserModelId(appId)?.DisplayInfo?.DisplayName ?? ""; }
        catch (Exception) { } // a desktop app (Spotify.exe, Chrome): not a package
        if (string.IsNullOrWhiteSpace(name) && appId.Length == 16 && appId.All(Uri.IsHexDigit))
            name = "Firefox"; // its id is a hash of the install folder
        if (string.IsNullOrWhiteSpace(name))
        {
            name = appId;
            int cut = name.IndexOfAny(['!', '_']);
            if (cut > 0) name = name[..cut];
            if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name = name[..^4];
            if (name.Contains('.')) name = name[(name.LastIndexOf('.') + 1)..]; // Microsoft.ZuneMusic → ZuneMusic
            name = name.ToLowerInvariant() switch
            {
                "chrome" => "Google Chrome",
                "msedge" => "Microsoft Edge",
                "firefox" => "Firefox",
                "zunemusic" => L.T("Reproductor multimedia"),
                "vlc" => "VLC",
                _ => name.Length > 0 ? char.ToUpperInvariant(name[0]) + name[1..] : name,
            };
        }
        Names[appId] = name;
        return name;
    }

    /// <summary>`--media-check`: connects to the media controls and reports what it sees, without titles. No window, no commands.</summary>
    public static async Task<string> Check()
    {
        Start();
        await Task.Delay(2500);
        var c = Current;
        return $"manager={_manager != null} sessions={Sessions.Count} [{string.Join(", ", Sessions.Select(s => s.Name))}]"
             + (c == null ? " current=none"
                : $" current={c.App} title={c.Title.Length > 0} artist={c.Artist.Length > 0} art={c.Art != null} playing={c.Playing}"
                + $" prev={c.CanPrevious} next={c.CanNext} playpause={c.CanPlayPause} seek={c.CanSeek}"
                + $" timeline={c.HasTimeline} pos={(int)c.PositionNow.TotalSeconds}s/{(int)c.Duration.TotalSeconds}s");
    }

    /// <summary>--preview: a song half way through, with a drawn cover.</summary>
    public static void UseForPreview(NowPlaying now)
    {
        _preview = true;
        Sessions = [(now.SessionId, now.App), ("chrome", "Google Chrome")];
        Current = now;
    }
}
