using System.Windows.Media.Animation;

namespace Notcha.Pages;

public partial class TimerPage : UserControl, IPage
{
    static readonly (string Text, double Scale)[] Steps = [("Nafas oling", 1.8), ("Ushlab turing", 1.8), ("Chiqaring", 1), ("Ushlab turing", 1)];
    readonly DispatcherTimer breath = new() { Interval = TimeSpan.FromSeconds(4) }; int step; bool breathing;

    public TimerPage() { InitializeComponent(); TimerService.Changed += Build; breath.Tick += (_, _) => Step(); Build(); }
    public void Shown() { Build(); if (breathing) StartBreath(); }
    public void Hidden() => breath.Stop();

    void Build()
    {
        Modes.Children.Clear();
        foreach (var (m, n) in new[] { ("timer", "Taymer"), ("pomodoro", "Pomodoro"), ("stopwatch", "Sekundomer") })
            Modes.Children.Add(Ui.Chip(n, () => { breathing = false; breath.Stop(); TimerService.SetMode(m); Build(); }, !breathing && TimerService.Mode == m));
        Modes.Children.Add(Ui.Chip("Nafas", () => { breathing = true; Build(); StartBreath(); }, breathing));
        Presets.Children.Clear();
        if (TimerService.Mode == "timer")
        {
            foreach (var m in new[] { 5, 10, 15, 25, 45, 60 }) Presets.Children.Add(Ui.Chip(m.ToString(), () => TimerService.StartMinutes(m)));
            Presets.Children.Add(Ui.Chip("−1", () => TimerService.Adjust(-1))); Presets.Children.Add(Ui.Chip("+1", () => TimerService.Adjust(1))); Presets.Children.Add(Ui.Chip("+5", () => TimerService.Adjust(5)));
            foreach (Button b in Presets.Children) { b.MinWidth = 46; b.Padding = new(0); b.Margin = new(0, 0, 6, 6); }
        }
        Presets.Show(!breathing && TimerService.Mode == "timer"); Dial.Show(!breathing); Breath.Show(breathing); Buttons.Show(!breathing);
        PlayIcon.Kind = TimerService.Running ? "pause" : "play"; Tick();
    }
    public void Tick()
    {
        Time.Text = TimerService.Text; Time.FontSize = Time.Text.Length > 5 ? 46 : 58; Ring.Value = TimerService.Fraction;
        Ring.Res(UI.Ring.StrokeProperty, TimerService.Rest ? "Warm" : "Accent");
        Sub.Text = TimerService.End is { } e ? e.ToString("HH:mm") : TimerService.Mode == "pomodoro" ? TimerService.Rest ? "Tanaffus" : "Ish" : "";
    }
    void StartBreath() { step = 0; Step(); breath.Start(); }
    void Step()
    {
        var (t, k) = Steps[step++ % 4]; BreathText.Text = t; var a = new DoubleAnimation(k, TimeSpan.FromSeconds(3.8)) { EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } };
        Halo.RenderTransform.BeginAnimation(ScaleTransform.ScaleXProperty, a); Halo.RenderTransform.BeginAnimation(ScaleTransform.ScaleYProperty, a);
    }
    void Play_Click(object s, RoutedEventArgs e) => TimerService.Toggle();
    void Reset_Click(object s, RoutedEventArgs e) => TimerService.Reset();
}
