using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Identity.Client;

namespace MiWidgets.Agenda;

/// <summary>
/// Keeps MSAL's cache on disk, encrypted with DPAPI for the current Windows user.
/// With the WAM broker the tokens live in Windows, but MSAL still needs this cache to
/// remember which accounts signed in, or GetAccountsAsync is empty at every start.
/// </summary>
static class MsalCache
{
    static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MiWidgets", "msal.cache");
    static readonly object Gate = new();

    public static void Attach(ITokenCache cache)
    {
        cache.SetBeforeAccess(args =>
        {
            lock (Gate)
            {
                try
                {
                    if (File.Exists(FilePath)) args.TokenCache.DeserializeMsalV3(Unprotect(File.ReadAllBytes(FilePath)));
                }
                catch (Exception ex) { Log.Write("msal_cache_read " + ex.GetType().Name); }
            }
        });
        cache.SetAfterAccess(args =>
        {
            if (!args.HasStateChanged) return;
            lock (Gate)
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
                    var tmp = FilePath + ".tmp";
                    File.WriteAllBytes(tmp, Protect(args.TokenCache.SerializeMsalV3()));
                    File.Move(tmp, FilePath, true);
                }
                catch (Exception ex) { Log.Write("msal_cache_write " + ex.GetType().Name); }
            }
        });
    }

    // ---- DPAPI (CurrentUser) ----

    [StructLayout(LayoutKind.Sequential)]
    struct Blob { public int Size; public IntPtr Data; }

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern bool CryptProtectData(ref Blob input, string? description, IntPtr entropy, IntPtr reserved, IntPtr prompt, int flags, out Blob output);

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern bool CryptUnprotectData(ref Blob input, IntPtr description, IntPtr entropy, IntPtr reserved, IntPtr prompt, int flags, out Blob output);

    [DllImport("kernel32.dll")]
    static extern IntPtr LocalFree(IntPtr mem);

    const int UiForbidden = 0x1;

    static byte[] Protect(byte[] data) => Run(data, true);
    static byte[] Unprotect(byte[] data) => Run(data, false);

    static byte[] Run(byte[] data, bool protect)
    {
        var handle = GCHandle.Alloc(data, GCHandleType.Pinned);
        try
        {
            var input = new Blob { Size = data.Length, Data = handle.AddrOfPinnedObject() };
            var ok = protect
                ? CryptProtectData(ref input, "MiWidgets", IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, UiForbidden, out var output)
                : CryptUnprotectData(ref input, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, UiForbidden, out output);
            if (!ok) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            try
            {
                var result = new byte[output.Size];
                Marshal.Copy(output.Data, result, 0, output.Size);
                return result;
            }
            finally { LocalFree(output.Data); }
        }
        finally { handle.Free(); }
    }
}
