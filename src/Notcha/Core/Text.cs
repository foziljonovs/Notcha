using System.Globalization;
using System.Text.RegularExpressions;

namespace Notcha.Core;

public static class Fmt
{
    public static readonly string[] Days = ["Yakshanba", "Dushanba", "Seshanba", "Chorshanba", "Payshanba", "Juma", "Shanba"];
    public static readonly string[] DaysShort = ["Yak", "Dush", "Sesh", "Chor", "Pay", "Jum", "Shan"];
    public static readonly string[] Months = ["yanvar", "fevral", "mart", "aprel", "may", "iyun", "iyul", "avgust", "sentabr", "oktabr", "noyabr", "dekabr"];
    static readonly NumberFormatInfo Nfi = new() { NumberGroupSeparator = " ", NumberDecimalSeparator = "," };

    public static string Num(double v, int digits = 2) => v.ToString("#,0." + new string('#', digits), Nfi);
    public static string Date(DateTime d) => $"{d.Day}-{Months[d.Month - 1]}";
    public static string Deg(double t) => $"{(int)Math.Round(t)}°".Replace('-', '−');
    public static string Gb(double bytes) => Num(bytes / 1073741824, bytes > 1e11 ? 0 : 1);
    public static string Size(long b) => b < 1048576 ? $"{Math.Max(1, b / 1024)} KB" : b < 1073741824 ? $"{Num(b / 1048576.0, 1)} MB" : $"{Gb(b)} GB";
    public static string Span(double sec)
    {
        var s = (long)sec;
        return s >= 3600 ? $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}" : $"{s / 60:00}:{s % 60:00}";
    }
    public static string Due(DateTime d)
    {
        var n = (d.Date - DateTime.Today).Days;
        var day = n switch { 0 => "", 1 => "Ertaga ", -1 => "Kecha ", _ => Date(d) + " " };
        return day + d.ToString("HH:mm");
    }
}

/// <summary>"ertaga 15:00 hisobot", "30 daqiqadan keyin choy", "juma 9:00 yig'ilish" kabi matndan vaqtni ajratadi.</summary>
public static partial class DueParser
{
    [GeneratedRegex(@"(?<!\S)(\d{1,3})\s*(daqiqa|daq|minut|min|soat)(?:dan)?(?:\s+(?:keyin|so['‘’ʻ`]?ng))?(?!\S)", RegexOptions.IgnoreCase)] private static partial Regex Rel();
    [GeneratedRegex(@"(?<!\S)(?:soat\s+)?([01]?\d|2[0-3]):([0-5]\d)(?:\s*(?:da|ga))?(?!\S)", RegexOptions.IgnoreCase)] private static partial Regex Clock();
    [GeneratedRegex(@"(?<!\S)(bugun|ertaga|indinga|dushanba|seshanba|chorshanba|payshanba|juma|shanba|yakshanba)(?:\s+kuni)?(?!\S)", RegexOptions.IgnoreCase)] private static partial Regex Day();
    [GeneratedRegex(@"(?<!\S)(\d{1,2})[.](\d{1,2})(?:[.](\d{4}))?(?!\S)")] private static partial Regex Dmy();
    [GeneratedRegex(@"\s+")] private static partial Regex Ws();

    public static (string Text, DateTime? Due) Parse(string input, DateTime now)
    {
        DateTime? date = null, due = null; TimeSpan? time = null;
        var s = input;
        void Cut(Match m) => s = s.Remove(m.Index, m.Length).Insert(m.Index, " ");

        if (Rel().Match(s) is { Success: true } r)
        {
            var n = int.Parse(r.Groups[1].Value);
            due = r.Groups[2].Value.StartsWith("soat", StringComparison.OrdinalIgnoreCase) ? now.AddHours(n) : now.AddMinutes(n);
            Cut(r);
        }
        else
        {
            if (Clock().Match(s) is { Success: true } c) { time = new(int.Parse(c.Groups[1].Value), int.Parse(c.Groups[2].Value), 0); Cut(c); }
            if (Day().Match(s) is { Success: true } d)
            {
                var w = d.Groups[1].Value.ToLowerInvariant();
                date = w switch { "bugun" => now.Date, "ertaga" => now.Date.AddDays(1), "indinga" => now.Date.AddDays(2), _ => NextDay(w, now) };
                Cut(d);
            }
            else if (Dmy().Match(s) is { Success: true } m
                && DateTime.TryParseExact($"{m.Groups[1].Value}.{m.Groups[2].Value}.{(m.Groups[3].Success ? m.Groups[3].Value : now.Year)}", "d.M.yyyy", CultureInfo.InvariantCulture, 0, out var x))
            {
                date = x < now.Date && !m.Groups[3].Success ? x.AddYears(1) : x;
                Cut(m);
            }
            if (date != null) due = date + (time ?? (date == now.Date && now.Hour >= 9 ? new TimeSpan(Math.Min(now.Hour + 1, 23), 0, 0) : new TimeSpan(9, 0, 0)));
            else if (time != null) due = now.Date + time > now ? now.Date + time : now.Date.AddDays(1) + time;
        }
        var text = Ws().Replace(s, " ").Trim();
        return text.Length == 0 ? (input.Trim(), due) : (text, due);
    }

    static DateTime NextDay(string w, DateTime now)
    {
        var i = Array.FindIndex(Fmt.Days, x => x.Equals(w, StringComparison.OrdinalIgnoreCase));
        var add = (i - (int)now.DayOfWeek + 7) % 7;
        return now.Date.AddDays(add == 0 ? 7 : add);
    }
}

/// <summary>Arifmetik ifodalar: + - * / ^ % va qavslar.</summary>
public sealed class Calc
{
    readonly string s; int i;
    Calc(string s) => this.s = s;

    public static double? Eval(string text)
    {
        var t = text.Replace(" ", "").Replace(',', '.').Replace('×', '*').Replace('÷', '/').Replace(':', '/').TrimEnd('=');
        if (t.Length < 3 || !t.Any(char.IsDigit) || !t.Skip(1).Any(c => "+-*/^%".Contains(c)) || t.Any(c => !char.IsDigit(c) && !"+-*/^%().".Contains(c))) return null;
        try { var c = new Calc(t); var v = c.Sum(); return c.i == t.Length && double.IsFinite(v) ? v : null; }
        catch (FormatException) { return null; }
    }
    char Cur => i < s.Length ? s[i] : '\0';
    double Sum() { var v = Mul(); while (Cur is '+' or '-') v = s[i++] == '+' ? v + Mul() : v - Mul(); return v; }
    double Mul() { var v = Unary(); while (Cur is '*' or '/') v = s[i++] == '*' ? v * Unary() : v / Unary(); return v; }
    double Unary() => Cur == '-' ? -Next(Unary) : Cur == '+' ? Next(Unary) : Pow();
    double Next(Func<double> f) { i++; if (i > 200) throw new FormatException(); return f(); }
    double Pow() { var v = Post(); return Cur == '^' ? Math.Pow(v, Next(Unary)) : v; }
    double Post() { var v = Atom(); while (Cur == '%') { i++; v /= 100; } return v; }
    double Atom()
    {
        if (Cur == '(') { var v = Next(Sum); if (Cur != ')') throw new FormatException(); i++; return v; }
        var a = i; while (char.IsDigit(Cur) || Cur == '.') i++;
        return double.Parse(s.AsSpan(a, i - a), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
    }
}
