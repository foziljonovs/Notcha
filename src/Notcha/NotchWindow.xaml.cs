using System.Windows.Interop;
using System.Windows.Media.Animation;
using Notcha.Pages;

namespace Notcha;

public sealed record AlertAction(string Icon, string Tip, Action Run, bool Main = false);
public sealed record Alert(string Icon, string Title, string Sub = "", double Seconds = 4, Brush? Swatch = null, bool Important = false, params AlertAction[] Actions);

public partial class NotchWindow : Window
{
    const double PanelW = 820, PanelH = 410;
    const int HotkeyId = 0x4E43;
    static readonly (string Id, string Icon, string Name, Func<UserControl> Make)[] Pages =
    [
        ("home", "house", "Bosh sahifa", () => new HomePage()), ("quick", "zap", "Tezkor amallar", () => new QuickPage()), ("shelf", "inbox", "Javon", () => new ShelfPage()),
        ("clips", "clipboard-list", "Bufer", () => new ClipsPage()), ("timer", "timer", "Taymer", () => new TimerPage()), ("todo", "list-todo", "Vazifalar", () => new TodoPage()),
        ("notes", "notebook-pen", "Eslatmalar", () => new NotesPage()), ("weather", "cloud-sun", "Ob-havo", () => new WeatherPage()), ("prayer", "moon-star", "Namoz vaqtlari", () => new PrayerPage()),
        ("fx", "banknote", "Valyuta", () => new RatesPage()), ("world", "globe", "Dunyo vaqti", () => new WorldPage()), ("stats", "activity", "Kompyuter", () => new StatsPage()),
        ("search", "search", "Qidiruv", () => new SearchPage()), ("settings", "settings", "Sozlamalar", () => new SettingsPage()),
    ];
    public static IEnumerable<string> PageIds => Pages.Select(p => p.Id);

    readonly Dictionary<string, UserControl> cache = [];
    readonly Dictionary<string, Button> tabs = [];
    readonly DispatcherTimer tick = new() { Interval = TimeSpan.FromMilliseconds(250) }, cursor = new() { Interval = TimeSpan.FromMilliseconds(100) },
        alertTimer = new(), hudTimer = new() { Interval = TimeSpan.FromSeconds(1.4) }, hoverTimer = new() { Interval = TimeSpan.FromMilliseconds(110) }, eq = new() { Interval = TimeSpan.FromMilliseconds(170) };
    readonly Dictionary<DependencyProperty, double> shapeTo = [];
    readonly Queue<Alert> alerts = new();
    readonly Native.WinEventProc winEvent;
    readonly Button pinBtn;

    IntPtr hwnd, monitor, lastForeign;
    Alert? alert; string page = "home"; DateTime outSince, ignoreHoverUntil; int ticks; bool byKey, pinned, dragging, hidden, hud, lowBattery;

    public bool IsOpen { get; private set; }
    /// <summary>Tizim oynasi (fayl tanlash) ochiqligida panel yopilmasin.</summary>
    public bool HoldOpen { get; set; }
    public bool HotkeyOk { get; private set; }
    public string Page => page;

