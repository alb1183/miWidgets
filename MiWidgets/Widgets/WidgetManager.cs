namespace MiWidgets;

/// <summary>Creates, shows and removes the widget cards, and keeps <see cref="AppConfig.Widgets"/> in step.</summary>
sealed class WidgetManager
{
    readonly AppConfig _cfg;
    readonly Dictionary<string, WidgetHost> _hosts = new();

    public WidgetManager(AppConfig cfg)
    {
        _cfg = cfg;
        Themes.Changed += () =>
        {
            foreach (var h in _hosts.Values) { h.ApplyTheme(); h.Rebuild(); }
        };
    }

    /// <summary>A widget was added or removed, or the widgets were hidden or shown.</summary>
    public event Action? Changed;
    public event Action<string?>? OpenMainRequested;

    public IReadOnlyList<WidgetState> States => _cfg.Widgets;
    public int Count => _hosts.Count;
    public int CountOf(WidgetKind kind) => _cfg.Widgets.Count(w => w.Kind == kind.Id);
    public WidgetHost? HostOf(WidgetState s) => _hosts.GetValueOrDefault(s.Id);

    /// <summary>Opens a card for every saved widget. Kinds this version does not know are kept in the config.</summary>
    public void Start()
    {
        foreach (var state in _cfg.Widgets.ToList()) Open(state);
    }

    WidgetHost? Open(WidgetState state)
    {
        var kind = Catalog.Find(state.Kind);
        if (kind == null) return null;
        try
        {
            var host = new WidgetHost(this, _cfg, state, kind, kind.Create());
            host.Closed += (_, _) => _hosts.Remove(state.Id);
            _hosts[state.Id] = host;
            if (!_cfg.WidgetsHidden) host.Show();
            return host;
        }
        catch (Exception ex)
        {
            Log.Write($"widget_open_failed {state.Kind} {ex}");
            return null;
        }
    }

    public bool CanAdd(WidgetKind kind) => !kind.Single || CountOf(kind) == 0;

    public WidgetState? Add(WidgetKind kind)
    {
        if (!CanAdd(kind)) return null;
        var state = new WidgetState { Kind = kind.Id };
        _cfg.Widgets.Add(state);
        if (_cfg.WidgetsHidden) _cfg.WidgetsHidden = false;
        foreach (var h in _hosts.Values) h.Show();
        var host = Open(state);
        host?.SavePlacement();
        App.SaveConfig();
        Changed?.Invoke();
        return state;
    }

    public void Remove(WidgetState state, bool ask = false)
    {
        var kind = Catalog.Find(state.Kind);
        if (ask && !Ui.Confirm(null, L.F("¿Quitar «{0}» del escritorio? Se perderán sus ajustes.", kind?.Name ?? state.Kind),
                               L.T("Quitar widget"), L.T("Quitar")))
            return;
        if (_hosts.TryGetValue(state.Id, out var host)) host.Close();
        _cfg.Widgets.Remove(state);
        App.SaveConfig();
        Changed?.Invoke();
    }

    public bool Hidden
    {
        get => _cfg.WidgetsHidden;
        set
        {
            _cfg.WidgetsHidden = value;
            foreach (var h in _hosts.Values)
                if (value) h.Hide(); else h.Show();
            App.SaveConfig();
            Changed?.Invoke();
        }
    }

    public bool Locked
    {
        get => _cfg.LockWidgets;
        set { _cfg.LockWidgets = value; App.SaveConfig(); Changed?.Invoke(); }
    }

    public void SetTopmost(WidgetState state, bool on)
    {
        state.Topmost = on;
        HostOf(state)?.ApplyTopmost();
        App.SaveConfig();
        Changed?.Invoke();
    }

    public void ApplyOpacity()
    {
        foreach (var h in _hosts.Values) h.ApplyOpacity();
    }

    /// <summary>Shows the card (and the others, if hidden) and makes it blink.</summary>
    public void Locate(WidgetState state)
    {
        if (Hidden) Hidden = false;
        if (HostOf(state) is { } h) h.Flash();
    }

    public void RequestMain() => OpenMainRequested?.Invoke(null);
    public void RequestThemes() => OpenMainRequested?.Invoke("themes");

    /// <summary>On exit: remember where every card is, then close them.</summary>
    public void CloseAll()
    {
        foreach (var h in _hosts.Values.ToList())
        {
            if (h.IsVisible) h.SavePlacement();
            h.Close();
        }
    }
}
