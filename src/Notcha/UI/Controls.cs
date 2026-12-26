using System.Globalization;
using System.Windows.Documents;
using System.Windows.Media.Animation;

namespace Notcha.UI;

public static partial class IconData
{
    static readonly Dictionary<string, Geometry> Cache = [];
    public static Geometry Get(string name)
    {
        if (Cache.TryGetValue(name, out var g)) return g;
        g = Raw.TryGetValue(name, out var d) ? Geometry.Parse(d) : Geometry.Empty;
        g.Freeze(); return Cache[name] = g;
    }
    public static IEnumerable<string> Names => Raw.Keys;
}

public sealed class Icon : FrameworkElement
{
    public static readonly DependencyProperty KindProperty = DependencyProperty.Register(nameof(Kind), typeof(string), typeof(Icon), new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(nameof(Size), typeof(double), typeof(Icon), new FrameworkPropertyMetadata(18.0, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty FilledProperty = DependencyProperty.Register(nameof(Filled), typeof(bool), typeof(Icon), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(typeof(Icon), new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));
    public string Kind { get => (string)GetValue(KindProperty); set => SetValue(KindProperty, value); }
    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }
    public bool Filled { get => (bool)GetValue(FilledProperty); set => SetValue(FilledProperty, value); }
    public Brush Foreground { get => (Brush)GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }

    protected override Size MeasureOverride(Size a) => new(Size, Size);
    protected override void OnRender(DrawingContext dc)
    {
        if (string.IsNullOrEmpty(Kind)) return;
        dc.PushTransform(new TranslateTransform((ActualWidth - Size) / 2, (ActualHeight - Size) / 2));
        dc.PushTransform(new ScaleTransform(Size / 24, Size / 24));
        dc.DrawGeometry(Filled ? Foreground : null, new Pen(Foreground, 1.9) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }, IconData.Get(Kind));
        dc.Pop(); dc.Pop();
    }
}

/// <summary>Ekran tepasidan "oqib tushgan" shakl: yuqori burchaklari tashqariga, pastkilari ichkariga egilgan.</summary>
public sealed class NotchShape : Grid
{
    static DependencyProperty Reg(string n, object v, Type t) => DependencyProperty.Register(n, t, typeof(NotchShape), new FrameworkPropertyMetadata(v, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsArrange));
    public static readonly DependencyProperty EarProperty = Reg(nameof(Ear), 8.0, typeof(double));
    public static readonly DependencyProperty RadiusProperty = Reg(nameof(Radius), 14.0, typeof(double));
    public static readonly DependencyProperty FillProperty = Reg(nameof(Fill), Brushes.Black, typeof(Brush));
    public static readonly DependencyProperty StrokeProperty = Reg(nameof(Stroke), Brushes.Transparent, typeof(Brush));
    public double Ear { get => (double)GetValue(EarProperty); set => SetValue(EarProperty, value); }
    public double Radius { get => (double)GetValue(RadiusProperty); set => SetValue(RadiusProperty, value); }
    public Brush Fill { get => (Brush)GetValue(FillProperty); set => SetValue(FillProperty, value); }
    public Brush Stroke { get => (Brush)GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }

    Geometry Outline(double w, double h, bool closed)
    {
        double e = Math.Min(Ear, h / 2), r = Math.Max(0, Math.Min(Math.Min(Radius, h - e), (w - 2 * e) / 2)), k = .45;
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(new(0, 0), true, closed);
            c.BezierTo(new(e * (1 - k), 0), new(e, e * k), new(e, e), true, true);
            c.LineTo(new(e, h - r), true, true);
            c.BezierTo(new(e, h - r * k), new(e + r * k, h), new(e + r, h), true, true);
            c.LineTo(new(w - e - r, h), true, true);
            c.BezierTo(new(w - e - r * k, h), new(w - e, h - r * k), new(w - e, h - r), true, true);
            c.LineTo(new(w - e, e), true, true);
            c.BezierTo(new(w - e, e * k), new(w - e * (1 - k), 0), new(w, 0), true, true);
        }
        g.Freeze(); return g;
    }
    protected override Geometry GetLayoutClip(Size slot) => Outline(ActualWidth, ActualHeight, true);
    protected override void OnRender(DrawingContext dc)
    {
        if (ActualWidth < 1 || ActualHeight < 1) return;
        dc.DrawGeometry(Fill, null, Outline(ActualWidth, ActualHeight, true));
        dc.DrawGeometry(null, new Pen(Stroke, 2), Outline(ActualWidth, ActualHeight, false));
    }
}

