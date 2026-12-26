using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace Notcha.Services;

public static class Images
{
    public static BitmapSource? Decode(byte[] data, int width = 0)
    {
        try
        {
            var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.StreamSource = new MemoryStream(data);
            if (width > 0) b.DecodePixelWidth = width;
            b.EndInit(); b.Freeze(); return b;
        }
        catch (Exception e) when (e is NotSupportedException or IOException or COMException or ArgumentException) { return null; }
    }
    public static byte[] Png(BitmapSource s)
    {
        var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(s));
        using var m = new MemoryStream(); e.Save(m); return m.ToArray();
    }

    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemImageFactory { [PreserveSig] int GetImage(SIZE size, int flags, out IntPtr bmp); }
    [StructLayout(LayoutKind.Sequential)] struct SIZE { public int W, H; }
    [StructLayout(LayoutKind.Sequential)] struct BITMAP { public int Type, Width, Height, WidthBytes; public short Planes, Bpp; public IntPtr Bits; }
    [DllImport("gdi32.dll")] static extern int GetObject(IntPtr h, int n, out BITMAP b);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
    static extern int SHCreateItemFromParsingName(string path, IntPtr ctx, [MarshalAs(UnmanagedType.LPStruct)] Guid iid, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory? item);

    static readonly ConcurrentDictionary<string, Task<BitmapSource?>> Cache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Fayl, jild yoki "shell:AppsFolder\..." belgisi (rasm fayllarida kichik ko'rinishi).</summary>
    public static Task<BitmapSource?> IconAsync(string path) => Cache.GetOrAdd(path, p =>
    {
        var t = new TaskCompletionSource<BitmapSource?>();
        var th = new Thread(() => { try { t.SetResult(Shell(p, 64)); } catch (Exception) { t.SetResult(null); } }) { IsBackground = true };
        th.SetApartmentState(ApartmentState.STA); th.Start();
        return t.Task;
    });

    static BitmapSource? Shell(string path, int size)
    {
        if (SHCreateItemFromParsingName(path, 0, typeof(IShellItemImageFactory).GUID, out var f) != 0 || f == null) return null;
        if (f.GetImage(new SIZE { W = size, H = size }, 0, out var h) != 0) return null;
        try
        {
            // Alfa kanalni saqlash uchun DIB bitlarini to'g'ridan-to'g'ri o'qiymiz (satrlar pastdan yuqoriga)
            if (GetObject(h, Marshal.SizeOf<BITMAP>(), out var b) == 0 || b.Bits == 0 || b.Bpp != 32)
            {
                var s = Imaging.CreateBitmapSourceFromHBitmap(h, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); s.Freeze(); return s;
            }
            var data = new byte[b.WidthBytes * b.Height];
            for (var y = 0; y < b.Height; y++) Marshal.Copy(b.Bits + (b.Height - 1 - y) * b.WidthBytes, data, y * b.WidthBytes, b.WidthBytes);
            var r = BitmapSource.Create(b.Width, b.Height, 96, 96, PixelFormats.Pbgra32, null, data, b.WidthBytes); r.Freeze(); return r;
        }
        finally { Native.DeleteObject(h); Marshal.ReleaseComObject(f); }
    }
}
