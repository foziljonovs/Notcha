using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Notcha.Services;

public sealed partial class ClipItem : ObservableObject
{
    public string Key { get; init; } = "";
    public string? Text { get; init; }
    public string[]? Files { get; init; }
    public byte[]? Png { get; init; }
    public BitmapSource? Thumb { get; init; }
    public Brush? Swatch { get; init; }
    public string Icon { get; init; } = "copy";
    public string Title { get; init; } = "";
    public string? Tip { get; init; }
    public DateTime At { get; set; } = DateTime.Now;
    [ObservableProperty] public partial bool Pinned { get; set; }
}

/// <summary>Bufer tarixi. Mahkamlanmaganlari faqat xotirada turadi.</summary>
public static partial class ClipboardService
{
    const int Max = 80, MaxImages = 20;
    [GeneratedRegex(@"^https?://\S+$")] private static partial Regex Link();
    [GeneratedRegex(@"^#([0-9a-fA-F]{6}|[0-9a-fA-F]{3})$")] private static partial Regex Hex();
    [GeneratedRegex(@"\s+")] private static partial Regex Ws();

    public static ObservableCollection<ClipItem> Items { get; } = [];
    static string PinDir => Path.Combine(Store.Dir, "pins");

    public static void Start()
    {
        foreach (var p in Store.Data.Pins)
        {
            ClipItem? c = p.Text != null ? FromText(p.Text) : p.Files != null ? FromFiles(p.Files) : null;
            if (p.Image != null && File.Exists(Path.Combine(PinDir, p.Image))) c = FromPng(File.ReadAllBytes(Path.Combine(PinDir, p.Image)));
            if (c != null) { c.Pinned = true; Items.Add(c); }
        }
    }

    public static async void OnChanged()
    {
        if (!Store.Settings.Clips) return;
        for (var i = 0; i < 4; i++)
        {
            await Task.Delay(60 + i * 90);
            try { Read(); return; }
            catch (Exception e) when (e is COMException or ExternalException or OutOfMemoryException) { /* bufer boshqa dasturda band */ }
        }
    }

    static void Read()
    {
        if (Clipboard.GetDataObject() is not { } d) return;
        // Parol menejerlari maxfiy matnni shu belgilar bilan nusxalaydi
        if (d.GetDataPresent("ExcludeClipboardContentFromMonitorProcessing") || d.GetDataPresent("Clipboard Viewer Ignore")) return;
        if (d.GetDataPresent("CanIncludeInClipboardHistory") && d.GetData("CanIncludeInClipboardHistory") is MemoryStream m && m.ReadByte() == 0) return;

        if (d.GetDataPresent(DataFormats.FileDrop) && d.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } f) Add(FromFiles(f));
        else if (d.GetDataPresent(DataFormats.UnicodeText) && d.GetData(DataFormats.UnicodeText) is string t) { if (t.Length <= 200000 && !string.IsNullOrWhiteSpace(t)) Add(FromText(t)); }
        else if (Clipboard.ContainsImage() && Clipboard.GetImage() is { } img)
        {
            // Skrinshotlarda alfa bo'sh keladi, shuning uchun shaffoflikni tashlaymiz
            var opaque = new FormatConvertedBitmap(img, PixelFormats.Bgr24, null, 0); opaque.Freeze();
            _ = Task.Run(() => FromPng(Images.Png(opaque))).ContinueWith(x => { if (x.IsCompletedSuccessfully && x.Result != null) Add(x.Result); }, TaskScheduler.FromCurrentSynchronizationContext());
        }
    }

    static ClipItem FromText(string t)
    {
        var s = t.Trim();
        return new()
        {
            Key = "t" + t, Text = t, Icon = Link().IsMatch(s) ? "link" : "copy", Tip = s.Length > 600 ? s[..600] + "…" : s,
            Swatch = Hex().IsMatch(s) ? (Brush)new BrushConverter().ConvertFromString(s)! : null,
            Title = Ws().Replace(s.Length > 400 ? s[..400] : s, " ")
        };
    }
    static ClipItem FromFiles(string[] f) => new()
    {
        Key = "f" + string.Join('|', f), Files = f, Icon = f.Length > 1 ? "files" : "file", Tip = string.Join('\n', f.Take(12)),
        Title = Path.GetFileName(f[0].TrimEnd('\\')) + (f.Length > 1 ? $"  +{f.Length - 1}" : "")
    };
    static ClipItem? FromPng(byte[] png)
    {
        if (Images.Decode(png) is not { } full) return null;
        return new() { Key = "i" + Convert.ToHexString(SHA256.HashData(png)), Png = png, Icon = "image", Thumb = Images.Decode(png, Math.Min(full.PixelWidth, 220)), Title = $"{full.PixelWidth} × {full.PixelHeight}" };
    }

    static void Add(ClipItem c)
    {
        var old = Items.FirstOrDefault(x => x.Key == c.Key);
        if (old is { Pinned: true }) return;
        if (old != null) Items.Remove(old);
        Items.Insert(Items.Count(x => x.Pinned), c);
        while (Items.Count(x => !x.Pinned) > Max) Items.Remove(Items.Last(x => !x.Pinned));
        while (Items.Count(x => !x.Pinned && x.Png != null) > MaxImages) Items.Remove(Items.Last(x => !x.Pinned && x.Png != null));
    }

    public static bool Copy(ClipItem c)
    {
        var d = new DataObject();
        if (c.Text != null) d.SetText(c.Text);
        else if (c.Files != null) { var l = new StringCollection(); l.AddRange(c.Files); d.SetFileDropList(l); }
        else if (c.Png != null && Images.Decode(c.Png) is { } b) d.SetImage(b);
        return Put(d);
    }
    public static bool CopyText(string t) { var d = new DataObject(); d.SetText(t); return Put(d); }
    static bool Put(DataObject d)
    {
        try { Clipboard.SetDataObject(d, true); return true; }
        catch (ExternalException) { return false; }
    }

    public static void TogglePin(ClipItem c)
    {
        c.Pinned = !c.Pinned;
        Items.Remove(c); Items.Insert(c.Pinned ? 0 : Items.Count(x => x.Pinned), c);
        SavePins();
    }
    public static void Remove(ClipItem c) { Items.Remove(c); if (c.Pinned) SavePins(); }
    public static void Clear() { foreach (var c in Items.Where(x => !x.Pinned).ToList()) Items.Remove(c); }

    static void SavePins()
    {
        try
        {
            Directory.CreateDirectory(PinDir);
            Store.Data.Pins = [.. Items.Where(x => x.Pinned).Select(c =>
            {
                if (c.Png == null) return new PinnedClip { Text = c.Text, Files = c.Files };
                var name = c.Key[1..17] + ".png"; var path = Path.Combine(PinDir, name);
                if (!File.Exists(path)) File.WriteAllBytes(path, c.Png);
                return new PinnedClip { Image = name };
            })];
            var keep = Store.Data.Pins.Select(p => p.Image).ToHashSet();
            foreach (var f in Directory.GetFiles(PinDir, "*.png")) if (!keep.Contains(Path.GetFileName(f))) File.Delete(f);
        }
        catch (IOException e) { Log.Write(e); }
        Store.Save();
    }
}
