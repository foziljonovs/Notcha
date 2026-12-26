namespace Notcha.Pages;

public partial class PrayerPage : UserControl, IPage
{
    string drawn = "";
    public PrayerPage() { InitializeComponent(); Tick(); }
    public void Shown() { drawn = ""; Tick(); }

    public void Tick()
    {
        var now = PrayerTimes.Now; var n = PrayerTimes.Next(); var d = n.Time - now;
        Icon.Kind = n.Icon; Next.Text = n.Name; Left.Text = $"{(int)d.TotalHours}:{d.Minutes:00}:{d.Seconds:00}"; Place.Text = $"{Store.Settings.City.Name}, {Fmt.Date(now)}"; Ui.SetOn(Bell, Store.Settings.Prayer);
        var key = n.Name + n.Time; if (key == drawn) return; drawn = key;
        List.Children.Clear();
        foreach (var p in PrayerTimes.For(now))
        {
            var on = p.Time == n.Time; var ink = on ? "OnAccent" : p.Time < now ? "Dim" : "Ink";
            var row = new DockPanel(); var t = Ui.Text(p.Time.ToString("HH:mm"), 17, ink, true); DockPanel.SetDock(t, Dock.Right); row.Children.Add(t);
            row.Children.Add(new Icon { Kind = p.Icon }.Res(UI.Icon.ForegroundProperty, ink)); var name = Ui.Text(p.Name, 15, ink, on); name.Margin = new(16, 0, 0, 0); row.Children.Add(name);
            List.Children.Add(new Border { Height = 46, CornerRadius = new(14), Padding = new(18, 0, 18, 0), Margin = new(0, 2, 0, 2), Child = row }.Res(Border.BackgroundProperty, on ? "Accent" : "Surface"));
        }
    }
    void Bell_Click(object s, RoutedEventArgs e) { Store.Settings.Prayer = !Store.Settings.Prayer; Store.Save(); Tick(); }
}
