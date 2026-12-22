using System.IO;
using NAudio.CoreAudioApi;
using NAudio.Vorbis;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace MiWidgets.Sounds;

/// <summary>Plays clips (several at once) on a chosen output device.</summary>
public class AudioEngine
{
    class Playing
    {
        public required Sound Sound;
        public required IWavePlayer Player;
        public required WaveStream Reader;
        public required VolumeSampleProvider Vol;
    }

    readonly List<Playing> _playing = new();
    readonly System.Windows.Threading.Dispatcher _ui = System.Windows.Application.Current.Dispatcher;

    public string? DeviceName { get; set; }
    public float Master { get; set; } = 1f;

    /// <summary>Raised (on UI thread) when a sound starts or stops.</summary>
    public event Action<Sound>? PlayingChanged;

    public bool IsPlaying(Sound s) => _playing.Any(p => p.Sound == s);

    public static List<string> ListDevices()
    {
        using var en = new MMDeviceEnumerator();
        return en.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active)
                 .Select(d => d.FriendlyName).OrderBy(n => n).ToList();
    }

    MMDevice GetDevice(MMDeviceEnumerator en)
    {
        if (!string.IsNullOrEmpty(DeviceName))
        {
            var d = en.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active)
                      .FirstOrDefault(x => x.FriendlyName == DeviceName);
            if (d != null) return d;
        }
        return en.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
    }

    static WaveStream OpenReader(string path) =>
        Path.GetExtension(path).ToLowerInvariant() == ".ogg"
            ? new VorbisWaveReader(path)
            : new AudioFileReader(path);

    public void Play(Sound s, float? volumeOverride = null)
    {
        if (!File.Exists(s.AudioPath))
            throw new FileNotFoundException(L.F("No se encuentra el archivo de audio:\n{0}", s.AudioPath));

        var reader = OpenReader(s.AudioPath);
        try
        {
            var vol = new VolumeSampleProvider(reader.ToSampleProvider())
            {
                Volume = (volumeOverride ?? s.Volume / 100f) * Master
            };
            using var en = new MMDeviceEnumerator();
            var player = new WasapiOut(GetDevice(en), AudioClientShareMode.Shared, true, 60);
            player.Init(vol);
            var p = new Playing { Sound = s, Player = player, Reader = reader, Vol = vol };
            player.PlaybackStopped += (_, _) => _ui.BeginInvoke(() => Remove(p));
            _playing.Add(p);
            player.Play();
            PlayingChanged?.Invoke(s);
        }
        catch
        {
            reader.Dispose();
            throw;
        }
    }

    public void SetMaster(float master)
    {
        Master = master;
        foreach (var p in _playing) p.Vol.Volume = p.Sound.Volume / 100f * master;
    }

    void Remove(Playing p)
    {
        if (!_playing.Remove(p)) return;
        try { p.Player.Dispose(); } catch { }
        try { p.Reader.Dispose(); } catch { }
        PlayingChanged?.Invoke(p.Sound);
    }

    public void Stop(Sound s)
    {
        foreach (var p in _playing.Where(p => p.Sound == s).ToList()) p.Player.Stop();
    }

    public void StopAll()
    {
        foreach (var p in _playing.ToList()) p.Player.Stop();
    }
}
