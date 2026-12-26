using System.Windows.Interop;
using System.Windows.Shapes;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

namespace Notcha.Pages;

/// <summary>Ekran suratini ustiga qo'yib, rang yoki matn olish. Kursor turgan monitorda ishlaydi.</summary>
public sealed class ScreenPicker : Window
{
    readonly BitmapSource shot; readonly Canvas layer = new() { ClipToBounds = true }; readonly bool color;
    readonly Border lens = new() { Width = 132, Height = 132, CornerRadius = new(66), BorderThickness = new(4), IsHitTestVisible = false };
    readonly Border label = new() { CornerRadius = new(9), Padding = new(10, 5, 10, 5), IsHitTestVisible = false }; readonly TextBlock hex = new() { FontWeight = FontWeights.SemiBold };
    readonly Rectangle region = new() { StrokeThickness = 2, IsHitTestVisible = false }; readonly System.Windows.Shapes.Path shade = new() { Fill = new SolidColorBrush(Color.FromArgb(110, 0, 0, 0)), IsHitTestVisible = false };
    Point? from; Color cur; static ScreenPicker? open;

    public static void PickColor() => Start(true);
    public static void PickText() => Start(false);
    static void Start(bool color)
    {
        open?.Close(); Native.GetCursorPos(out var p); var s = Native.ScreenOf(Native.MonitorFromPoint(p, 2));
        open = new ScreenPicker(s, color); open.Show(); open.Activate();
    }

