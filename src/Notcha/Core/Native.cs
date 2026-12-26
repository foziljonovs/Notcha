using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Interop;

namespace Notcha.Core;

public static class Native
{
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; public readonly int W => R - L; public readonly int H => B - T; }
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] public struct MONITORINFOEX { public int Size; public RECT Monitor, Work; public uint Flags; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Device; }
    [StructLayout(LayoutKind.Sequential)] public struct MEMORYSTATUSEX { public uint Length, Load; public ulong Total, Avail, TotalPage, AvailPage, TotalVirtual, AvailVirtual, AvailExt; }
    [StructLayout(LayoutKind.Sequential)] public struct POWER { public byte AC, Flag, Percent, Saver; public int LifeTime, FullTime; }

    delegate bool MonitorProc(IntPtr m, IntPtr dc, IntPtr r, IntPtr p);
    public delegate void WinEventProc(IntPtr hook, uint ev, IntPtr hwnd, int obj, int child, uint thread, uint time);

    [DllImport("user32.dll")] static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clip, MonitorProc p, IntPtr data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool GetMonitorInfo(IntPtr m, ref MONITORINFOEX i);
    [DllImport("user32.dll")] public static extern IntPtr MonitorFromWindow(IntPtr h, uint f);
    [DllImport("user32.dll")] public static extern IntPtr MonitorFromPoint(POINT p, uint f);
    [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr m, int type, out uint x, out uint y);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint f);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr mod, WinEventProc p, uint pid, uint tid, uint flags);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern IntPtr GetWindowLongPtr(IntPtr h, int i);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] static extern IntPtr SetWindowLongPtr(IntPtr h, int i, IntPtr v);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll")] public static extern bool AddClipboardFormatListener(IntPtr h);
    [DllImport("user32.dll")] public static extern bool LockWorkStation();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, string l, uint f, uint t, out IntPtr r);
    [DllImport("powrprof.dll")] public static extern bool SetSuspendState(bool hibernate, bool force, bool disableWake);
    [DllImport("kernel32.dll")] public static extern uint SetThreadExecutionState(uint f);
    [DllImport("kernel32.dll")] public static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    [DllImport("kernel32.dll")] public static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX m);
    [DllImport("kernel32.dll")] public static extern bool GetSystemPowerStatus(out POWER p);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr o);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleBitmap(IntPtr dc, int w, int h);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr d, int x, int y, int w, int h, IntPtr s, int sx, int sy, uint rop);

    public sealed record Screen(IntPtr Handle, RECT Bounds, string Device, bool Primary, double Scale);

    public static Screen ScreenOf(IntPtr m)
    {
        var i = new MONITORINFOEX { Size = Marshal.SizeOf<MONITORINFOEX>() };
        GetMonitorInfo(m, ref i);
        return new(m, i.Monitor, i.Device ?? "", (i.Flags & 1) != 0, GetDpiForMonitor(m, 0, out var x, out _) == 0 ? x / 96.0 : 1);
    }
    public static List<Screen> Screens()
    {
        var l = new List<Screen>();
        EnumDisplayMonitors(0, 0, (m, _, _, _) => { l.Add(ScreenOf(m)); return true; }, 0);
        return l;
    }

    public static bool IsOwn(IntPtr h) { GetWindowThreadProcessId(h, out var pid); return pid == Environment.ProcessId; }

    public static void MakeToolWindow(IntPtr h) => SetWindowLongPtr(h, -20, GetWindowLongPtr(h, -20) | 0x80);
    public static void Topmost(IntPtr h) => SetWindowPos(h, -1, 0, 0, 0, 0, 0x1 | 0x2 | 0x10);

    /// <summary>Oldingi oyna o'z monitorini to'liq egallaganmi (o'yin, video, taqdimot).</summary>
    public static bool IsFullscreen(IntPtr monitor)
    {
        var h = GetForegroundWindow();
        if (h == 0 || IsOwn(h) || MonitorFromWindow(h, 2) != monitor) return false;
        var c = new StringBuilder(64); GetClassName(h, c, 64);
        if (c.ToString() is "WorkerW" or "Progman" or "XamlExplorerHostIslandWindow" or "Windows.UI.Core.CoreWindow" or "Shell_TrayWnd") return false;
        if (!GetWindowRect(h, out var r)) return false;
        var m = ScreenOf(monitor).Bounds;
        return r.L <= m.L && r.T <= m.T && r.R >= m.R && r.B >= m.B && !(r.L < m.L && r.T < m.T);
    }

    public static void BroadcastTheme() => SendMessageTimeout(0xffff, 0x1A, 0, "ImmersiveColorSet", 2, 500, out _);

    public static BitmapSource Capture(RECT r)
    {
        IntPtr dc = GetDC(0), mem = CreateCompatibleDC(dc), bmp = CreateCompatibleBitmap(dc, r.W, r.H), old = SelectObject(mem, bmp);
        try
        {
            BitBlt(mem, 0, 0, r.W, r.H, dc, r.L, r.T, 0x00CC0020 | 0x40000000);
            SelectObject(mem, old);
            var src = Imaging.CreateBitmapSourceFromHBitmap(bmp, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            var fixedSrc = new FormatConvertedBitmap(src, PixelFormats.Bgr32, null, 0); fixedSrc.Freeze();
            return fixedSrc;
        }
        finally { DeleteObject(bmp); DeleteDC(mem); ReleaseDC(0, dc); }
    }
}
