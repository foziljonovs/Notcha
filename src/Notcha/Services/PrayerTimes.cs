namespace Notcha.Services;

public sealed record Prayer(string Name, string Icon, DateTime Time);

/// <summary>Namoz vaqtlari hisobi: bomdod va xufton 15°, asr hanafiy bo'yicha. Internet kerak emas.</summary>
public static class PrayerTimes
{
    static double Rad(double d) => d * Math.PI / 180;
    static double Deg(double r) => r * 180 / Math.PI;

    public static List<Prayer> For(DateTime date)
    {
        var c = Store.Settings.City;
        var offset = WeatherService.Current is { } w ? w.UtcOffset / 3600.0 : TimeZoneInfo.Local.GetUtcOffset(date).TotalHours;
        var days = (date.Date - new DateTime(2000, 1, 1, 12, 0, 0)).TotalDays + .5 - c.Lon / 360;
        double g = Rad((357.529 + .98560028 * days) % 360), q = (280.459 + .98564736 * days) % 360;
        double l = Rad(q + 1.915 * Math.Sin(g) + .02 * Math.Sin(2 * g)), e = Rad(23.439 - .00000036 * days);
        var dec = Math.Asin(Math.Sin(e) * Math.Sin(l));
        var ra = Deg(Math.Atan2(Math.Cos(e) * Math.Sin(l), Math.Cos(l))) / 15;
        var eqt = q / 15 - ra; eqt -= 24 * Math.Round(eqt / 24);
        double noon = 12 + offset - c.Lon / 15 - eqt, lat = Rad(c.Lat);

        double Arc(double altitude)
        {
            var x = (Math.Sin(Rad(altitude)) - Math.Sin(lat) * Math.Sin(dec)) / (Math.Cos(lat) * Math.Cos(dec));
            return Deg(Math.Acos(Math.Clamp(x, -1, 1))) / 15;
        }
        var asr = Deg(Math.Atan(1 / (2 + Math.Tan(Math.Abs(lat - dec)))));
        DateTime T(double h) => date.Date.AddMinutes(Math.Round(h * 60));
        return
        [
            new("Bomdod", "sunrise", T(noon - Arc(-15))), new("Quyosh", "sun", T(noon - Arc(-.833))), new("Peshin", "sun", T(noon + 1 / 12.0)),
            new("Asr", "cloud-sun", T(noon + Arc(asr))), new("Shom", "sunset", T(noon + Arc(-.833))), new("Xufton", "moon-star", T(noon + Arc(-15)))
        ];
    }

    public static DateTime Now => WeatherService.Current is { } w ? DateTime.UtcNow.AddSeconds(w.UtcOffset) : DateTime.Now;
    public static Prayer Next()
    {
        var n = Now;
        return For(n).Where(p => p.Name != "Quyosh").FirstOrDefault(p => p.Time > n) ?? For(n.AddDays(1))[0];
    }
}
