using System.Text.Json;
using System.Text.Json.Nodes;

namespace Notcha.Core;

/// <summary>Barcha ma'lumotlar bitta JSON faylda; yozish kechiktirilgan va atomik.</summary>
public static class Store
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    static readonly DispatcherTimer Timer = new() { Interval = TimeSpan.FromMilliseconds(400) };

    public static string Dir { get; } = Environment.GetEnvironmentVariable("NOTCHA_DATA")
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Notcha");
    static string FilePath => Path.Combine(Dir, "notcha.json");

    public static StoreData Data { get; private set; } = new();
    public static Settings Settings => Data.Settings;

    static Store() => Timer.Tick += (_, _) => Flush();

    public static void Load()
    {
        Directory.CreateDirectory(Dir);
        if (!File.Exists(FilePath)) { ImportTepa(); Flush(); return; }
        try { Data = JsonSerializer.Deserialize<StoreData>(File.ReadAllText(FilePath), Json) ?? new(); }
        catch (Exception e) when (e is JsonException or NotSupportedException)
        {
            // Buzilgan fayl ustidan yozib yubormaslik uchun nusxasi qoladi
            File.Copy(FilePath, FilePath + ".bad", true);
        }
    }

    public static void Save() { Timer.Stop(); Timer.Start(); }

    public static void Flush()
    {
        Timer.Stop();
        try
        {
            File.WriteAllText(FilePath + ".tmp", JsonSerializer.Serialize(Data, Json));
            File.Move(FilePath + ".tmp", FilePath, true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Write(e); }
    }

    /// <summary>Birinchi ishga tushishda eski Tepa dasturidagi ma'lumotlar nusxalanadi (asl fayl o'zgarmaydi).</summary>
    static void ImportTepa()
    {
        var old = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Tepa", "tepa.json");
        if (!File.Exists(old)) return;
        try
        {
            if (JsonNode.Parse(File.ReadAllText(old)) is not JsonObject j) return;
            var d = new StoreData();
            if (j["settings"] is JsonObject s)
            {
                d.Settings = s.Deserialize<Settings>(Json) ?? new();
                d.Settings.Autostart = false;
            }
            d.Todos = [.. (j["todos"]?.AsArray() ?? []).Select(t => new TodoItem { Text = (string?)t?["text"] ?? "", Done = (bool?)t?["done"] ?? false })];
            if ((string?)j["notes"] is { Length: > 0 } n) d.Notes.Add(new Note { Text = n });
            d.Shelf = j["shelf"]?.Deserialize<List<string>>(Json) ?? [];
            d.Pins = [.. (j["pins"]?.Deserialize<List<string>>(Json) ?? []).Select(t => new PinnedClip { Text = t })];
            d.Shortcuts = j["shortcuts"]?.Deserialize<List<Shortcut>>(Json) ?? [];
            d.Zones = j["zones"]?.Deserialize<List<string>>(Json) ?? d.Zones;
            Data = d;
        }
        catch (Exception e) { Log.Write(e); }
    }
}

public static class Log
{
    public static void Write(Exception e)
    {
        try { File.AppendAllText(Path.Combine(Store.Dir, "notcha.log"), $"{DateTime.Now:s} {e}\n"); } catch (IOException) { }
    }
}
