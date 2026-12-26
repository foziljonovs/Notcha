namespace Notcha.Pages;

public partial class HomePage : UserControl, IPage
{
    readonly TodoList todos = new() { OnlyOpen = true, Compact = true };
    bool quiet;

    public HomePage()
    {
        InitializeComponent(); Todos.Content = todos; Tick();
        MediaService.Changed += Media; VolumeService.Changed += _ => Volume(); Media(); Volume();
    }

    public async void Shown() { todos.Refresh(); VolumeService.Refresh(); Volume(); Media(); Weather(); await WeatherService.Get(); Weather(); }

    public void Tick()
    {
        var n = DateTime.Now; Clock.Text = n.ToString("HH:mm"); Date.Text = $"{Fmt.Days[(int)n.DayOfWeek]}, {Fmt.Date(n)}";
        var name = Store.Settings.Name;
        Hello.Text = (n.Hour < 5 ? "Xayrli tun" : n.Hour < 11 ? "Xayrli tong" : n.Hour < 18 ? "Xayrli kun" : "Xayrli kech") + (name.Length > 0 ? ", " + name : "");
        var p = PrayerTimes.Next(); PrayerIcon.Kind = p.Icon; PrayerText.Text = $"{p.Name}  {p.Time:HH:mm}";
        Progress();
    }

    void Weather()
    {
        if (WeatherService.Current is not { } w || w.Days.Count == 0) { WeatherBtn.Visibility = Visibility.Hidden; return; }
        WeatherBtn.Visibility = Visibility.Visible; var (i, t) = WeatherService.Describe(w.Code, w.Day);
        WIcon.Kind = i; WTemp.Text = Fmt.Deg(w.Temp); WRange.Text = $"{Fmt.Deg(w.Days[0].Min)} / {Fmt.Deg(w.Days[0].Max)}"; WeatherBtn.ToolTip = $"{w.City}, {t}";
    }

    void Media()
    {
        var has = MediaService.Has;
        Title.Text = has ? MediaService.Title : "Musiqa yo‘q"; Artist.Text = has ? MediaService.Artist : "";
        PlayIcon.Kind = MediaService.Playing ? "pause" : "play";
        ArtIcon.Show(!has || MediaService.Art == null);
        if (has && MediaService.Art is { } a) Art.Background = new ImageBrush(a) { Stretch = Stretch.UniformToFill }; else Art.Res(Border.BackgroundProperty, "Surface2");
        Progress();
    }
    void Progress()
    {
        var d = MediaService.Duration; SeekRow.Visibility = MediaService.Has && d.TotalSeconds > 1 ? Visibility.Visible : Visibility.Hidden;
        if (d.TotalSeconds < 1 || Seek.IsMouseCaptureWithin) return;
        Seek.Value = MediaService.Position / d; Pos.Text = Fmt.Span(MediaService.Position.TotalSeconds); Len.Text = Fmt.Span(d.TotalSeconds);
    }
    void Volume()
    {
        quiet = true; if (!Vol.IsMouseCaptureWithin) Vol.Value = VolumeService.Level; quiet = false;
        Vol.IsEnabled = VolumeService.Available; Vol.Opacity = VolumeService.Muted ? .4 : 1;
        VolIcon.Kind = VolumeService.Muted ? "volume-x" : VolumeService.Level < .5 ? "volume-1" : "volume-2";
    }

    void Vol_Changed(object s, RoutedPropertyChangedEventArgs<double> e) { if (!quiet && IsInitialized) VolumeService.Set(e.NewValue); }
    void Seek_Up(object s, MouseButtonEventArgs e) => Dispatcher.BeginInvoke(DispatcherPriority.Input, () => MediaService.Seek(Seek.Value));
    void Mute_Click(object s, RoutedEventArgs e) => VolumeService.ToggleMute();
    void Prev_Click(object s, RoutedEventArgs e) => MediaService.Prev();
    void Play_Click(object s, RoutedEventArgs e) => MediaService.Toggle();
    void Next_Click(object s, RoutedEventArgs e) => MediaService.Next();
    void Weather_Click(object s, RoutedEventArgs e) => App.Notch.Go("weather");
    void Prayer_Click(object s, RoutedEventArgs e) => App.Notch.Go("prayer");
    void Timer_Click(object s, RoutedEventArgs e) { TimerService.StartMinutes(double.Parse((string)((Button)s).Tag)); App.Notch.Go("timer"); }
    void Input_KeyDown(object s, KeyEventArgs e) { if (e.Key == Key.Enter && TodoList.Add(Input.Text)) Input.Clear(); }
}
