using Microsoft.Win32;

namespace Notcha.Pages;

public partial class QuickPage : UserControl, IPage
{
    Button mic = null!, awake = null!;

    public QuickPage()
    {
        InitializeComponent();
        // Panel yopilib ulguradigan amallar
        void Away(string icon, string name, Action a) => Tile(icon, name, async () => { App.Notch.ClosePanel(true); await Task.Delay(330); a(); });
        Away("camera", "Skrinshot", () => Sys.Open("ms-screenclip:"));
        Away("scan-text", "Matn olish", () => ScreenPicker.PickText());
        Away("pipette", "Rang olish", () => ScreenPicker.PickColor());
        mic = Tile("mic", "Mikrofon", () => { if (VolumeService.ToggleMic() == null) App.Notch.Toast("mic-off", "Mikrofon topilmadi"); State(); });
        awake = Tile("coffee", "Uxlamasin", () => { Sys.ToggleAwake(); State(); });
        Tile("sun-moon", "Mavzu", Sys.ToggleTheme);
        Away("lock", "Qulflash", () => Native.LockWorkStation());
        Away("monitor", "Ish stoli", Sys.Desktop);
        Away("folder-down", "Yuklamalar", Sys.Downloads);
        Away("calculator", "Kalkulyator", () => Sys.Open("calc.exe"));
        Away("wifi", "Wi-Fi", () => Sys.Open("ms-settings:network-wifi"));
        Away("bluetooth", "Bluetooth", () => Sys.Open("ms-settings:bluetooth"));
        Away("settings", "Windows", () => Sys.Open("ms-settings:"));
        Away("moon", "Uyqu", Sys.Sleep);
        Confirm("rotate-ccw", "Qayta yoqish", Sys.Restart); Confirm("power", "O‘chirish", Sys.Shutdown);
    }
    public void Shown() { VolumeService.Refresh(); State(); Shortcuts(); }
    public void Hidden() => UrlBox.Show(false);

    void State()
    {
        ((Icon)((StackPanel)mic.Content).Children[0]).Kind = VolumeService.MicMuted ? "mic-off" : "mic"; Mark(mic, VolumeService.MicMuted, "Red"); Mark(awake, Sys.Awake, "Accent");
    }
    static void Mark(Button b, bool on, string brush) { ((Icon)((StackPanel)b.Content).Children[0]).Res(Icon.ForegroundProperty, on ? brush : "Ink"); if (on) b.Res(BorderBrushProperty, brush); else b.BorderBrush = Brushes.Transparent; }

    static Button Make(FrameworkElement icon, string name)
    {
        var t = Ui.Text(name, 11.5); t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new(0, 9, 0, 0);
        var p = new StackPanel(); p.Children.Add(icon); p.Children.Add(t);
        var b = new Button { Style = Ui.Style("Btn"), Height = 74, Padding = new(4, 0, 4, 0), Margin = new(4), Content = p }; Ui.SetRadius(b, new(16)); return b;
    }
    Button Tile(string icon, string name, Action run)
    {
        var b = Make(new Icon { Kind = icon, Size = 21 }, name); b.Click += (_, _) => run(); Tiles.Children.Add(b); return b;
    }
    void Confirm(string icon, string name, Action run)
    {
        Button b = null!; DateTime until = default;
        b = Tile(icon, name, async () =>
        {
            if (DateTime.Now < until) { run(); return; }
            until = DateTime.Now.AddSeconds(3); var t = (TextBlock)((StackPanel)b.Content).Children[1];
            t.Text = "Yana bosing"; Mark(b, true, "Red"); await Task.Delay(3000); t.Text = name; Mark(b, false, "Red");
        });
    }

    void Shortcuts()
    {
        Mine.Children.Clear();
        foreach (var s in Store.Data.Shortcuts)
        {
            var img = new Image { Width = 26, Height = 26 }; RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
            var b = Make(s.Url != null ? new Icon { Kind = "link", Size = 21 }.Res(Icon.ForegroundProperty, "Accent") : img, s.Name); b.ToolTip = s.Url ?? s.Path;
            if (s.Path != null) SetIcon(img, s.Path);
            b.Click += (_, _) => { if (s.Url != null ? Sys.OpenUrl(s.Url) : Sys.Open(s.Path!)) App.Notch.ClosePanel(true); else App.Notch.Toast("x", "Ochilmadi"); };
            var x = new Button { Style = Ui.Style("MiniBtn"), Width = 24, Height = 24, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new(6), Opacity = 0, ToolTip = "Olib tashlash", Content = new Icon { Kind = "x", Size = 13 } };
            x.Click += (_, _) => { Store.Data.Shortcuts.Remove(s); Store.Save(); Shortcuts(); };
            var g = new Grid(); g.Children.Add(b); g.Children.Add(x); g.MouseEnter += (_, _) => x.Opacity = 1; g.MouseLeave += (_, _) => x.Opacity = 0;
            Mine.Children.Add(g);
        }
        var app = Make(new Icon { Kind = "plus", Size = 21 }, "Dastur"); app.Click += (_, _) => PickApp();
        var url = Make(new Icon { Kind = "link", Size = 21 }, "Sayt"); url.Click += (_, _) => { if (UrlBox.Show(!UrlBox.IsVisible)) { App.Notch.Activate(); Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => Url.Focus()); } };
        foreach (var b in new[] { app, url }) { b.Background = Brushes.Transparent; b.Res(BorderBrushProperty, "Surface2"); Mine.Children.Add(b); }
    }
    static async void SetIcon(Image i, string path) => i.Source = await Images.IconAsync(path);

    void PickApp()
    {
        var d = new OpenFileDialog { Title = "Dastur yoki fayl", DereferenceLinks = false, InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms) };
        App.Notch.HoldOpen = true;
        try { if (d.ShowDialog(App.Notch) == true) Add(new() { Path = d.FileName, Name = Path.GetFileNameWithoutExtension(d.FileName) }); }
        finally { App.Notch.HoldOpen = false; }
    }
    void Add(Shortcut s) { Store.Data.Shortcuts.Add(s); Store.Save(); Shortcuts(); }
    void Url_KeyDown(object s, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || Url.Text.Trim() is not { Length: > 0 } t) return;
        if (!t.Contains("://")) t = "https://" + t;
        if (!Uri.TryCreate(t, UriKind.Absolute, out var u) || u.Scheme is not ("http" or "https") || !u.Host.Contains('.')) { App.Notch.Toast("x", "Havola noto‘g‘ri"); return; }
        Url.Clear(); UrlBox.Show(false); Add(new() { Url = u.AbsoluteUri, Name = u.Host.StartsWith("www.") ? u.Host[4..] : u.Host });
    }
}
