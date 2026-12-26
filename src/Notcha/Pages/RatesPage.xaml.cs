using System.Globalization;

namespace Notcha.Pages;

public partial class RatesPage : UserControl, IPage
{
    static readonly string[] Codes = ["UZS", "USD", "EUR", "RUB", "KZT", "CNY", "TRY", "GBP", "KRW", "AED"];
    RatesCache? rates; string code = "USD", chart = "USD";
    public RatesPage() => InitializeComponent();
    public void FocusInput() { Amount.Focus(); Amount.SelectAll(); }

    public async void Shown() { rates = Store.Data.Rates; Draw(); rates = await RatesService.Get(); Draw(); await Load(); }
    async Task Load()
    {
        var c = chart; Wait.Show(true); Chart.Set([]); var h = await RatesService.History(c); if (c != chart) return;
        Chart.Set(h); Wait.Show(h.Count < 2);
    }
    double Value(string c) => c == "UZS" ? 1 : rates?.List.FirstOrDefault(x => x.Code == c)?.Value ?? 0;

    void Draw()
    {
        List.Children.Clear(); Code.Text = code; if (rates == null) { Updated.Text = "Internet yo‘q"; return; }
        var ok = double.TryParse(Amount.Text.Replace(" ", "").Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var v);
        foreach (var c in Codes.Where(c => c != code && Value(c) > 0))
        {
            var x = v * Value(code) / Value(c); var row = new DockPanel();
            var sum = Ui.Text(ok ? Fmt.Num(x, x < 1 ? 4 : 2) : "–", 16, bold: true); DockPanel.SetDock(sum, Dock.Right); row.Children.Add(sum);
            row.Children.Add(Ui.Text(c, 13, "Dim", true));
            var b = new Button { Style = Ui.Style("Btn"), Height = 42, Content = row, HorizontalContentAlignment = HorizontalAlignment.Stretch, Margin = new(0, 0, 0, 5), ToolTip = rates.List.FirstOrDefault(r => r.Code == c)?.Name ?? "O‘zbek so‘mi" };
            b.Click += (_, _) => { code = c; if (c != "UZS" && c != chart) { chart = c; _ = Load(); } Draw(); };
            List.Children.Add(b);
        }
        Updated.Text = $"Markaziy bank, {rates.Date}";
    }
    void Amount_TextChanged(object s, TextChangedEventArgs e) { if (IsInitialized) Draw(); }
}
