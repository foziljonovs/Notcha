namespace Notcha.Pages;

public partial class SettingsPage : UserControl, IPage
{
    static Settings S => Store.Settings;
    public bool Recording { get; private set; }
    readonly WrapPanel cities = new();

    public SettingsPage() => InitializeComponent();
    public void Shown() { cities.Children.Clear(); Build(); }
    public void Hidden() { if (Recording) StopRecording(S.Hotkey); }

    void Row(string icon, string name, UIElement control)
    {
        var g = new Grid { MinHeight = 48 }; g.ColumnDefinitions.Add(new() { Width = new(34) }); g.ColumnDefinitions.Add(new() { Width = new(200) }); g.ColumnDefinitions.Add(new());
        var i = new Icon { Kind = icon, HorizontalAlignment = HorizontalAlignment.Left }.Res(Icon.ForegroundProperty, "Dim"); var t = Ui.Text(name, 14); Grid.SetColumn(t, 1); Grid.SetColumn(control, 2);
        g.Children.Add(i); g.Children.Add(t); g.Children.Add(control); Rows.Children.Add(g);
    }
    static StackPanel Pick(IEnumerable<(string Value, string Name)> o, string cur, Action<string> set)
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center }; foreach (var (v, n) in o) p.Children.Add(Ui.Chip(n, () => set(v), v == cur)); return p;
    }
    static CheckBox Switch(bool v, Action<bool> set) { var c = new CheckBox { Style = Ui.Style("Switch"), IsChecked = v, VerticalAlignment = VerticalAlignment.Center }; c.Click += (_, _) => { set(c.IsChecked == true); Store.Save(); }; return c; }
    static TextBox Box(string v, string hint) { var b = new TextBox { Style = Ui.Style("Input"), Text = v, Width = 240, Height = 36, HorizontalAlignment = HorizontalAlignment.Left }; Ui.SetHint(b, hint); return b; }
    void Apply() { Store.Save(); App.Notch.Place(); Build(); }

    void Build()
    {
        (cities.Parent as Panel)?.Children.Remove(cities); Rows.Children.Clear();
        var name = Box(S.Name, "Ismingiz"); name.MaxLength = 30; name.TextChanged += (_, _) => { S.Name = name.Text.Trim(); Store.Save(); }; Row("user", "Ism", name);
        var city = Box(S.City.Name, "Toshkent"); city.KeyDown += async (_, e) => { if (e.Key == Key.Enter && city.Text.Trim().Length > 1) await FindCity(city.Text.Trim()); };
        var cp = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; cp.Children.Add(city); cp.Children.Add(cities); Row("map-pin", "Shahar", cp);
        Row("palette", "Rang", Pick([("black", "Qora"), ("blue", "Ko‘k"), ("light", "Yorug‘")], S.Theme, v => { S.Theme = v; Theme.Apply(v); Apply(); }));
        Row("arrow-left-right", "Joylashuv", Pick([("left", "Chap"), ("center", "O‘rta"), ("right", "O‘ng")], S.Position, v => { S.Position = v; Apply(); }));
        Row("eye", "Yopiq ko‘rinish", Pick([("full", "Soat"), ("thin", "Chiziq")], S.Pill, v => { S.Pill = v; Apply(); }));
        var screens = Native.Screens();
        if (screens.Count > 1) Row("monitor", "Monitor", Pick(screens.Select((x, i) => (x.Device, $"{i + 1}")), screens.Any(x => x.Device == S.Monitor) ? S.Monitor : screens.First(x => x.Primary).Device, v => { S.Monitor = v; Apply(); }));
        Row("keyboard", "Tezkor tugma", hotkey = Hotkey());
        Row("mouse-pointer-2", "Sichqoncha bilan ochish", Switch(S.Hover, v => S.Hover = v)); Row("clipboard-list", "Bufer tarixi", Switch(S.Clips, v => S.Clips = v)); Row("volume-2", "Ovoz ko‘rsatkichi", Switch(S.Hud, v => S.Hud = v));
        Row("moon-star", "Namoz eslatmasi", Switch(S.Prayer, v => S.Prayer = v)); Row("power", "Windows bilan yoqish", Switch(S.Autostart, v => { S.Autostart = v; Sys.ApplyAutostart(); }));
        var quit = Ui.Chip("Chiqish", ((App)Application.Current).Quit); quit.HorizontalAlignment = HorizontalAlignment.Left; Row("log-out", "Dasturni yopish", quit);
    }

    async Task FindCity(string q)
    {
        cities.Children.Clear();
        try
        {
            foreach (var (c, sub) in await WeatherService.Find(q))
            {
                var b = Ui.Chip($"{c.Name}, {sub}", async () => { S.City = c; cities.Children.Clear(); Store.Data.Weather = null; Apply(); await WeatherService.Get(); }); b.Margin = new(0, 7, 6, 4); cities.Children.Add(b);
            }
            if (cities.Children.Count == 0) App.Notch.Toast("map-pin", "Topilmadi");
        }
        catch (Exception e) when (Web.IsNet(e)) { App.Notch.Toast("wifi", "Internet yo‘q"); }
    }

    Button hotkey = null!;
    Button Hotkey()
    {
        var b = Ui.Chip(S.Hotkey.Replace("+", " + "), () => { }); b.HorizontalAlignment = HorizontalAlignment.Left; b.VerticalAlignment = VerticalAlignment.Center;
        if (!App.Notch.HotkeyOk) { b.Res(ForegroundProperty, "Red"); b.ToolTip = "Bu tugma band, boshqasini tanlang"; }
        b.Click += (_, _) => { if (Recording) return; App.Notch.Activate(); Recording = true; b.Content = "Tugmalarni bosing…"; b.Focus(); App.Notch.SetHotkey(""); };
        b.PreviewKeyDown += OnRecord; b.LostKeyboardFocus += (_, _) => { if (Recording) StopRecording(S.Hotkey); };
        return b;
    }
    void OnRecord(object s, KeyEventArgs e)
    {
        if (!Recording) return; e.Handled = true;
        var k = e.Key == Key.System ? e.SystemKey : e.Key; var m = Keyboard.Modifiers;
        if (k == Key.Escape) { StopRecording(S.Hotkey); return; }
        if (k is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin || (m & (ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Windows)) == 0) return;
        StopRecording((m.HasFlag(ModifierKeys.Control) ? "Ctrl+" : "") + (m.HasFlag(ModifierKeys.Alt) ? "Alt+" : "") + (m.HasFlag(ModifierKeys.Shift) ? "Shift+" : "") + (m.HasFlag(ModifierKeys.Windows) ? "Win+" : "") + k);
    }
    void StopRecording(string key)
    {
        Recording = false; var old = S.Hotkey;
        if (App.Notch.SetHotkey(key)) S.Hotkey = key; else { App.Notch.SetHotkey(old); if (key != old) App.Notch.Toast("x", "Bu tugma band"); }
        Store.Save(); Build();
    }
}
