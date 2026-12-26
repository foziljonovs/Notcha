namespace Notcha.Pages;

public partial class WorldPage : UserControl, IPage
{
    static readonly Dictionary<string, string> Names = new()
    {
        ["Asia/Tashkent"] = "Toshkent", ["Europe/Moscow"] = "Moskva", ["Europe/Istanbul"] = "Istanbul", ["Asia/Dubai"] = "Dubay", ["Asia/Seoul"] = "Seul", ["America/New_York"] = "Nyu-York", ["Europe/London"] = "London", ["Europe/Berlin"] = "Berlin",
        ["Europe/Paris"] = "Parij", ["Asia/Tokyo"] = "Tokio", ["Asia/Shanghai"] = "Pekin", ["Asia/Almaty"] = "Olmaota", ["America/Los_Angeles"] = "Los-Anjeles", ["America/Chicago"] = "Chikago", ["Asia/Kolkata"] = "Dehli", ["Europe/Warsaw"] = "Varshava",
        ["Asia/Riyadh"] = "Makka", ["Asia/Dushanbe"] = "Dushanbe", ["Asia/Bishkek"] = "Bishkek", ["Asia/Singapore"] = "Singapur", ["Australia/Sydney"] = "Sidney"
    };
    int minute = -1;
    public WorldPage() => InitializeComponent();
    public void Shown() { Draw(); }
    public void Hidden() { Picker.Show(false); Offset.Value = 0; }
    public void Tick() { if (DateTime.Now.Minute != minute) Draw(); }

    void Draw()
    {
        minute = DateTime.Now.Minute; var utc = DateTime.UtcNow.AddHours(Offset.Value); var local = utc.ToLocalTime(); Zones.Children.Clear();
        foreach (var z in Store.Data.Zones)
        {
            if (!TimeZoneInfo.TryFindSystemTimeZoneById(z, out var tz)) continue;
            var t = TimeZoneInfo.ConvertTimeFromUtc(utc, tz); var diff = (t - local).TotalHours; var day = (t.Date - local.Date).Days; var work = t.Hour is >= 9 and < 18;
            var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            left.Children.Add(Ui.Text(Names.GetValueOrDefault(z) ?? z.Split('/')[^1].Replace('_', ' '), 14, bold: true));
            var sub = Ui.Text(Math.Abs(diff) < .01 ? "Shu yerda" : $"{(diff > 0 ? "+" : "−")}{Fmt.Num(Math.Abs(diff), 1)} soat{(day > 0 ? ", ertaga" : day < 0 ? ", kecha" : "")}", 12, "Dim"); sub.Margin = new(0, 3, 0, 0); left.Children.Add(sub);
            var time = Ui.Text(t.ToString("HH:mm"), 25, "Ink", true); DockPanel.SetDock(time, Dock.Right);
            var p = new DockPanel(); p.Children.Add(time); p.Children.Add(new Icon { Kind = t.Hour is >= 6 and < 19 ? "sun" : "moon", Size = 17, Margin = new(0, 0, 12, 0) }.Res(Icon.ForegroundProperty, work ? "Warm" : "Dim")); p.Children.Add(left);
            var x = new Button { Style = Ui.Style("MiniBtn"), Width = 22, Height = 22, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new(0, 7, 7, 0), Opacity = 0, ToolTip = "Olib tashlash", Content = new Icon { Kind = "x", Size = 12 } };
            x.Click += (_, _) => { Store.Data.Zones.Remove(z); Store.Save(); Draw(); };
            var g = new Grid { Height = 78 }; g.Children.Add(new Border { Style = Ui.Style("Card"), Margin = new(4), Padding = new(16, 0, 18, 0), Child = p }); g.Children.Add(x);
            g.MouseEnter += (_, _) => x.Opacity = 1; g.MouseLeave += (_, _) => x.Opacity = 0; Zones.Children.Add(g);
        }
        Cities.Children.Clear();
        foreach (var (z, n) in Names.Where(n => !Store.Data.Zones.Contains(n.Key))) { var b = Ui.Chip(n, () => { Store.Data.Zones.Add(z); Store.Save(); Draw(); }); b.Margin = new(0, 0, 6, 6); Cities.Children.Add(b); }
    }
    void Offset_Changed(object s, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!IsInitialized) return;
        Now.Content = Offset.Value == 0 ? "Hozir" : $"{(Offset.Value > 0 ? "+" : "−")}{Fmt.Num(Math.Abs(Offset.Value), 1)} soat"; Draw();
    }
    void Now_Click(object s, RoutedEventArgs e) => Offset.Value = 0;
    void Add_Click(object s, RoutedEventArgs e) => Ui.SetOn(AddBtn, Picker.Show(!Picker.IsVisible));
}
