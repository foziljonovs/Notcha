namespace Notcha.Services;

/// <summary>Vazifa va namoz eslatmalari.</summary>
public static class ReminderService
{
    static string lastPrayer = "";
    public static event Action? TodosChanged;
    public static void NotifyTodos() { Store.Save(); TodosChanged?.Invoke(); }

    public static void Check(Action<Alert> show)
    {
        var now = DateTime.Now;
        foreach (var t in Store.Data.Todos)
        {
            if (t.Done || t.Notified || t.Due is not { } d || d > now) continue;
            t.Notified = true; Store.Save(); NotchWindow.Chime();
            show(new("bell-ring", t.Text, Fmt.Due(d), 60, null, true,
                new AlertAction("clock", "10 daqiqadan keyin", () => { t.Due = DateTime.Now.AddMinutes(10); t.Notified = false; NotifyTodos(); }),
                new AlertAction("check", "Bajarildi", () => { t.Done = true; NotifyTodos(); }, true)));
        }
        if (!Store.Settings.Prayer) return;
        var n = PrayerTimes.Now;
        var p = PrayerTimes.For(n).FirstOrDefault(x => x.Name != "Quyosh" && n >= x.Time && n - x.Time < TimeSpan.FromMinutes(1));
        if (p == null || lastPrayer == p.Name + p.Time.Date) return;
        lastPrayer = p.Name + p.Time.Date; NotchWindow.Chime();
        show(new(p.Icon, p.Name, p.Time.ToString("HH:mm"), 15, Important: true));
    }
}
