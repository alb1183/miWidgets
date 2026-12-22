using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace MiWidgets;

static class Native
{
    const int GWL_EXSTYLE = -20, GWLP_HWNDPARENT = -8;
    const long WS_EX_TOOLWINDOW = 0x80, WS_EX_APPWINDOW = 0x40000;

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern IntPtr GetWindowLongPtr(IntPtr h, int i);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] static extern IntPtr SetWindowLongPtr(IntPtr h, int i, IntPtr v);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string? cls, string? name);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);

    /// <summary>No taskbar button and no Alt+Tab entry.</summary>
    public static void MakeToolWindow(Window w)
    {
        var h = new WindowInteropHelper(w).Handle;
        long style = (long)GetWindowLongPtr(h, GWL_EXSTYLE);
        SetWindowLongPtr(h, GWL_EXSTYLE, (IntPtr)((style | WS_EX_TOOLWINDOW) & ~WS_EX_APPWINDOW));
    }

    /// <summary>Owned by Progman, a widget survives Win+D ("Mostrar escritorio") and stays below normal windows.</summary>
    public static void SetDesktopOwner(Window w, bool on)
    {
        var h = new WindowInteropHelper(w).Handle;
        if (h == IntPtr.Zero) return;
        var owner = on ? FindWindow("Progman", null) : IntPtr.Zero;
        SetWindowLongPtr(h, GWLP_HWNDPARENT, owner);
    }
}
