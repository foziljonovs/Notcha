using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Notcha.Services;

public sealed partial class SearchHit : ObservableObject
{
    public required string Title { get; init; }
    public string Sub { get; init; } = "";
    public string Icon { get; init; } = "app-window";
    public required Action Run { get; init; }
    public bool KeepOpen { get; init; }
    [ObservableProperty] public partial BitmapSource? Image { get; set; }
    [ObservableProperty] public partial bool Selected { get; set; }
}

public static partial class SearchService
{
    sealed record AppEntry(string Name, string Id);
    static List<AppEntry> apps = []; static DateTime appsAt;
    [GeneratedRegex(@"^([\d\s]+(?:[.,]\d+)?)\s*([a-zA-Z]{3}|\$|€|so['‘’ʻ]m)(?:\s+(?:>|to|=)?\s*([a-zA-Z]{3}))?$")] private static partial Regex Money();

    /// <summary>Start menyusidagi barcha dasturlar ro'yxati fonda yangilanadi.</summary>
    public static void RefreshApps()
    {
        if (DateTime.Now - appsAt < TimeSpan.FromMinutes(10)) return;
        appsAt = DateTime.Now;
        var t = new Thread(() =>
        {
            try
            {
                dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!;
                var l = new List<AppEntry>();
                foreach (var i in shell.NameSpace("shell:AppsFolder").Items()) l.Add(new((string)i.Name, (string)i.Path));
                apps = l;
            }
            catch (Exception e) { Log.Write(e); }
        }) { IsBackground = true };
        t.SetApartmentState(ApartmentState.STA); t.Start();
    }

    static int Score(string name, string q)
    {
        var i = name.IndexOf(q, StringComparison.CurrentCultureIgnoreCase);
        return i < 0 ? 0 : i == 0 ? 3 : !char.IsLetterOrDigit(name[i - 1]) ? 2 : 1;
    }

    public static List<SearchHit> Find(string q, Action<string> go)
    {
        q = q.Trim(); var r = new List<SearchHit>(); if (q.Length == 0) return r;
        void Copy(string t) { if (ClipboardService.CopyText(t)) App.Notch.Toast("check", "Nusxalandi"); }

        if (Calc.Eval(q) is { } v) r.Add(new() { Title = Fmt.Num(v, 8), Sub = q, Icon = "calculator", KeepOpen = true, Run = () => Copy(v.ToString("0.##########")) });
        if (Money().Match(q) is { Success: true } m && Store.Data.Rates is { } rates && double.TryParse(m.Groups[1].Value.Replace(" ", "").Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture, out var amount))
        {
            static string C(string s) => s.ToUpperInvariant() switch { "$" => "USD", "€" => "EUR", var x when x.StartsWith("SO") && x.EndsWith('M') => "UZS", "SUM" or "SOM" => "UZS", var x => x };
            double? R(string c) => c == "UZS" ? 1 : rates.List.FirstOrDefault(x => x.Code == c)?.Value;
            var from = C(m.Groups[2].Value); var to = m.Groups[3].Success ? C(m.Groups[3].Value) : from == "UZS" ? "USD" : "UZS";
            if (R(from) is { } a && R(to) is { } b) { var x = amount * a / b; r.Add(new() { Title = $"{Fmt.Num(x)} {to}", Sub = $"{Fmt.Num(amount)} {from}", Icon = "banknote", KeepOpen = true, Run = () => Copy(x.ToString("0.##")) }); }
        }
        r.AddRange(Store.Data.Shortcuts.Where(s => Score(s.Name, q) > 0).Take(3).Select(s => new SearchHit { Title = s.Name, Icon = s.Url != null ? "link" : "app-window", Run = () => { _ = s.Url != null ? Sys.OpenUrl(s.Url) : Sys.Open(s.Path!); } }));
        foreach (var (a, _) in apps.Select(a => (a, s: Score(a.Name, q))).Where(x => x.s > 0).OrderByDescending(x => x.s).ThenBy(x => x.a.Name.Length).Take(6))
        {
            var path = @"shell:AppsFolder\" + a.Id; var h = new SearchHit { Title = a.Name, Run = () => Sys.Open("explorer.exe", path) };
            Load(h, path); r.Add(h);
        }
        r.AddRange(Store.Data.Todos.Where(t => !t.Done && Score(t.Text, q) > 0).Take(3).Select(t => new SearchHit { Title = t.Text, Sub = t.Due is { } d ? Fmt.Due(d) : "", Icon = "list-todo", KeepOpen = true, Run = () => go("todo") }));
        r.AddRange(Store.Data.Notes.Where(n => Score(n.Text, q) > 0).Take(3).Select(n => new SearchHit { Title = n.Text.Trim().Split('\n')[0], Icon = "notebook-pen", KeepOpen = true, Run = () => go("notes") }));
        r.AddRange(ClipboardService.Items.Where(c => Score(c.Title, q) > 0).Take(4).Select(c => new SearchHit { Title = c.Title, Icon = c.Icon, KeepOpen = true, Run = () => { if (ClipboardService.Copy(c)) App.Notch.Toast("check", "Nusxalandi"); } }));
        r.Add(new() { Title = q, Sub = "Google", Icon = "globe", Run = () => Sys.OpenUrl("https://www.google.com/search?q=" + Uri.EscapeDataString(q)) });
        return r;
    }
    static async void Load(SearchHit h, string path) => h.Image = await Images.IconAsync(path);
}
