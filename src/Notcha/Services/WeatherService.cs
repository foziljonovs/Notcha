using System.Text.Json.Nodes;

namespace Notcha.Services;

public static class Web
{
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(12) };
    public static async Task<JsonNode> Json(string url) => JsonNode.Parse(await Http.GetStringAsync(url)) ?? throw new HttpRequestException("bo'sh javob");
    /// <summary>Tarmoq yoki javob formati bilan bog'liq kutiladigan xatolar.</summary>
    public static bool IsNet(Exception e) => e is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException or InvalidOperationException or FormatException or NullReferenceException or IOException;
}

public static class WeatherService
{
    public static WeatherCache? Current => Store.Data.Weather is { } w && w.City == Store.Settings.City.Name ? w : null;

    public static async Task<WeatherCache?> Get()
    {
        var c = Store.Settings.City;
        if (Current is { } w && DateTime.Now - w.At < TimeSpan.FromMinutes(30) && w.Days.Count > 0) return w;
        try
        {
            var j = await Web.Json(FormattableString.Invariant($"https://api.open-meteo.com/v1/forecast?latitude={c.Lat}&longitude={c.Lon}&current=temperature_2m,apparent_temperature,relative_humidity_2m,weather_code,wind_speed_10m,is_day&hourly=temperature_2m,weather_code,is_day&daily=temperature_2m_max,temperature_2m_min,weather_code,precipitation_probability_max&timezone=auto&forecast_days=7"));
            JsonNode n = j["current"]!, h = j["hourly"]!, d = j["daily"]!;
            var r = new WeatherCache
            {
                At = DateTime.Now, City = c.Name, Temp = (double)n["temperature_2m"]!, Feels = (double)n["apparent_temperature"]!, Humidity = (double)n["relative_humidity_2m"]!,
                Wind = (double)n["wind_speed_10m"]!, Code = (int)n["weather_code"]!, Day = (int)n["is_day"]! == 1, UtcOffset = (int)j["utc_offset_seconds"]!
            };
            for (var i = 0; i < d["time"]!.AsArray().Count; i++)
                r.Days.Add(new(DateTime.Parse((string)d["time"]![i]!), (double)d["temperature_2m_min"]![i]!, (double)d["temperature_2m_max"]![i]!, (int)d["weather_code"]![i]!, (int?)(double?)d["precipitation_probability_max"]![i] ?? 0));
            for (var i = 0; i < h["time"]!.AsArray().Count; i++)
                r.Hours.Add(new(DateTime.Parse((string)h["time"]![i]!), (double)h["temperature_2m"]![i]!, (int)h["weather_code"]![i]!, (int)h["is_day"]![i]! == 1));
            Store.Data.Weather = r; Store.Save();
        }
        catch (Exception e) when (Web.IsNet(e)) { }
        return Current;
    }

    public static async Task<List<(City City, string Sub)>> Find(string q)
    {
        var j = await Web.Json("https://geocoding-api.open-meteo.com/v1/search?count=4&name=" + Uri.EscapeDataString(q));
        return [.. (j["results"]?.AsArray() ?? []).Select(r => (new City((string)r!["name"]!, (double)r["latitude"]!, (double)r["longitude"]!), (string?)r["country"] ?? ""))];
    }

    public static (string Icon, string Text) Describe(int c, bool day) => c switch
    {
        0 => (day ? "sun" : "moon", "Ochiq"), <= 2 => (day ? "cloud-sun" : "cloud-moon", "Qisman bulutli"), 3 => ("cloud", "Bulutli"), <= 48 => ("cloud-fog", "Tuman"),
        <= 67 or (>= 80 and <= 82) => ("cloud-rain", "Yomg‘ir"), <= 86 => ("cloud-snow", "Qor"), _ => ("cloud-lightning", "Momaqaldiroq")
    };
}

public static class RatesService
{
    static readonly Dictionary<string, List<RatePoint>> Charts = [];

    public static async Task<RatesCache?> Get()
    {
        if (Store.Data.Rates is { } r && DateTime.Now - r.At < TimeSpan.FromHours(3)) return r;
        try
        {
            var a = (await Web.Json("https://cbu.uz/uz/arkhiv-kursov-valyut/json/")).AsArray();
            var l = a.Select(x => new Rate((string)x!["Ccy"]!, (string)x["CcyNm_UZ"]!, D(x["Rate"]) / D(x["Nominal"]), D(x["Diff"]))).Where(x => x.Value > 0).ToList();
            if (l.Count > 0) { Store.Data.Rates = new() { At = DateTime.Now, Date = (string)a[0]!["Date"]!, List = l }; Store.Save(); }
        }
        catch (Exception e) when (Web.IsNet(e)) { }
        return Store.Data.Rates;
    }
    static double D(JsonNode? n) => double.Parse((string)n!, System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Oxirgi 30 kunlik kurs (2 kun oralig'ida).</summary>
    public static async Task<List<RatePoint>> History(string code)
    {
        if (Charts.TryGetValue(code, out var c)) return c;
        using var gate = new SemaphoreSlim(5);
        var pts = await Task.WhenAll(Enumerable.Range(0, 16).Select(async i =>
        {
            var d = DateTime.Today.AddDays(-30 + i * 2);
            await gate.WaitAsync();
            try { var x = (await Web.Json($"https://cbu.uz/uz/arkhiv-kursov-valyut/json/{code}/{d:yyyy-MM-dd}/"))[0]!; return new RatePoint(d, D(x["Rate"]) / D(x["Nominal"])); }
            catch (Exception e) when (Web.IsNet(e) || e is ArgumentOutOfRangeException) { return null; }
            finally { gate.Release(); }
        }));
        var l = pts.OfType<RatePoint>().ToList();
        if (l.Count > 8) Charts[code] = l;
        return l;
    }
}
