namespace Notcha.Pages;

public partial class StatsPage : UserControl, IPage
{
    readonly (Ring Ring, TextBlock Value, TextBlock Sub, Border Card)[] g; int n; bool busy;
    public StatsPage()
    {
        InitializeComponent();
        g = [.. new[] { ("cpu", "Protsessor"), ("memory-stick", "Xotira"), ("hard-drive", "Disk"), ("battery-charging", "Batareya") }.Select(x =>
        {
            var ring = new Ring { Width = 118, Height = 118, Thickness = 9 }.Res(Ring.TrackProperty, "Surface2").Res(Ring.StrokeProperty, "Accent");
            var v = Ui.Text("", 25, bold: true); v.HorizontalAlignment = HorizontalAlignment.Center; v.Margin = new(0, 5, 0, 0); var s = Ui.Text("", 12, "Dim"); s.HorizontalAlignment = HorizontalAlignment.Center; s.Margin = new(0, 14, 0, 0);
            var inner = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; inner.Children.Add(new Icon { Kind = x.Item1 }.Res(Icon.ForegroundProperty, "Dim")); inner.Children.Add(v);
            var dial = new Grid { HorizontalAlignment = HorizontalAlignment.Center }; dial.Children.Add(ring); dial.Children.Add(inner);
            var p = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; p.Children.Add(dial); p.Children.Add(s);
            var card = new Border { Style = Ui.Style("Card"), Margin = new(6, 0, 6, 0), Child = p, ToolTip = x.Item2 }; Gauges.Children.Add(card); return (ring, v, s, card);
        })];
    }
    public void Shown() { n = 0; Tick(); }
    public async void Tick()
    {
        // Birinchi ikki o'lchov tez, keyin har 1,5 soniyada
        if (busy || n++ is var i && i > 1 && i % 3 != 0) return;
        busy = true; Stats s; try { s = await Task.Run(StatsService.Read); } finally { busy = false; }
        Set(0, s.Cpu, $"{Environment.ProcessorCount} oqim"); Set(1, s.MemUsed / s.MemTotal, $"{Fmt.Gb(s.MemUsed)} / {Fmt.Gb(s.MemTotal)} GB");
        Set(2, s.DiskTotal > 0 ? 1 - s.DiskFree / s.DiskTotal : 0, $"{Fmt.Gb(s.DiskFree)} GB bo‘sh"); g[3].Card.Show(s.Battery != null);
        if (s.Battery is { } b) { Set(3, b / 100.0, s.Charging ? "Quvvatlanmoqda" : "Batareyada"); g[3].Ring.Res(Ring.StrokeProperty, b <= 20 && !s.Charging ? "Red" : "Accent"); }
        Down.Text = Speed(s.Down); Up.Text = Speed(s.Up);
        Uptime.Text = s.Uptime.Days > 0 ? $"{s.Uptime.Days} kun {s.Uptime.Hours} soat" : $"{s.Uptime.Hours} soat {s.Uptime.Minutes} daq";
    }
    void Set(int i, double v, string sub) { g[i].Ring.To(v); g[i].Value.Text = $"{v * 100:0}%"; g[i].Sub.Text = sub; if (i < 3) g[i].Ring.Res(Ring.StrokeProperty, v > .88 ? "Red" : "Accent"); }
    static string Speed(double b) => b < 1048576 ? $"{b / 1024:0} KB/s" : $"{Fmt.Num(b / 1048576, 1)} MB/s";
    void Task_Click(object s, RoutedEventArgs e) { App.Notch.ClosePanel(true); Sys.TaskManager(); }
}
