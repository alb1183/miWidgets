using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Identity.Client;
using Microsoft.Identity.Client.Broker;

namespace MiWidgets.Agenda;

/// <summary>agenda.json: which account, whether the user signed out, hidden calendars. No names, emails or subjects.</summary>
public sealed class AgendaConfig
{
    public string? AccountId { get; set; }
    public bool SignedOut { get; set; }
    public List<string> HiddenCalendars { get; set; } = new();

    static string FilePath => Path.Combine(AppConfig.Dir, "agenda.json");

    public static AgendaConfig Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<AgendaConfig>(File.ReadAllText(FilePath), AppConfig.Json) ?? new();
        }
        catch (Exception ex) { Log.Write("agenda_config_load_failed " + ex.GetType().Name); }
        // first run: MiAgenda's hidden calendars and "signed out" (read only)
        var cfg = new AgendaConfig();
        try
        {
            var old = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MiAgenda", "state.json");
            if (File.Exists(old) && JsonNode.Parse(File.ReadAllText(old)) is JsonObject o)
            {
                if (o["hidden_calendars"] is JsonArray hidden)
                    cfg.HiddenCalendars = hidden.Select(h => h?.GetValue<string>()).OfType<string>().ToList();
                cfg.SignedOut = o["signed_out"]?.GetValue<bool>() == true;
            }
        }
        catch (Exception ex) { Log.Write("agenda_import_failed " + ex.GetType().Name); }
        return cfg;
    }

    public void Save()
    {
        if (App.PreviewMode) return;
        Directory.CreateDirectory(AppConfig.Dir);
        var tmp = FilePath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(this, AppConfig.Json));
        File.Move(tmp, FilePath, true);
    }
}

public enum AgendaStatus { Idle, SigningIn, SignedOut, Ready, Offline, Error }

/// <summary>
/// The Microsoft calendar for the Agenda and Mes widgets (MiAgenda's auth.py + graph.py).
/// Sign-in goes through the Windows account broker (WAM) with MiAgenda's app registration, read-only
/// (Calendars.Read). Tokens live in memory; WAM keeps the account. Events are loaded per date range,
/// on demand, and reloaded every 10 minutes while a widget still shows them. Everything runs on the
/// UI thread (async/await), so there are no locks.
/// </summary>
static class AgendaHub
{
    const string ClientId = "74109b9c-a1f9-4aaf-a34e-5a30ea5997f8";
    const string Authority = "https://login.microsoftonline.com/consumers";
    static readonly string[] Scopes = ["Calendars.Read"];
    const string Graph = "https://graph.microsoft.com/v1.0/";
    static readonly TimeSpan Fresh = TimeSpan.FromMinutes(10), CalendarListTtl = TimeSpan.FromHours(1), Retry = TimeSpan.FromMinutes(1);
    public const string WebCalendar = "https://outlook.live.com/calendar/0/view/month";

    sealed class Slot
    {
        public List<CalendarEvent>? Events;
        public DateTime LoadedAt = DateTime.MinValue, AskedAt;
        public bool Loading;
    }