/// <summary>Halqa ko'rinishidagi ko'rsatkich.</summary>
public sealed class Ring : FrameworkElement
{
    static DependencyProperty Reg(string n, object v, Type t) => DependencyProperty.Register(n, t, typeof(Ring), new FrameworkPropertyMetadata(v, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty ValueProperty = Reg(nameof(Value), 0.0, typeof(double));
    public static readonly DependencyProperty ThicknessProperty = Reg(nameof(Thickness), 6.0, typeof(double));
    public static readonly DependencyProperty StrokeProperty = Reg(nameof(Stroke), Brushes.Teal, typeof(Brush));
    public static readonly DependencyProperty TrackProperty = Reg(nameof(Track), Brushes.Gray, typeof(Brush));
    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double Thickness { get => (double)GetValue(ThicknessProperty); set => SetValue(ThicknessProperty, value); }
    public Brush Stroke { get => (Brush)GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }
    public Brush Track { get => (Brush)GetValue(TrackProperty); set => SetValue(TrackProperty, value); }

    public void To(double v) => BeginAnimation(ValueProperty, new DoubleAnimation(v, TimeSpan.FromMilliseconds(500)) { EasingFunction = new CubicEase() });
    protected override void OnRender(DrawingContext dc)
    {
        double r = (Math.Min(ActualWidth, ActualHeight) - Thickness) / 2; if (r <= 0) return;
        var c = new Point(ActualWidth / 2, ActualHeight / 2);
        dc.DrawEllipse(null, new Pen(Track, Thickness), c, r, r);
        var v = Math.Clamp(Value, 0, 1); if (v < .002) return;
        var pen = new Pen(Stroke, Thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        if (v > .998) { dc.DrawEllipse(null, pen, c, r, r); return; }
        var a = v * 2 * Math.PI; var g = new StreamGeometry();
        using (var x = g.Open()) { x.BeginFigure(new(c.X, c.Y - r), false, false); x.ArcTo(new(c.X + r * Math.Sin(a), c.Y - r * Math.Cos(a)), new(r, r), 0, v > .5, SweepDirection.Clockwise, true, false); }
        dc.DrawGeometry(null, pen, g);
    }
}

/// <summary>Bitta kurs chizig'i. Sichqoncha ustida kun va qiymat ko'rinadi.</summary>
public sealed class RateChart : FrameworkElement
{
    List<RatePoint> data = []; double mouse = -1;
    static DependencyProperty Reg(string n) => DependencyProperty.Register(n, typeof(Brush), typeof(RateChart), new FrameworkPropertyMetadata(Brushes.Gray, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty StrokeProperty = Reg(nameof(Stroke)), InkProperty = Reg(nameof(Ink)), DimProperty = Reg(nameof(Dim)), SurfaceProperty = Reg(nameof(Surface));
    public Brush Stroke { get => (Brush)GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }
    public Brush Ink { get => (Brush)GetValue(InkProperty); set => SetValue(InkProperty, value); }
    public Brush Dim { get => (Brush)GetValue(DimProperty); set => SetValue(DimProperty, value); }
    public Brush Surface { get => (Brush)GetValue(SurfaceProperty); set => SetValue(SurfaceProperty, value); }

    public void Set(List<RatePoint> d) { data = d; InvalidateVisual(); }
    protected override void OnMouseMove(MouseEventArgs e) { mouse = e.GetPosition(this).X; InvalidateVisual(); }
    protected override void OnMouseLeave(MouseEventArgs e) { mouse = -1; InvalidateVisual(); }

    FormattedText Txt(string s, double size, Brush b, bool bold = false) => new(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
        new Typeface(TextElement.GetFontFamily(this), FontStyles.Normal, bold ? FontWeights.SemiBold : FontWeights.Normal, FontStretches.Normal), size, b, VisualTreeHelper.GetDpi(this).PixelsPerDip);

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight; const double top = 34, bottom = 20, side = 6;
        dc.DrawRectangle(Brushes.Transparent, null, new(0, 0, w, h));
        if (data.Count < 2 || h < 80) return;
        double min = data.Min(p => p.Value), max = data.Max(p => p.Value), pad = Math.Max((max - min) * .12, max * .0005); min -= pad; max += pad;
        double t0 = data[0].Date.Ticks, t1 = data[^1].Date.Ticks;
        Point P(RatePoint p) => new(side + (w - 2 * side) * (p.Date.Ticks - t0) / (t1 - t0), top + (h - top - bottom) * (1 - (p.Value - min) / (max - min)));
        var pts = data.Select(P).ToList();
        var area = new StreamGeometry(); using (var c = area.Open()) { c.BeginFigure(new(pts[0].X, h - bottom), true, true); c.PolyLineTo(pts, false, false); c.LineTo(new(pts[^1].X, h - bottom), false, false); }
        var line = new StreamGeometry(); using (var c = line.Open()) { c.BeginFigure(pts[0], false, false); c.PolyLineTo([.. pts.Skip(1)], true, true); }
        dc.PushOpacity(.1); dc.DrawGeometry(Stroke, null, area); dc.Pop();
        dc.DrawGeometry(null, new Pen(Stroke, 2) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, line);

        var i = mouse < 0 ? data.Count - 1 : Enumerable.Range(0, pts.Count).MinBy(k => Math.Abs(pts[k].X - mouse));
        if (mouse >= 0) { dc.PushOpacity(.35); dc.DrawLine(new Pen(Dim, 1), new(pts[i].X, top), new(pts[i].X, h - bottom)); dc.Pop(); }
        dc.DrawEllipse(Stroke, new Pen(Surface, 2), pts[i], 5, 5);

        var val = Txt(Fmt.Num(data[i].Value), 17, Ink, true); dc.DrawText(val, new(side, 0));
        var chg = data[i].Value / data[0].Value - 1;
        dc.DrawText(Txt((chg >= 0 ? "+" : "−") + Fmt.Num(Math.Abs(chg) * 100) + "%", 12, Dim), new(side + val.Width + 10, 5));
        dc.DrawText(Txt(Fmt.Date(data[0].Date), 11, Dim), new(side, h - 15));
        var last = Txt(Fmt.Date(data[^1].Date), 11, Dim); dc.DrawText(last, new(w - side - last.Width, h - 15));
        if (mouse >= 0) { var d = Txt(Fmt.Date(data[i].Date), 12, Dim); dc.DrawText(d, new(w - side - d.Width, 5)); }
    }
}

/// <summary>Uslublar uchun qo'shimcha xossalar.</summary>
public static class Ui
{
    public static readonly DependencyProperty RadiusProperty = DependencyProperty.RegisterAttached("Radius", typeof(CornerRadius), typeof(Ui), new(new CornerRadius(11)));
    public static readonly DependencyProperty HintProperty = DependencyProperty.RegisterAttached("Hint", typeof(string), typeof(Ui), new(""));
    public static readonly DependencyProperty OnProperty = DependencyProperty.RegisterAttached("On", typeof(bool), typeof(Ui), new(false));
    public static CornerRadius GetRadius(DependencyObject o) => (CornerRadius)o.GetValue(RadiusProperty);
    public static void SetRadius(DependencyObject o, CornerRadius v) => o.SetValue(RadiusProperty, v);
    public static string GetHint(DependencyObject o) => (string)o.GetValue(HintProperty);
    public static void SetHint(DependencyObject o, string v) => o.SetValue(HintProperty, v);
    public static bool GetOn(DependencyObject o) => (bool)o.GetValue(OnProperty);
    public static void SetOn(DependencyObject o, bool v) => o.SetValue(OnProperty, v);

    public static Style Style(string key) => (Style)Application.Current.FindResource(key);
    public static T Res<T>(this T e, DependencyProperty p, string key) where T : FrameworkElement { e.SetResourceReference(p, key); return e; }
    public static bool Show(this UIElement e, bool v) { e.Visibility = v ? Visibility.Visible : Visibility.Collapsed; return v; }

    public static TextBlock Text(string t, double size = 13, string brush = "Ink", bool bold = false) =>
        new TextBlock { Text = t, FontSize = size, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center }.Res(TextBlock.ForegroundProperty, brush);

    public static Button Chip(string text, Action click, bool on = false)
    {
        var b = new Button { Content = text, Style = Style("Chip") }; SetOn(b, on); b.Click += (_, _) => click(); return b;
    }
    /// <summary>Tugma ustidagi yozuv/ikonkadan bog'langan ma'lumotni oladi.</summary>
    public static T Item<T>(object sender) => (T)((FrameworkElement)sender).DataContext;

    public static void FadeIn(UIElement e, double dy = 8)
    {
        var t = new TranslateTransform(); e.RenderTransform = t;
        var ease = new CubicEase();
        e.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180)));
        t.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(dy, 0, TimeSpan.FromMilliseconds(240)) { EasingFunction = ease });
    }
}