    public NotchWindow()
    {
        InitializeComponent();
        winEvent = (_, _, h, _, _, _, _) => { if (h != 0 && !Native.IsOwn(h)) lastForeign = h; CheckFullscreen(); };
        foreach (var p in Pages)
        {
            var b = new Button { Style = Ui.Style("Tab"), Content = new Icon { Kind = p.Icon }, ToolTip = p.Name }; b.Click += (_, _) => Go(p.Id);
            tabs[p.Id] = b; (p.Id is "search" or "settings" ? TabsRight : Tabs).Children.Add(b);
        }
        pinBtn = new Button { Style = Ui.Style("Tab"), Content = new Icon { Kind = "pin" }, ToolTip = "Ochiq qoldirish" };
        pinBtn.Click += (_, _) => Ui.SetOn(pinBtn, pinned = !pinned);
        TabsRight.Children.Insert(1, pinBtn);
        for (var i = 0; i < 4; i++) PillEq.Children.Add(new Border { Width = 3, Height = 4, CornerRadius = new(1.5), Margin = new(1.2, 0, 1.2, 0), VerticalAlignment = VerticalAlignment.Center }.Res(Border.BackgroundProperty, "Accent"));

        SourceInitialized += OnSource;
        Pill.MouseLeftButtonUp += (_, e) => { OpenPanel(false); e.Handled = true; };
        Shape.MouseEnter += (_, _) => { if (!IsOpen && Store.Settings.Hover && alert == null && DateTime.Now > ignoreHoverUntil) hoverTimer.Start(); };
        Shape.MouseLeave += (_, _) => hoverTimer.Stop();
        Shape.MouseLeftButtonDown += (_, _) => { if (IsOpen) Activate(); };
        PreviewMouseWheel += (_, e) => { if (!IsOpen && !hidden) { VolumeService.Set(VolumeService.Level + Math.Sign(e.Delta) * .02); ShowHud(); } };
        hoverTimer.Tick += (_, _) => { hoverTimer.Stop(); if (Shape.IsMouseOver && alert == null) OpenPanel(false); };
        cursor.Tick += (_, _) => WatchCursor(); tick.Tick += (_, _) => OnTick(); eq.Tick += (_, _) => Equalize();
        alertTimer.Tick += (_, _) => NextAlert(); hudTimer.Tick += (_, _) => { hudTimer.Stop(); hud = false; Sync(); };
        Deactivated += (_, _) => { if (byKey && !pinned && !HoldOpen && !dragging) ClosePanel(); };
        PreviewKeyDown += OnKey; PreviewTextInput += OnTyped;
        DragEnter += OnDrag; DragOver += OnDrag; DragLeave += (_, _) => Dispatcher.BeginInvoke(DispatcherPriority.Input, () => { if (!Shape.IsMouseOver) SetDrag(false); }); Drop += OnDropped;
        Closing += (_, e) => e.Cancel = true;
    }

    // ---------- Ishga tushirish ----------
    void OnSource(object? s, EventArgs e)
    {
        hwnd = new WindowInteropHelper(this).Handle; Native.MakeToolWindow(hwnd);
        HwndSource.FromHwnd(hwnd)!.AddHook(WndProc);
        Place(); SetHotkey(Store.Settings.Hotkey);
        Native.SetWinEventHook(0x0003, 0x0003, 0, winEvent, 0, 0, 0);
        lastForeign = Native.GetForegroundWindow();
        Native.AddClipboardFormatListener(hwnd); ClipboardService.Start();
        MediaService.Changed += Sync; TimerService.Changed += Sync;
        TimerService.Finished += m => { Chime(); Show(new("timer", m, Seconds: 12, Important: true, Actions: [new("rotate-ccw", "Yana", TimerService.Start), new("check", "Yopish", () => { }, true)])); };
        _ = MediaService.Start(); VolumeService.Start(); VolumeService.Changed += ext => { if (ext && Store.Settings.Hud && !IsOpen) ShowHud(); };
        SearchService.RefreshApps(); _ = WeatherService.Get(); _ = RatesService.Get();
        tick.Start(); Sync(); Go("home"); _ = Online();
    }

