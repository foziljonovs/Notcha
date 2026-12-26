#if DEBUG
namespace Notcha;

/// <summary>Ishlab chiqish uchun: "--shots papka" har bir sahifaning rasmini saqlaydi va chiqadi.</summary>
static class Shots
{
    public static async Task Run(NotchWindow w, string dir)
    {
        try { await Steps(w, dir); } catch (Exception e) { File.WriteAllText(Path.Combine(dir, "error.txt"), e.ToString()); }
        ((App)Application.Current).Quit();
    }
    static async Task Steps(NotchWindow w, string dir)
    {
        Directory.CreateDirectory(dir);
        foreach (var i in IconData.Names) try { IconData.Get(i); } catch (FormatException e) { Log.Write(new Exception(i, e)); }
        await Task.Delay(1500); Save(w, dir, "00-pill");
        var log = new List<string>(); void Check(string n, object ok) => log.Add($"{n}: {ok}");
        foreach (var k in new[] { "Ctrl+Alt+F11", "Ctrl+Alt+Space", "Ctrl+Alt+J", "Ctrl+Shift+F9" }) Check("hotkey " + k, w.SetHotkey(k));
        TimerService.StartMinutes(5); await Task.Delay(500); Save(w, dir, "01-pill-timer"); TimerService.Reset();
        w.HoldOpen = true; w.OpenPanel(false);
        foreach (var p in NotchWindow.PageIds)
        {
            w.Go(p); if (p == "search") ((Pages.SearchPage)((ContentControl)w.FindName("Host")).Content).Begin("not");
            await Task.Delay(p == "fx" ? 1500 : 500); Save(w, dir, p);
        }
        w.Go("home"); await Task.Delay(400);
        foreach (var t in new[] { "blue", "light" }) { Theme.Apply(t); await Task.Delay(150); Save(w, dir, "zz-theme-" + t); }
        Theme.Apply("black");
        w.Toast("check", "Nusxalandi"); await Task.Delay(700); Save(w, dir, "zz-toast");
        var note = new RenderTargetBitmap(500, 90, 96, 96, PixelFormats.Pbgra32); var tv = new DrawingVisual();
        using (var c = tv.RenderOpen()) { c.DrawRectangle(Brushes.White, null, new(0, 0, 500, 90)); c.DrawText(new FormattedText("Salom dunyo, hisobot 2026", System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI"), 26, Brushes.Black, 1), new(20, 25)); }
        note.Render(tv); Check("ocr", await Pages.ScreenPicker.Recognize(note));
        w.HoldOpen = false; await Task.Delay(1200); Check("kursor uzoqda, o'zi yopildi", !w.IsOpen); w.ClosePanel(true); await Task.Delay(500);
        var sc = Native.Screens().First(x => x.Primary); var px = new byte[4];
        Native.Capture(new() { L = sc.Bounds.L + (int)(60 * sc.Scale), T = sc.Bounds.T + 2, R = sc.Bounds.L + (int)(60 * sc.Scale) + 1, B = sc.Bounds.T + 3 }).CopyPixels(px, 4, 0); Check("ekrandagi piksel qora", px[0] + px[1] + px[2] == 0);
        Check("ovoz", VolumeService.Available); Check("ekranlar", string.Join(" ", Native.Screens().Select(x => $"{x.Bounds.W}x{x.Bounds.H}@{x.Scale}")));
        File.WriteAllLines(Path.Combine(dir, "checks.txt"), log);
        w.Show(new("bell-ring", "Hisobot topshirish", "15:00", 20, null, true, new AlertAction("clock", "", () => { }), new AlertAction("check", "", () => { }, true))); await Task.Delay(800); Save(w, dir, "zz-alert");
        ((App)Application.Current).Quit();
    }
    static void Save(NotchWindow w, string dir, string name)
    {
        var r = new RenderTargetBitmap((int)w.ActualWidth * 2, (int)w.ActualHeight * 2, 192, 192, PixelFormats.Pbgra32);
        var bg = new DrawingVisual(); using (var c = bg.RenderOpen()) c.DrawRectangle(new LinearGradientBrush(Color.FromRgb(0x8F, 0xD9, 0xD2), Color.FromRgb(0x2B, 0x5C, 0x7E), 60), null, new(0, 0, w.ActualWidth, w.ActualHeight));
        r.Render(bg); r.Render((Visual)w.Content); File.WriteAllBytes(Path.Combine(dir, name + ".png"), Images.Png(r));
    }
}
#endif