    ScreenPicker(Native.Screen s, bool color)
    {
        this.color = color; shot = Native.Capture(s.Bounds);
        WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; Topmost = true; Cursor = Cursors.Cross; WindowStartupLocation = WindowStartupLocation.Manual;
        Background = new ImageBrush(shot) { Stretch = Stretch.Fill }; Content = layer; FontFamily = App.Notch.FontFamily;
        label.Res(Border.BackgroundProperty, "Bg"); hex.Res(TextBlock.ForegroundProperty, "Ink"); label.Child = hex; region.Res(Shape.StrokeProperty, "Accent");
        if (color) { layer.Children.Add(lens); layer.Children.Add(label); } else { layer.Children.Add(shade); layer.Children.Add(region); }
        SourceInitialized += (_, _) => { var h = new WindowInteropHelper(this).Handle; Native.SetWindowPos(h, -1, s.Bounds.L, s.Bounds.T, s.Bounds.W, s.Bounds.H, 0); };
        Loaded += (_, _) => { var h = new WindowInteropHelper(this).Handle; Native.SetWindowPos(h, -1, s.Bounds.L, s.Bounds.T, s.Bounds.W, s.Bounds.H, 0); Move(Mouse.GetPosition(layer)); };
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); }; MouseRightButtonDown += (_, _) => Close(); Closed += (_, _) => { if (open == this) open = null; };
        MouseMove += (_, e) => Move(e.GetPosition(layer));
        MouseLeftButtonDown += (_, e) => { if (color) Pick(); else { from = e.GetPosition(layer); CaptureMouse(); } };
        MouseLeftButtonUp += async (_, e) => { if (!color && from is { } f) { ReleaseMouseCapture(); await Read(new Rect(f, e.GetPosition(layer))); } };
    }

    (int X, int Y) Px(Point p) => (Math.Clamp((int)(p.X / layer.ActualWidth * shot.PixelWidth), 0, shot.PixelWidth - 1), Math.Clamp((int)(p.Y / layer.ActualHeight * shot.PixelHeight), 0, shot.PixelHeight - 1));

    void Move(Point p)
    {
        if (layer.ActualWidth < 1) return;
        if (!color)
        {
            var r = from is { } f ? new Rect(f, p) : Rect.Empty; var all = new RectangleGeometry(new(0, 0, layer.ActualWidth, layer.ActualHeight));
            shade.Data = r.IsEmpty ? all : new CombinedGeometry(GeometryCombineMode.Exclude, all, new RectangleGeometry(r));
            region.Width = r.IsEmpty ? 0 : r.Width; region.Height = r.IsEmpty ? 0 : r.Height; Canvas.SetLeft(region, r.IsEmpty ? 0 : r.X); Canvas.SetTop(region, r.IsEmpty ? 0 : r.Y); return;
        }
        var (x, y) = Px(p); var b = new byte[4]; shot.CopyPixels(new Int32Rect(x, y, 1, 1), b, 4, 0); cur = Color.FromRgb(b[2], b[1], b[0]);
        const int n = 11; var brush = new ImageBrush(shot) { ViewboxUnits = BrushMappingMode.RelativeToBoundingBox, Viewbox = new((x - n / 2) / (double)shot.PixelWidth, (y - n / 2) / (double)shot.PixelHeight, n / (double)shot.PixelWidth, n / (double)shot.PixelHeight) };
        RenderOptions.SetBitmapScalingMode(lens, BitmapScalingMode.NearestNeighbor); lens.Background = brush; lens.BorderBrush = new SolidColorBrush(cur);
        hex.Text = $"#{cur.R:X2}{cur.G:X2}{cur.B:X2}";
        double lx = p.X + 24 + 132 > layer.ActualWidth ? p.X - 156 : p.X + 24, ly = p.Y + 24 + 170 > layer.ActualHeight ? p.Y - 194 : p.Y + 24;
        Canvas.SetLeft(lens, lx); Canvas.SetTop(lens, ly); Canvas.SetLeft(label, lx + 24); Canvas.SetTop(label, ly + 138);
    }
    void Pick()
    {
        var h = hex.Text; Close(); if (ClipboardService.CopyText(h)) App.Notch.Show(new("pipette", h, "Nusxalandi", 3, new SolidColorBrush(cur)));
    }
    async Task Read(Rect r)
    {
        var (x, y) = Px(r.TopLeft); var (x2, y2) = Px(r.BottomRight); Close(); if (x2 - x < 8 || y2 - y < 8) return;
        try
        {
            var text = await Recognize(new CroppedBitmap(shot, new Int32Rect(x, y, x2 - x, y2 - y)));
            if (text.Length == 0) App.Notch.Show(new("scan-text", "Matn topilmadi")); else if (ClipboardService.CopyText(text)) App.Notch.Show(new("scan-text", Fmt1(text), "Nusxalandi", 3));
        }
        catch (Exception e) { Log.Write(e); App.Notch.Show(new("scan-text", "Matnni o‘qib bo‘lmadi")); }
    }
    static string Fmt1(string t) { t = t.ReplaceLineEndings(" "); return t.Length > 48 ? t[..48] + "…" : t; }

    /// <summary>Windows'da o'rnatilgan har bir OCR tili sinaladi va so'zlari eng "toza" natija olinadi.</summary>
    public static async Task<string> Recognize(BitmapSource src)
    {
        // Mayda yozuvlar kattalashtirilganda aniqroq o'qiladi
        var k = Math.Min(src.PixelHeight < 1000 ? 2 : 1, OcrEngine.MaxImageDimension / (double)Math.Max(src.PixelWidth, src.PixelHeight));
        var big = new FormatConvertedBitmap(new TransformedBitmap(src, new ScaleTransform(k, k)), PixelFormats.Bgra32, null, 0); big.Freeze();
        using var bmp = await Task.Run(async () => { using var ms = new MemoryStream(Images.Png(big)); var d = await Windows.Graphics.Imaging.BitmapDecoder.CreateAsync(ms.AsRandomAccessStream()); return await d.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied); });
        var best = ""; var top = -1;
        foreach (var l in OcrEngine.AvailableRecognizerLanguages)
        {
            if (OcrEngine.TryCreateFromLanguage(l) is not { } e) continue;
            var r = await e.RecognizeAsync(bmp); var t = string.Join(Environment.NewLine, r.Lines.Select(x => x.Text)); var score = r.Lines.SelectMany(x => x.Words).Sum(w => Clean(w.Text));
            if (score > top) { top = score; best = t; }
        }
        return best.Trim();
        
    }
    static int Clean(string w)
    {
        bool lat = w.Any(c => c is >= 'A' and <= 'z' && char.IsLetter(c)), cyr = w.Any(c => c is >= 'Ѐ' and <= 'ӿ');
        if (lat && cyr) return 0; var v = w.Any(c => "aeiouyаеёиоуыэюяўAEIOUYАЕЁИОУЫЭЮЯЎ".Contains(c)); return v || w.All(c => !char.IsLetter(c)) ? w.Length : w.Length / 3;
    }
}