    static AgendaConfig? _cfg;
    static IPublicClientApplication? _msal;
    static IAccount? _account;
    static string? _token;
    static DateTimeOffset _tokenUntil;
    static Task<string?>? _tokenTask;
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(20) };
    static readonly Dictionary<(DateTime, DateTime), Slot> Slots = new();
    static List<CalendarInfo>? _calendars;
    static DateTime _calendarsAt;
    static DispatcherTimer? _timer;
    static bool _started, _preview;
    static List<CalendarEvent>? _fakeEvents;

    public static AgendaConfig Config => _cfg ??= AgendaConfig.Load();
    public static AgendaStatus Status { get; private set; } = AgendaStatus.Idle;
    /// <summary>For menus only; never logged or saved.</summary>
    public static string? AccountName { get; private set; }
    public static IReadOnlyList<CalendarInfo> Calendars => _calendars ?? [];
    public static DateTime? UpdatedAt { get; private set; }

    /// <summary>New events, a different status or calendars hidden/shown: widgets rebuild.</summary>
    public static event Action? Changed;

    static void Notify() => Changed?.Invoke();

    static void SetStatus(AgendaStatus s)
    {
        if (Status == s) return;
        Status = s;
        Notify();
    }

    // ---- start, stop ----

    public static void Start()
    {
        if (_started) return;
        _started = true;
        if (_preview) return;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
        _timer.Tick += (_, _) => Tick();
        _timer.Start();
        Microsoft.Win32.SystemEvents.PowerModeChanged += OnPower;
        if (Config.SignedOut) { Status = AgendaStatus.SignedOut; return; }
        _ = SignInSilently();
    }

    public static void Stop()
    {
        if (!_started) return;
        _started = false;
        _timer?.Stop();
        Microsoft.Win32.SystemEvents.PowerModeChanged -= OnPower;
    }

    static void OnPower(object? sender, Microsoft.Win32.PowerModeChangedEventArgs e)
    {
        if (e.Mode != Microsoft.Win32.PowerModes.Resume) return;
        // after sleep everything is stale; wait a little for the network
        Application.Current?.Dispatcher.BeginInvoke(async () =>
        {
            await Task.Delay(TimeSpan.FromSeconds(8));
            foreach (var s in Slots.Values) s.LoadedAt = DateTime.MinValue;
            Tick();
            Notify(); // dates may have changed
        });
    }

    /// <summary>Every minute: reload what is stale and still shown; forget ranges nobody asked for.</summary>
    static void Tick()
    {
        var now = DateTime.Now;
        foreach (var key in Slots.Where(p => now - p.Value.AskedAt > TimeSpan.FromMinutes(30) && !p.Value.Loading).Select(p => p.Key).ToList())
            Slots.Remove(key);
        if (Status is AgendaStatus.SignedOut or AgendaStatus.SigningIn) return;
        if (_account == null && !Config.SignedOut && Status != AgendaStatus.Ready) { _ = SignInSilently(); return; }
        foreach (var (key, slot) in Slots.ToList())
            if (!slot.Loading && now - slot.LoadedAt > Fresh) _ = Load(key, slot);
    }

    // ---- events ----

    /// <summary>
    /// Events in [from, to) of the shown calendars, or null while they load for the first time.
    /// Asking keeps the range alive and loads it again when it is older than 10 minutes.
    /// </summary>
    public static IReadOnlyList<CalendarEvent>? Events(DateTime from, DateTime to)
    {
        if (_preview)
            return _fakeEvents!.Where(e => e.LastDay >= from && e.FirstDay < to && !Config.HiddenCalendars.Contains(e.CalendarId)).ToList();
        Start();
        var key = (from.Date, to.Date);
        if (!Slots.TryGetValue(key, out var slot)) Slots[key] = slot = new Slot();
        slot.AskedAt = DateTime.Now;
        if (Status == AgendaStatus.Ready && !slot.Loading && DateTime.Now - slot.LoadedAt > Fresh)
            _ = Load(key, slot);
        return slot.Events?.Where(e => !Config.HiddenCalendars.Contains(e.CalendarId)).ToList();
    }

    static async Task Load((DateTime From, DateTime To) key, Slot slot)
    {
        slot.Loading = true;
        try
        {
            var token = await Token();
            if (token == null) return;
            if (_calendars == null || DateTime.Now - _calendarsAt > CalendarListTtl)
            {
                var rows = await Values(token, Graph + "me/calendars?$select=id,name,hexColor,isDefaultCalendar");
                if (rows == null) return;
                _calendars = rows.Select(AgendaModel.ParseCalendar).OfType<CalendarInfo>().ToList();
                _calendarsAt = DateTime.Now;
            }
            var events = new List<CalendarEvent>();
            bool anyOk = false;
            var query = $"?startDateTime={AgendaModel.UtcStamp(key.From)}&endDateTime={AgendaModel.UtcStamp(key.To)}" +
                        "&$select=subject,start,end,isAllDay,webLink,location&$orderby=start/dateTime&$top=100";
            foreach (var cal in _calendars)
            {
                var rows = await Values(token, Graph + "me/calendars/" + Uri.EscapeDataString(cal.Id) + "/calendarView" + query);
                if (rows == null) continue; // one calendar failing does not hide the others
                anyOk = true;
                events.AddRange(rows.Select(r => AgendaModel.ParseEvent(r, cal)).OfType<CalendarEvent>());
            }
            if (!anyOk && _calendars.Count > 0) return;
            slot.Events = events.OrderBy(e => e.FirstDay).ThenBy(e => e.SortKey).ToList();
            slot.LoadedAt = DateTime.Now;
            UpdatedAt = DateTime.Now;
            Status = AgendaStatus.Ready;
            Notify();
        }
        finally
        {
            slot.Loading = false;
            // failed: try again in a minute (not at once, to never spin)
            if (DateTime.Now - slot.LoadedAt > Fresh) slot.LoadedAt = DateTime.Now - Fresh + Retry;
        }
    }

    /// <summary>All rows of a Graph list, following @odata.nextLink (only to graph.microsoft.com).</summary>
    static async Task<List<JsonNode?>?> Values(string token, string url)
    {
        var rows = new List<JsonNode?>();
        var seen = new HashSet<string>();
        for (int retried = 0; ;)
        {
            HttpResponseMessage response;
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                response = await Http.SendAsync(request);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                Log.Write("agenda_http " + ex.GetType().Name);
                SetStatus(AgendaStatus.Offline);
                return null;
            }
            using (response)
            {
                var code = (int)response.StatusCode;
                if (code is 429 or 503 or 504 && retried++ == 0)
                {
                    var wait = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(1);
                    await Task.Delay(wait > TimeSpan.FromSeconds(5) ? TimeSpan.FromSeconds(5) : wait);
                    continue;
                }
                if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    Log.Write("agenda_http 401");
                    _token = null; // the next load gets a new token
                    return null;
                }
                if (!response.IsSuccessStatusCode)
                {
                    Log.Write("agenda_http " + code);
                    SetStatus(AgendaStatus.Error);
                    return null;
                }
                var payload = JsonNode.Parse(await response.Content.ReadAsStringAsync());
                if (payload?["value"] is JsonArray value) rows.AddRange(value);
                var next = payload?["@odata.nextLink"]?.GetValue<string>();
                if (next == null || !next.StartsWith(Graph, StringComparison.Ordinal) || !seen.Add(next)) return rows;
                url = next;
                retried = 0;
            }
        }
    }

    // ---- sign-in (Windows broker) ----

    static IPublicClientApplication Msal => _msal ??= CreateMsal();

    static IPublicClientApplication CreateMsal()
    {
        var app = PublicClientApplicationBuilder.Create(ClientId)
            .WithAuthority(Authority)
            .WithDefaultRedirectUri()
            .WithBroker(new BrokerOptions(BrokerOptions.OperatingSystems.Windows) { Title = "MiWidgets" })
            .WithParentActivityOrWindow(ParentWindow)
            .Build();
        MsalCache.Attach(app.UserTokenCache); // without it, the remembered account is lost at every start
        return app;
    }

    static IntPtr _parent;
    static IntPtr ParentWindow() => _parent != IntPtr.Zero ? _parent
        : Application.Current?.MainWindow is { } w ? new WindowInteropHelper(w).Handle : IntPtr.Zero;

    /// <summary>A valid access token, or null (signed out, offline). One request at a time.</summary>
    static Task<string?> Token()
    {
        if (_token != null && DateTimeOffset.UtcNow < _tokenUntil) return Task.FromResult<string?>(_token);
        return _tokenTask ??= Silent().ContinueWith(t => { _tokenTask = null; return t.Result; }, TaskScheduler.FromCurrentSynchronizationContext());
    }

    static async Task<string?> Silent()
    {
        if (_account == null) return null;
        try
        {
            return Accept(await Msal.AcquireTokenSilent(Scopes, _account).ExecuteAsync());
        }
        catch (MsalUiRequiredException)
        {
            Log.Write("agenda_signin_needed");
            _account = null;
            SetStatus(AgendaStatus.SignedOut);
        }
        catch (Exception ex)
        {
            Log.Write("agenda_token " + ex.GetType().Name + " " + (ex as MsalException)?.ErrorCode);
            SetStatus(AgendaStatus.Offline);
        }
        return null;
    }

    /// <summary>At start: the remembered account, else one WAM already knows for this app, else the Windows account. Never a window.</summary>
    static async Task SignInSilently()
    {
        SetStatus(AgendaStatus.SigningIn);
        try
        {
            var accounts = (await Msal.GetAccountsAsync()).ToList();
            var account = accounts.FirstOrDefault(a => a.HomeAccountId?.Identifier == Config.AccountId)
                          ?? (Config.AccountId == null ? accounts.FirstOrDefault() ?? PublicClientApplication.OperatingSystemAccount : null);
            if (account == null) { Log.Write("agenda_signin_silent no_account known=" + accounts.Count); SetStatus(AgendaStatus.SignedOut); return; }
            Accept(await Msal.AcquireTokenSilent(Scopes, account).ExecuteAsync());
            Log.Write("agenda_signed_in");
            SetStatus(AgendaStatus.Ready);
        }
        catch (MsalUiRequiredException ex)
        {
            Log.Write("agenda_signin_silent ui_required " + ex.ErrorCode);
            SetStatus(AgendaStatus.SignedOut);
        }
        catch (Exception ex)
        {
            Log.Write("agenda_signin " +ex.GetType().Name + " " + (ex as MsalException)?.ErrorCode);
            SetStatus(AgendaStatus.Offline); // retried by the timer
        }
    }

    /// <summary>The Windows account picker (always, so another account can be chosen).</summary>
    public static async void SignIn(Window? owner)
    {
        Start();
        _parent = owner != null ? new WindowInteropHelper(owner).Handle : IntPtr.Zero;
        var before = Status;
        SetStatus(AgendaStatus.SigningIn);
        try
        {
            var result = await Msal.AcquireTokenInteractive(Scopes)
                .WithPrompt(Prompt.SelectAccount)
                .WithParentActivityOrWindow(ParentWindow())
                .ExecuteAsync();
            Accept(result);
            Config.SignedOut = false;
            Config.AccountId = result.Account?.HomeAccountId?.Identifier;
            SaveConfig();
            Log.Write("agenda_signed_in interactive");
            Reload();
            Status = AgendaStatus.Ready;
            Notify();
        }
        catch (MsalClientException ex) when (ex.ErrorCode == MsalError.AuthenticationCanceledError)
        {
            SetStatus(_account != null ? AgendaStatus.Ready : before == AgendaStatus.Ready ? AgendaStatus.Ready : AgendaStatus.SignedOut);
        }
        catch (Exception ex)
        {
            Log.Write("agenda_signin_interactive " + ex.GetType().Name + " " + (ex as MsalException)?.ErrorCode);
            SetStatus(_account != null ? AgendaStatus.Ready : AgendaStatus.SignedOut);
            Ui.Alert(owner, L.T("Windows no ha podido conectar con tu cuenta de Microsoft. Inténtalo otra vez en un momento."), L.T("No se pudo iniciar sesión"));
        }
        finally { _parent = IntPtr.Zero; }
    }

    public static async void SignOut(Window? owner)
    {
        if (!Ui.Confirm(owner, L.T("Los widgets de calendario dejarán de mostrar tus eventos hasta que vuelvas a iniciar sesión."), L.T("Cerrar sesión"), L.T("Cerrar sesión"), danger: false)) return;
        var account = _account;
        _account = null;
        _token = null;
        AccountName = null;
        Config.SignedOut = true;
        Config.AccountId = null;
        SaveConfig();
        Reload();
        SetStatus(AgendaStatus.SignedOut);
        Notify();
        if (account != null)
        {
            try { await Msal.RemoveAsync(account); }
            catch (Exception ex) { Log.Write("agenda_signout " + ex.GetType().Name); }
        }
    }

    static string? Accept(AuthenticationResult result)
    {
        _account = result.Account;
        _token = result.AccessToken;
        _tokenUntil = result.ExpiresOn - TimeSpan.FromMinutes(2);
        AccountName = result.Account?.Username is { Length: > 0 } u ? u : AccountName;
        if (result.Account?.HomeAccountId?.Identifier is { } id && id != Config.AccountId)
        {
            Config.AccountId = id;
            SaveConfig();
        }
        return _token;
    }

    /// <summary>Forget every loaded range (new account, explicit refresh).</summary>
    static void Reload()
    {
        Slots.Clear();
        _calendars = null;
        UpdatedAt = null;
    }

    public static void Refresh()
    {
        foreach (var s in Slots.Values) s.LoadedAt = DateTime.MinValue;
        _calendars = null;
        if (Status == AgendaStatus.Ready || Status == AgendaStatus.Offline || Status == AgendaStatus.Error)
        {
            if (_account == null) _ = SignInSilently();
            else Tick();
        }
    }

    static void SaveConfig()
    {
        try { Config.Save(); }
        catch (Exception ex) { Log.Write("agenda_config_save_failed " + ex.GetType().Name); }
    }

    public static void ToggleCalendar(string id)
    {
        if (!Config.HiddenCalendars.Remove(id)) Config.HiddenCalendars.Add(id);
        SaveConfig();
        Notify();
    }

    // ---- opening Outlook ----

    /// <summary>The Outlook app, else the event's page (only on an Outlook host), else Outlook on the web.</summary>
    public static void OpenOutlook(string? link = null)
    {
        if (TryStart("ms-outlook://calendar")) return;
        TryStart(SafeLink(link) ?? WebCalendar);
    }

    public static void OpenInBrowser(string link)
    {
        if (SafeLink(link) is { } url) TryStart(url);
    }

    static string? SafeLink(string? link)
    {
        if (string.IsNullOrEmpty(link) || !Uri.TryCreate(link, UriKind.Absolute, out var uri)) return null;
        if (uri.Scheme != Uri.UriSchemeHttps || uri.UserInfo.Length > 0) return null;
        return uri.Host.ToLowerInvariant() is "outlook.live.com" or "outlook.office.com" or "outlook.office365.com" ? link : null;
    }

    static bool TryStart(string target)
    {
        try { Process.Start(new ProcessStartInfo(target) { UseShellExecute = true })?.Dispose(); return true; }
        catch (Exception) { return false; }
    }

    // ---- shared menu ----

    /// <summary>The account and calendar items both calendar widgets put in their menu.</summary>
    public static void FillMenu(ContextMenu menu, Window? owner)
    {
        if (Status == AgendaStatus.SignedOut || _account == null && Status != AgendaStatus.SigningIn && !_preview)
        {
            menu.Items.Add(Menus.Item(L.T("Iniciar sesión…"), "\uE77B", () => SignIn(owner)));
            return;
        }
        menu.Items.Add(Menus.Item(L.T("Abrir Outlook"), "\uE787", () => OpenOutlook()));
        menu.Items.Add(Menus.Item(L.T("Actualizar"), "\uE72C", Refresh));
        if (Calendars.Count > 0)
        {
            var sub = new MenuItem { Header = L.T("Calendarios"), Tag = "\uE8FD" };
            foreach (var c in Calendars)
            {
                var id = c.Id;
                sub.Items.Add(Menus.Check(c.Name, !Config.HiddenCalendars.Contains(id), () => ToggleCalendar(id)));
            }
            menu.Items.Add(sub);
        }
        var account = new MenuItem { Header = AccountName ?? L.T("Cuenta de Microsoft"), Tag = "\uE77B" };
        account.Items.Add(Menus.Item(L.T("Cambiar de cuenta…"), "\uE748", () => SignIn(owner)));
        account.Items.Add(Menus.Item(L.T("Cerrar sesión"), "\uF3B1", () => SignOut(owner)));
        menu.Items.Add(account);
    }

    /// <summary>`--agenda-check`: loads the Windows broker and counts the accounts it knows. No window, no events, no names.</summary>
    public static async Task<string> Check()
    {
        try { return "ok accounts=" + (await Msal.GetAccountsAsync()).Count(); }
        catch (Exception ex) { return "error " + ex.GetType().Name + " " + (ex as MsalException)?.ErrorCode + " " + ex.Message; }
    }

    // ---- --preview ----

    public static void UseForPreview(List<CalendarInfo> calendars, List<CalendarEvent> events)
    {
        _preview = true;
        _cfg = new AgendaConfig();
        _calendars = calendars;
        _fakeEvents = events;
        AccountName = "cuenta@outlook.es";
        Status = AgendaStatus.Ready;
        UpdatedAt = DateTime.Now;
    }
}