public static class Theme
{
    static readonly Dictionary<string, string[]> Sets = new()
    {
        //          Bg         Surface    Surface2   Line       Ink        Dim        Accent     OnAccent   Warm       Red
        ["black"] = ["#000000", "#15171B", "#23262D", "#1EFFFFFF", "#F5F6F7", "#9298A3", "#4FD1C5", "#04211E", "#F5B83D", "#FF7A6B"],
        ["blue"] = ["#101D43", "#1A2B5C", "#263B78", "#1EFFFFFF", "#F6F1E4", "#AAB6D6", "#4FD1C5", "#0B1836", "#F5B83D", "#FF8A7A"],
        ["light"] = ["#FFFFFF", "#F1F3F5", "#E2E6EA", "#22000000", "#14171C", "#626A76", "#0B7F76", "#FFFFFF", "#A86200", "#C93B2B"],
    };
    static readonly string[] Keys = ["Bg", "Surface", "Surface2", "Line", "Ink", "Dim", "Accent", "OnAccent", "Warm", "Red"];
    public static void Apply(string name)
    {
        var s = Sets.GetValueOrDefault(name) ?? Sets["black"];
        for (var i = 0; i < Keys.Length; i++) { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(s[i])); b.Freeze(); Application.Current.Resources[Keys[i]] = b; }
    }
}
