namespace Notcha.Services;

/// <summary>Taymer, pomodoro va sekundomer. Holat diskda, shuning uchun dastur qayta ochilganda ham davom etadi.</summary>
public static class TimerService
{
    static TimerState S => Store.Data.Timer;
    public static event Action? Changed;
    public static event Action<string>? Finished;

    public static string Mode => S.Mode;
    public static bool Stopwatch => S.Mode == "stopwatch";
    public static bool Rest => S.Rest;
    public static DateTime? End => S.End;
    public static bool Running => Stopwatch ? S.SwStart != null : S.End != null;
    public static double Value => Stopwatch ? S.SwBase + (S.SwStart is { } a ? (DateTime.Now - a).TotalSeconds : 0)
        : S.End is { } e ? Math.Max(0, (e - DateTime.Now).TotalSeconds) : S.Left;
    public static double Fraction => Stopwatch ? Value % 60 / 60 : S.Len > 0 ? Math.Clamp(Value / S.Len, 0, 1) : 0;
    public static string Text => Fmt.Span(Stopwatch ? Math.Floor(Value) : Math.Ceiling(Value));

    static void Notify() { Store.Save(); Changed?.Invoke(); }
    public static void Toggle() { if (Running) Pause(); else Start(); }
    public static void Start()
    {
        if (Stopwatch) S.SwStart = DateTime.Now;
        else { if (S.Left <= 0) S.Left = S.Len; S.End = DateTime.Now.AddSeconds(S.Left); }
        Notify();
    }
    public static void Pause()
    {
        if (Stopwatch) { S.SwBase = Value; S.SwStart = null; } else { S.Left = Value; S.End = null; }
        Notify();
    }
    public static void Reset() { S.End = S.SwStart = null; S.SwBase = 0; S.Left = S.Len; Notify(); }
    public static void SetMode(string m) { if (S.Mode == m) return; S.Mode = m; S.Rest = false; S.Len = 25 * 60; Reset(); }
    public static void StartMinutes(double m) { S.Mode = "timer"; S.Rest = false; S.Len = m * 60; Reset(); Start(); }
    public static void Adjust(int minutes)
    {
        var v = Math.Clamp(Value + minutes * 60, 60, 24 * 3600);
        if (S.End != null) { S.End = DateTime.Now.AddSeconds(v); S.Len = Math.Max(S.Len, v); } else S.Len = v;
        S.Left = v; Notify();
    }
    public static void Tick()
    {
        if (S.End is not { } e || DateTime.Now < e) return;
        var msg = "Vaqt tugadi";
        if (S.Mode == "pomodoro") { S.Rest = !S.Rest; S.Len = (S.Rest ? 5 : 25) * 60; msg = S.Rest ? "Dam olish vaqti" : "Ishga qaytamiz"; }
        Reset(); Finished?.Invoke(msg);
    }
}