    /// <summary>Tarmoqqa bog'liq, kechiksa ham bo'ladigan ishlar: profil, taklif va yangilanish.</summary>
    async Task Online()
    {
        await Task.Delay(TimeSpan.FromSeconds(8)); _ = AccountService.Seen();
        if (AccountService.Enabled && AccountService.Current == null && !Store.Settings.SignInOffered)
        {
            Store.Settings.SignInOffered = true; Store.Save();
            Show(new("user", "Google bilan kirasizmi?", "Ixtiyoriy, kirmasangiz ham hammasi ishlaydi", 20, null, true, new AlertAction("x", "Keyinroq", () => { }), new AlertAction("check", "Kirish", SignIn, true)));
        }
        while (true)
        {
            if (await UpdateService.Check() && UpdateService.Found is { } u && DateTime.Now - Store.Settings.UpdateNoticed > TimeSpan.FromDays(1))
            {
                Store.Settings.UpdateNoticed = DateTime.Now; Store.Save();
                var answered = false;
                Show(new("arrow-down", $"Notcha {u.Version} chiqdi", "Yangilash bir daqiqa oladi", 30, null, true, new AlertAction("x", "Keyinroq", () => answered = true), new AlertAction("check", "Yangilash", () => { answered = true; Update(); }, true)));
                await Task.Delay(TimeSpan.FromSeconds(35));
                if (!answered) ((App)Application.Current).Notify($"Notcha {u.Version} chiqdi", "Yangilash uchun bosing");
            }
            await Task.Delay(TimeSpan.FromHours(6));
        }
    }
    public async void SignIn()
    {
        var error = await AccountService.SignIn();
        if (error != null) Show(new("x", error)); else if (AccountService.Current is { } a) Show(new("check", $"Xush kelibsiz, {a.Name}"));
    }
    public async void Update()
    {
        Show(new("arrow-down", "Yangilanish yuklanmoqda", "Tayyor bo‘lgach, Notcha qayta ochiladi", 5));
        if (await UpdateService.Install()) ((App)Application.Current).Quit(); else Show(new("x", "Yangilab bo‘lmadi", "Keyinroq qayta urinib ko‘ring"));
    }

