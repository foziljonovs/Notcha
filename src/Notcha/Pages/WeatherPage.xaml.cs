namespace Notcha.Pages;

public partial class WeatherPage : UserControl, IPage
{
    public WeatherPage() { InitializeComponent(); Draw(); }
    public async void Shown() { Draw(); await WeatherService.Get(); Draw(); }

    static StackPanel Fact(string icon, string text)
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(0, 3, 0, 3) };
        p.Children.Add(new Icon { Kind = icon, Size = 15 }.Res(UI.Icon.ForegroundProperty, "Dim")); var t = Ui.Text(text); t.Margin = new(10, 0, 0, 0); p.Children.Add(t); return p;
    }
    static T Mid<T>(T e, double top = 0) where T : FrameworkElement { e.HorizontalAlignment = HorizontalAlignment.Center; e.Margin = new(0, top, 0, 0); return e; }

    void Draw()
    {
        if (WeatherService.Current is not { } w || w.Days.Count == 0) { Icon.Kind = "cloud"; Temp.Text = "–"; Desc.Text = "Ma’lumot yo‘q"; City.Text = Store.Settings.City.Name; Facts.Children.Clear(); Hours.Children.Clear(); Days.Children.Clear(); return; }
        var (i, t) = WeatherService.Describe(w.Code, w.Day);
        Icon.Kind = i; Temp.Text = Fmt.Deg(w.Temp); Desc.Text = t; City.Text = w.City + (DateTime.Now - w.At > TimeSpan.FromHours(2) ? $", {Fmt.Due(w.At)}" : "");
        Facts.Children.Clear(); foreach (var f in new[] { Fact("sun", $"{Fmt.Deg(w.Feels)} seziladi"), Fact("wind", $"{w.Wind:0} km/soat"), Fact("droplets", $"{w.Humidity:0}%") }) Facts.Children.Add(f);
        Hours.Children.Clear(); var now = PrayerTimes.Now;
        foreach (var h in w.Hours.Where(h => h.Time > now.AddHours(-1)).Take(12))
        {
            var p = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            p.Children.Add(Mid(Ui.Text(h.Time.ToString("HH:mm"), 11, "Dim"))); p.Children.Add(Mid(new Icon { Kind = WeatherService.Describe(h.Code, h.Day).Icon, Size = 19 }, 8)); p.Children.Add(Mid(Ui.Text(Fmt.Deg(h.Temp), 13, bold: true), 7)); Hours.Children.Add(p);
        }
        Days.Children.Clear();
        foreach (var d in w.Days)
        {
            var today = d.Date.Date == now.Date; var p = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            p.Children.Add(Mid(Ui.Text(today ? "Bugun" : Fmt.DaysShort[(int)d.Date.DayOfWeek], 12, today ? "Accent" : "Dim", today)));
            p.Children.Add(Mid(new Icon { Kind = WeatherService.Describe(d.Code, true).Icon, Size = 22 }.Res(UI.Icon.ForegroundProperty, "Warm"), 8));
            var r = new StackPanel { Orientation = Orientation.Horizontal }; r.Children.Add(Ui.Text(Fmt.Deg(d.Max), 14, bold: true)); var lo = Ui.Text(Fmt.Deg(d.Min), 14, "Dim"); lo.Margin = new(7, 0, 0, 0); r.Children.Add(lo); p.Children.Add(Mid(r, 8));
            p.Children.Add(Mid(Ui.Text(d.Rain >= 10 ? $"{d.Rain}%" : " ", 11, "Accent"), 2));
            Days.Children.Add(new Border { Style = Ui.Style("Card"), Padding = new(0), Margin = new(4, 0, 4, 0), Child = p });
        }
    }
}
