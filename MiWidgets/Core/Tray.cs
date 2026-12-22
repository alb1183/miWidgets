using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using Forms = System.Windows.Forms;

namespace MiWidgets;

/// <summary>Tray icon. The icon is WinForms' NotifyIcon; its menu is a dark WPF ContextMenu.</summary>
sealed class Tray : IDisposable
{
    readonly Forms.NotifyIcon _icon;
    readonly ContextMenu _menu = new();

    public event Action? OpenMain;
    public event Action? OpenGallery;
    public event Action? ToggleWidgets;
    public event Action? OpenSoundboard;
    public event Action? StopSounds;
    public event Action? OpenMonitor;
    public Func<bool>? WidgetsHidden;

    public Tray()
    {
        var stream = Application.GetResourceStream(new Uri("pack://application:,,,/app.ico"))!.Stream;
        _icon = new Forms.NotifyIcon
        {
            Icon = new System.Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize),
            Text = "MiWidgets",
            Visible = true,
        };
        _icon.MouseUp += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left) OpenMain?.Invoke();
            else if (e.Button == Forms.MouseButtons.Right) ShowMenu();
        };
        _menu.Opened += (_, _) =>
        {
            // without the foreground, a click elsewhere would not close the menu
            if (PresentationSource.FromVisual(_menu) is HwndSource src) Native.SetForegroundWindow(src.Handle);
        };
    }

    void ShowMenu()
    {
        _menu.Items.Clear();
        _menu.Items.Add(Item(L.T("Abrir MiWidgets"), "\uE8A7", () => OpenMain?.Invoke()));
        _menu.Items.Add(Item(L.T("Añadir widget…"), "\uE710", () => OpenGallery?.Invoke()));
        bool hidden = WidgetsHidden?.Invoke() ?? false;
        _menu.Items.Add(Item(hidden ? L.T("Mostrar widgets") : L.T("Ocultar widgets"), hidden ? "\uE7B3" : "\uED1A", () => ToggleWidgets?.Invoke()));
        _menu.Items.Add(new Separator());
        _menu.Items.Add(Item("Soundboard", "\uE8D6", () => OpenSoundboard?.Invoke()));
        _menu.Items.Add(Item(L.T("Parar sonidos"), "\uE71A", () => StopSounds?.Invoke()));
        _menu.Items.Add(Item(L.T("Monitor de hardware"), "\uE9D9", () => OpenMonitor?.Invoke()));
        _menu.Items.Add(new Separator());
        _menu.Items.Add(Item(L.T("Salir"), "\uE7E8", App.Quit));

        _menu.Placement = System.Windows.Controls.Primitives.PlacementMode.AbsolutePoint;
        var p = Forms.Control.MousePosition;
        double scale = DpiScale();
        _menu.HorizontalOffset = p.X / scale;
        _menu.VerticalOffset = p.Y / scale;
        _menu.IsOpen = true;
    }

    static double DpiScale()
    {
        var main = Application.Current.MainWindow;
        if (main != null && PresentationSource.FromVisual(main) is { CompositionTarget: { } target })
            return target.TransformToDevice.M11;
        using var g = System.Drawing.Graphics.FromHwnd(IntPtr.Zero);
        return g.DpiX / 96.0;
    }

    static MenuItem Item(string text, string icon, Action click)
    {
        var item = new MenuItem { Header = text, Tag = icon };
        item.Click += (_, _) => click();
        return item;
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }
}
