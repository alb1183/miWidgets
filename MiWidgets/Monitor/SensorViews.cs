using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace MiWidgets.Monitor;

abstract class Observable : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    protected void Raise([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

/// <summary>One sensor as the windows show it (MiMonitor's SensorView, fed from the helper's messages).</summary>
sealed class SensorView : Observable
{
    public const int HistoryLength = 90;

    readonly float[] _history = new float[HistoryLength];
    int _historyCount, _historyStart;

    public SensorView(SensorDto dto, HardwareView root)
    {
        Id = dto.Id;
        Type = Format.ParseSensor(dto.Type);
        Color = Format.TypeColor(Type);
        Brush = new SolidColorBrush(Color);
        Brush.Freeze();
        Rebind(dto, root);
    }

    public string Id { get; }
    public SensorType Type { get; }
    public Color Color { get; }
    public SolidColorBrush Brush { get; }
    public string Icon => Format.TypeIcon(Type);

    /// <summary>The name the library gives it ("CPU Package").</summary>
    public string OriginalName { get; private set; } = "";
    public int Index { get; private set; }
    /// <summary>The (sub-)hardware it belongs to, e.g. the Super I/O chip under the mainboard.</summary>
    public string HardwareName { get; private set; } = "";
    /// <summary>The top-level hardware, for sections and the side bar.</summary>
    public HardwareView Root { get; private set; } = null!;

    string? _customName;
    public string? CustomName { get => _customName; set { _customName = value; Raise(nameof(Name)); } }
    public string Name => string.IsNullOrWhiteSpace(_customName) ? OriginalName : _customName!;

    public float? Value { get; private set; }
    public float? Min { get; private set; }
    public float? Max { get; private set; }
    public string ValueText => Format.Value(Type, Value, OriginalName);
    public string MinText => Format.Value(Type, Min, OriginalName);
    public string MaxText => Format.Value(Type, Max, OriginalName);
    public bool IsHot => Format.IsHot(Type, Value);

    bool _onWidget;
    public bool OnWidget { get => _onWidget; set { if (_onWidget == value) return; _onWidget = value; Raise(); } }

    /// <summary>Raised after every reading; the sparklines redraw on it.</summary>
    public event Action? Updated;

    public void Rebind(SensorDto dto, HardwareView root)
    {
        OriginalName = dto.Name;
        Index = dto.Index;
        HardwareName = dto.Hardware;
        Root = root;
        Raise(nameof(Name));
    }

    public void Set(float? value, float? min, float? max)
    {
        Value = value;
        Min = min;
        Max = max;
        if (value is float v)
        {
            int end = (_historyStart + _historyCount) % HistoryLength;
            _history[end] = v;
            if (_historyCount < HistoryLength) _historyCount++;
            else _historyStart = (_historyStart + 1) % HistoryLength;
            AddLong(DateTime.UtcNow.Ticks / BucketTicks, v);
        }
        Raise(nameof(Value));
        Raise(nameof(ValueText));
        Raise(nameof(MinText));
        Raise(nameof(MaxText));
        Raise(nameof(IsHot));
        Updated?.Invoke();
    }

    // ---- long history (the "Gráfica de sensores" widget): one averaged point per 5 s, the last hour ----

    public const int LongLength = 720;
    public static readonly long BucketTicks = TimeSpan.FromSeconds(5).Ticks;
    readonly long[] _longBucket = new long[LongLength];
    readonly float[] _longValue = new float[LongLength];
    int _longCount, _longStart;
    long _bucket = -1;
    double _bucketSum;
    int _bucketN;

    /// <summary>Adds a reading to bucket <paramref name="bucket"/> (UTC ticks / <see cref="BucketTicks"/>).</summary>
    internal void AddLong(long bucket, float v)
    {
        if (bucket != _bucket)
        {
            if (_bucketN > 0) PushLong(_bucket, (float)(_bucketSum / _bucketN));
            _bucket = bucket;
            _bucketSum = 0;
            _bucketN = 0;
        }
        _bucketSum += v;
        _bucketN++;
    }

    /// <summary>--preview: replaces the long history with made-up points.</summary>
    internal void SeedLong(IEnumerable<(long Bucket, float Value)> points)
    {
        _longCount = _longStart = 0;
        _bucket = -1;
        _bucketN = 0;
        foreach (var (b, v) in points) PushLong(b, v);
    }

    void PushLong(long bucket, float v)
    {
        int end = (_longStart + _longCount) % LongLength;
        _longBucket[end] = bucket;
        _longValue[end] = v;
        if (_longCount < LongLength) _longCount++;
        else _longStart = (_longStart + 1) % LongLength;
    }

    /// <summary>Points (bucket, average) since <paramref name="fromBucket"/>, oldest first, with the open bucket last.</summary>
    public List<(long Bucket, float Value)> LongHistory(long fromBucket)
    {
        var list = new List<(long, float)>();
        for (int i = 0; i < _longCount; i++)
        {
            int k = (_longStart + i) % LongLength;
            if (_longBucket[k] >= fromBucket) list.Add((_longBucket[k], _longValue[k]));
        }
        if (_bucketN > 0 && _bucket >= fromBucket) list.Add((_bucket, (float)(_bucketSum / _bucketN)));
        return list;
    }

    public int HistoryCount => _historyCount;
    public float HistoryAt(int i) => _history[(_historyStart + i) % HistoryLength];
}

/// <summary>A top-level piece of hardware in the side bar, with the sensors of its sub-hardware too.</summary>
sealed class HardwareView : Observable
{
    public HardwareView(HardwareDto dto) { Id = dto.Id; Rebind(dto); }

    public string Id { get; }
    public string Name { get; private set; } = "";
    public HardwareType Type { get; private set; }
    public string Icon => Format.HardwareIcon(Type);
    public int Rank => Format.HardwareRank(Type);
    public List<SensorView> Sensors { get; } = new();
    public int Count => Sensors.Count;

    public void Rebind(HardwareDto dto)
    {
        Name = dto.Name;
        Type = Format.ParseHardware(dto.Type);
        Raise(nameof(Name));
    }

    public void Changed() => Raise(nameof(Count));

    /// <summary>Section names: "Procesador · Ryzen 7 5800X" reads worse than the model alone, so only the model.</summary>
    public string ShortName
    {
        get
        {
            var name = Name;
            foreach (var noise in new[] { "AMD ", "Intel(R) ", "Intel ", "NVIDIA ", "Core(TM) ", "(R)", "(TM)", " Processor" })
                name = name.Replace(noise, " ");
            name = string.Join(' ', name.Split(' ', StringSplitOptions.RemoveEmptyEntries));
            return Type == HardwareType.Memory ? L.T("Memoria") : name;
        }
    }
}