    IntPtr WndProc(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
    {
        switch (msg)
        {
            case 0x0312 when w == HotkeyId: if (IsOpen) ClosePanel(true); else OpenPanel(true); handled = true; break;
            case 0x031D: ClipboardService.OnChanged(); break;                       // WM_CLIPBOARDUPDATE
            case 0x007E or 0x02E0: Dispatcher.BeginInvoke(DispatcherPriority.Background, Place); break; // ekran yoki DPI o'zgardi
            case 0x0218: Dispatcher.BeginInvoke(DispatcherPriority.Background, () => { Place(); VolumeService.Refresh(); CheckBattery(); }); break; // quvvat hodisasi
        }
        return 0;
    }

    public bool SetHotkey(string text)
    {
        Native.UnregisterHotKey(hwnd, HotkeyId);
        uint mod = 0x4000; Key key = Key.None;
        foreach (var p in text.Split('+'))
            switch (p) { case "Ctrl": mod |= 2; break; case "Alt": mod |= 1; break; case "Shift": mod |= 4; break; case "Win": mod |= 8; break; default: Enum.TryParse(p, out key); break; }
        return HotkeyOk = key != Key.None && Native.RegisterHotKey(hwnd, HotkeyId, mod, (uint)KeyInterop.VirtualKeyFromKey(key));
    }

    public void Place()
    {
        var all = Native.Screens(); if (all.Count == 0) return;
        var s = all.FirstOrDefault(x => x.Device == Store.Settings.Monitor) ?? all.FirstOrDefault(x => x.Primary) ?? all[0];
        monitor = s.Handle;
        int w = (int)Math.Round(Width * s.Scale), h = (int)Math.Round(Height * s.Scale), pad = (int)(8 * s.Scale), pos = Store.Settings.Position switch { "left" => 0, "right" => 2, _ => 1 };
        var x = pos == 0 ? s.Bounds.L + pad : pos == 2 ? s.Bounds.R - w - pad : s.Bounds.L + (s.Bounds.W - w) / 2;
        Shape.HorizontalAlignment = pos == 0 ? HorizontalAlignment.Left : pos == 2 ? HorizontalAlignment.Right : HorizontalAlignment.Center;
        Native.SetWindowPos(hwnd, -1, x, s.Bounds.T, 0, 0, 0x1 | 0x10);
        CheckFullscreen();
    }

    // ---------- Holat va shakl ----------
    void Sync()
    {
        bool music = MediaService.Playing && MediaService.Has, run = TimerService.Running, thin = Store.Settings.Pill == "thin" && !music && !run;
        var showAlert = alert != null;
        Pill.Show(!IsOpen && !showAlert && !hud && !thin); Hud.Show(!IsOpen && !showAlert && hud);

        PillArt.Show(music); PillEq.Show(music); PillRing.Show(run && !music); PillDate.Show(!music && !run); PillTime.Show(!music && !run);
        PillMid.Show(music || run);
        if (music)
        {
            PillArtIcon.Show(MediaService.Art == null);
            if (MediaService.Art is { } a) PillArt.Background = new ImageBrush(a) { Stretch = Stretch.UniformToFill }; else PillArt.Res(Border.BackgroundProperty, "Surface2");
        }
        eq.IsEnabled = music && !IsOpen && !hidden && !showAlert && !hud;
        if (IsOpen) { Morph(PanelW, PanelH, 14, 34, true); return; }
        if (showAlert) Morph(Math.Clamp(150 + Math.Max(alert!.Title.Length * 8, alert.Sub.Length * 6.6) + alert.Actions.Length * 44, 230, 560), 66, 10, 26, true);
        else if (hud) Morph(270, 38, 8, 17, true);
        else if (thin) Morph(130, 9, 3, 5, false);
        else Morph(music ? 214 : run ? 180 : 204, 32, 8, 14, false);
        UpdatePill();
    }

    void Morph(double w, double h, double ear, double radius, bool spring)
    {
        void A(DependencyProperty p, double to, IEasingFunction e, int ms)
        {
            if (shapeTo.GetValueOrDefault(p, double.NaN) == to) return;
            shapeTo[p] = to;
            Shape.BeginAnimation(p, new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms)) { EasingFunction = e });
        }
        IEasingFunction ease = spring ? new BackEase { Amplitude = .22, EasingMode = EasingMode.EaseOut } : new QuinticEase { EasingMode = EasingMode.EaseOut };
        var t = SystemParameters.ClientAreaAnimation ? spring ? 380 : 300 : 1;
        A(WidthProperty, w, ease, t); A(HeightProperty, h, ease, t);
        A(NotchShape.EarProperty, ear, new CubicEase(), t); A(NotchShape.RadiusProperty, radius, new CubicEase(), t);
    }

    void UpdatePill()
    {
        var n = DateTime.Now; var clock = n.ToString("HH:mm");
        PillTime.Text = clock; PillDate.Text = Fmt.Date(n);
        PillMid.Text = TimerService.Running ? TimerService.Text : clock;
        PillMid.Margin = new(PillRing.IsVisible ? 26 : 0, 0, 0, 0);
        PillRing.Value = TimerService.Fraction;
    }
    void Equalize() { foreach (Border b in PillEq.Children) b.Height = 4 + Random.Shared.NextDouble() * 10; }

    void OnTick()
    {
        TimerService.Tick(); ticks++;
        if (!IsOpen && !hidden && (TimerService.Running || ticks % 4 == 0)) UpdatePill();
        if (IsOpen && ticks % 2 == 0 && cache.GetValueOrDefault(page) is IPage p) p.Tick();
        if (ticks % 4 == 0) { CheckFullscreen(); ReminderService.Check(Show); }
        if (ticks % 40 == 0) { Native.Topmost(hwnd); VolumeService.Refresh(); CheckBattery(); }
        if (ticks % 7200 == 0) { _ = WeatherService.Get(); _ = RatesService.Get(); }
    }
    void CheckBattery()
    {
        var (level, charging) = StatsService.Battery();
        if (level <= 15 && !charging) { if (!lowBattery) Show(new("battery", $"Batareya {level}%", Seconds: 8)); lowBattery = true; } else lowBattery = false;
    }
    void CheckFullscreen()
    {
        var fs = !IsOpen && alert == null && Native.IsFullscreen(monitor);
        if (fs == hidden) return;
        hidden = fs; Shape.Visibility = fs ? Visibility.Hidden : Visibility.Visible; Sync();
    }

    // ---------- Ochish va yopish ----------
    public void OpenPanel(bool key)
    {
        hoverTimer.Stop(); outSince = default;
        if (key) byKey = true;
        if (!IsOpen)
        {
            IsOpen = true; hud = false; if (alert != null) { alert = null; alertTimer.Stop(); }
            CheckFullscreen(); AlertBox.Show(false); Panel.Show(true); Ui.FadeIn(Panel, 14); Sync(); cursor.Start(); SearchService.RefreshApps();
            (cache.GetValueOrDefault(page) as IPage)?.Shown();
            if (alerts.Count > 0) NextAlert();
        }
        if (key) { Activate(); Native.SetForegroundWindow(hwnd); (cache.GetValueOrDefault(page) as IPage)?.FocusInput(); }
    }

    public void ClosePanel(bool force = false)
    {
        if (!IsOpen || (pinned && !force)) return;
        IsOpen = byKey = pinned = false; Ui.SetOn(pinBtn, false); cursor.Stop(); SetDrag(false);
        ignoreHoverUntil = DateTime.Now.AddMilliseconds(350);
        (cache.GetValueOrDefault(page) as IPage)?.Hidden();
        Panel.Show(false); if (alert is { Important: false }) { alert = null; alertTimer.Stop(); }
        if (alert != null) LayoutAlert(); else AlertBox.Show(false);
        Sync();
        // Yozish avvalgi oynada davom etsin
        if (IsActive) { Keyboard.ClearFocus(); if (lastForeign != 0) Native.SetForegroundWindow(lastForeign); }
    }

    void WatchCursor()
    {
        if (!IsOpen || pinned || HoldOpen || dragging || (byKey && IsActive) || (IsActive && Keyboard.FocusedElement is TextBox)) { outSince = default; return; }
        if (Mouse.LeftButton == MouseButtonState.Pressed && Mouse.Captured != null) return;
        Native.GetCursorPos(out var c);
        var a = Shape.PointToScreen(new(-14, 0)); var b = Shape.PointToScreen(new(Shape.ActualWidth + 14, Shape.ActualHeight + 14));
        if (c.X >= a.X && c.X <= b.X && c.Y >= a.Y - 1 && c.Y <= b.Y) outSince = default;
        else if (outSince == default) outSince = DateTime.Now;
        else if (DateTime.Now - outSince > TimeSpan.FromMilliseconds(420)) ClosePanel();
    }

    public void Go(string id)
    {
        if (cache.GetValueOrDefault(page) is IPage old && page != id) old.Hidden();
        page = id;
        if (!cache.TryGetValue(id, out var c)) cache[id] = c = Pages.First(p => p.Id == id).Make();
        foreach (var (k, b) in tabs) Ui.SetOn(b, k == id);
        if (Host.Content != c) { Host.Content = c; Ui.FadeIn(c, 6); }
        if (IsOpen) (c as IPage)?.Shown();
        if (IsOpen && IsActive) Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => (c as IPage)?.FocusInput());
    }

    void OnKey(object s, KeyEventArgs e)
    {
        var ctrl = Keyboard.Modifiers == ModifierKeys.Control;
        if (cache.GetValueOrDefault(page) is SettingsPage { Recording: true }) return;
        if (e.Key == Key.Escape) { ClosePanel(true); e.Handled = true; }
        else if (ctrl && e.Key is Key.K or Key.F) { Go("search"); e.Handled = true; }
        else if (ctrl && e.Key is >= Key.D1 and <= Key.D9) { Go(Pages[e.Key - Key.D1].Id); e.Handled = true; }
        else if (ctrl && e.Key == Key.Tab) { var i = Array.FindIndex(Pages, p => p.Id == page); Go(Pages[(i + 1) % Pages.Length].Id); e.Handled = true; }
    }
    void OnTyped(object s, TextCompositionEventArgs e)
    {
        if (!IsOpen || Keyboard.FocusedElement is TextBox || cache.GetValueOrDefault(page) is SettingsPage { Recording: true } || string.IsNullOrWhiteSpace(e.Text) || char.IsControl(e.Text[0])) return;
        Go("search"); ((SearchPage)cache["search"]).Begin(e.Text); e.Handled = true;
    }

    // ---------- Fayl tashlash ----------
    void SetDrag(bool v) { dragging = v; DropHint.Show(v); }
    void OnDrag(object s, DragEventArgs e)
    {
        e.Handled = true;
        if (ShelfPage.DraggingOut || !e.Data.GetDataPresent(DataFormats.FileDrop)) { e.Effects = DragDropEffects.None; return; }
        e.Effects = DragDropEffects.Copy; SetDrag(true);
        if (!IsOpen) { Go("shelf"); OpenPanel(false); }
    }
    void OnDropped(object s, DragEventArgs e)
    {
        SetDrag(false);
        if (ShelfPage.DraggingOut || e.Data.GetData(DataFormats.FileDrop) is not string[] f) return;
        Store.Data.Shelf = [.. Store.Data.Shelf.Union(f, StringComparer.OrdinalIgnoreCase)]; Store.Save(); Go("shelf");
    }

    // ---------- Bildirishnomalar ----------
    public void Toast(string icon, string text) => Show(new(icon, text, Seconds: 1.5));
    public void Show(Alert a)
    {
        if (alert is { Important: false } || alert == null) { alerts.Enqueue(a); NextAlert(); }
        else alerts.Enqueue(a);
    }
    void NextAlert()
    {
        alertTimer.Stop();
        if (!alerts.TryDequeue(out alert)) { alert = null; AlertBox.Show(false); Sync(); CheckFullscreen(); return; }
        CheckFullscreen();
        AlertIcon.Kind = alert.Swatch == null ? alert.Icon : ""; AlertTitle.Text = alert.Title; AlertSub.Text = alert.Sub; AlertSub.Show(alert.Sub.Length > 0);
        if (alert.Swatch != null) AlertSwatch.Background = alert.Swatch; else AlertSwatch.Res(Border.BackgroundProperty, "Accent");
        AlertIcon.Res(UI.Icon.ForegroundProperty, "OnAccent");
        AlertActions.Children.Clear();
        foreach (var x in alert.Actions)
        {
            var b = new Button { Style = Ui.Style(x.Main ? "Main" : "Btn"), Width = 38, Height = 38, Padding = new(0), Margin = new(6, 0, 0, 0), ToolTip = x.Tip, Content = new Icon { Kind = x.Icon } };
            if (!x.Main) b.Res(BackgroundProperty, "Surface2");
            Ui.SetRadius(b, new(19)); b.Click += (_, _) => { x.Run(); NextAlert(); };
            AlertActions.Children.Add(b);
        }
        LayoutAlert(); Ui.FadeIn(AlertBox, IsOpen ? 12 : -8); Sync();
        alertTimer.Interval = TimeSpan.FromSeconds(alert.Seconds); alertTimer.Start();
    }
    void LayoutAlert()
    {
        AlertBox.Show(true);
        AlertBox.HorizontalAlignment = IsOpen ? HorizontalAlignment.Center : HorizontalAlignment.Stretch;
        AlertBox.VerticalAlignment = IsOpen ? VerticalAlignment.Bottom : VerticalAlignment.Top;
        AlertBox.Height = IsOpen ? 52 : 66; AlertBox.Margin = IsOpen ? new(0, 0, 0, 16) : new(10, 0, 10, 0);
        if (IsOpen) AlertBox.Res(Border.BackgroundProperty, "Surface2"); else AlertBox.Background = Brushes.Transparent;
    }
    void ShowHud()
    {
        if (alert != null || IsOpen) return;
        HudIcon.Kind = VolumeService.Muted ? "volume-x" : VolumeService.Level < .5 ? "volume-1" : "volume-2";
        HudBar.Width = 156 * (VolumeService.Muted ? 0 : VolumeService.Level); HudText.Text = $"{VolumeService.Level * 100:0}";
        if (!hud) { hud = true; Sync(); }
        hudTimer.Stop(); hudTimer.Start();
    }
    public static void Chime() => System.Media.SystemSounds.Exclamation.Play();
}
