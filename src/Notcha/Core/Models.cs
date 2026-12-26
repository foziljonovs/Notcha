using CommunityToolkit.Mvvm.ComponentModel;

namespace Notcha.Core;

public sealed record City(string Name, double Lat, double Lon);

public sealed class Settings
{
    public string Name { get; set; } = "";
    public City City { get; set; } = new("Toshkent", 41.2995, 69.2401);
    public string Position { get; set; } = "center";
    public string Pill { get; set; } = "full";
    public string Theme { get; set; } = "black";
    public string Monitor { get; set; } = "";
    public string Hotkey { get; set; } = "Ctrl+Alt+Space";
    public bool Hover { get; set; } = true;
    public bool Clips { get; set; } = true;
    public bool Hud { get; set; } = true;
    public bool Prayer { get; set; }
    public bool Autostart { get; set; }
    /// <summary>Google bilan kirish bir marta taklif qilingan.</summary>
    public bool SignInOffered { get; set; }
    /// <summary>Shu versiya haqida oxirgi marta qachon xabar berilgan.</summary>
    public DateTime UpdateNoticed { get; set; }
}

public sealed partial class TodoItem : ObservableObject
{
    [ObservableProperty] public partial string Text { get; set; } = "";
    [ObservableProperty] public partial bool Done { get; set; }
    [ObservableProperty] public partial DateTime? Due { get; set; }
    public bool Notified { get; set; }
}

public sealed partial class Note : ObservableObject
{
    [ObservableProperty] public partial string Text { get; set; } = "";
    public DateTime Edited { get; set; } = DateTime.Now;
}

public sealed class Shortcut
{
    public string Name { get; set; } = "";
    public string? Path { get; set; }
    public string? Url { get; set; }
}

/// <summary>Mahkamlangan bufer yozuvi: matn, rasm fayli yoki fayllar ro'yxati.</summary>
public sealed class PinnedClip
{
    public string? Text { get; set; }
    public string? Image { get; set; }
    public string[]? Files { get; set; }
}

public sealed class TimerState
{
    public string Mode { get; set; } = "timer";
    public double Len { get; set; } = 25 * 60;
    public double Left { get; set; } = 25 * 60;
    public DateTime? End { get; set; }
    public double SwBase { get; set; }
    public DateTime? SwStart { get; set; }
    public bool Rest { get; set; }
}

public sealed record Rate(string Code, string Name, double Value, double Diff);
public sealed class RatesCache { public DateTime At { get; set; } public string Date { get; set; } = ""; public List<Rate> List { get; set; } = []; }
public sealed record RatePoint(DateTime Date, double Value);

public sealed record HourForecast(DateTime Time, double Temp, int Code, bool Day);
public sealed record DayForecast(DateTime Date, double Min, double Max, int Code, int Rain);
public sealed class WeatherCache
{
    public DateTime At { get; set; }
    public string City { get; set; } = "";
    public double Temp { get; set; }
    public double Feels { get; set; }
    public double Wind { get; set; }
    public double Humidity { get; set; }
    public int Code { get; set; }
    public bool Day { get; set; }
    public int UtcOffset { get; set; }
    public List<HourForecast> Hours { get; set; } = [];
    public List<DayForecast> Days { get; set; } = [];
}

/// <summary>Kirgan foydalanuvchi. Token Windows hisobiga bog'lab shifrlangan.</summary>
public sealed class Account
{
    public string Token { get; set; } = "";
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public bool News { get; set; }
}

public sealed class StoreData
{
    public Account? Account { get; set; }
    public Settings Settings { get; set; } = new();
    public List<TodoItem> Todos { get; set; } = [];
    public List<Note> Notes { get; set; } = [];
    public List<string> Shelf { get; set; } = [];
    public List<PinnedClip> Pins { get; set; } = [];
    public List<Shortcut> Shortcuts { get; set; } = [];
    public List<string> Zones { get; set; } = ["Asia/Tashkent", "Europe/Moscow", "Europe/Istanbul", "Asia/Dubai", "Asia/Seoul", "America/New_York"];
    public TimerState Timer { get; set; } = new();
    public RatesCache? Rates { get; set; }
    public WeatherCache? Weather { get; set; }
}
