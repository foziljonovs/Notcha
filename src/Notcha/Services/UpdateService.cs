using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json.Nodes;

namespace Notcha.Services;

public sealed record UpdateInfo(Version Version, string Url, string Sha256, long Size);

#if STORE
/// <summary>Store nusxasini Microsoft Store yangilaydi, dastur o'zi hech narsa yuklamaydi.</summary>
public static class UpdateService
{
    public static event Action? Changed { add { } remove { } }
    public static UpdateInfo? Found => null;
    public static double? Progress => null;
    public static Task<bool> Check() => Task.FromResult(true);
    public static Task<bool> Install() => Task.FromResult(false);
}
#else
/// <summary>GitHub Releases'dagi yangi versiyani topadi, foydalanuvchi rozi bo'lsa yuklab o'rnatadi.</summary>
public static class UpdateService
{
    const string Repo = "foziljonovs/Notcha";
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(20) };
    static UpdateService() => Http.DefaultRequestHeaders.UserAgent.ParseAdd("Notcha/" + AccountService.Version);

    public static event Action? Changed;
    public static UpdateInfo? Found { get; private set; }
    /// <summary>Yuklanish ulushi (0–1); yuklanmayotgan bo'lsa null.</summary>
    public static double? Progress { get; private set; }

    /// <summary>Joriydan yangi versiya bo'lsa qaytaradi. SHA-256 si ko'rsatilmagan yoki begona manzildagi fayl olinmaydi.</summary>
    public static UpdateInfo? Parse(JsonNode? release, Version current)
    {
        if (release == null || !Version.TryParse(((string?)release["tag_name"])?.TrimStart('v', 'V'), out var v) || v <= current) return null;
        foreach (var a in release["assets"]?.AsArray() ?? [])
        {
            string name = (string?)a!["name"] ?? "", url = (string?)a["browser_download_url"] ?? "", sha = (string?)a["digest"] ?? "";
            if (!name.Contains("setup", StringComparison.OrdinalIgnoreCase) || !name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) continue;
            if (!url.StartsWith($"https://github.com/{Repo}/releases/download/", StringComparison.Ordinal) || !sha.StartsWith("sha256:") || sha.Length != 71) continue;
            return new(v, url, sha[7..], (long?)a["size"] ?? 0);
        }
        return null;
    }

    /// <summary>false: tekshirib bo'lmadi (internet yo'q).</summary>
    public static async Task<bool> Check()
    {
        if (Progress != null) return true;
        try
        {
            Found = Parse(JsonNode.Parse(await Http.GetStringAsync($"https://api.github.com/repos/{Repo}/releases/latest")), Version.Parse(AccountService.Version));
            Changed?.Invoke(); return true;
        }
        catch (Exception e) when (Web.IsNet(e)) { return false; }
    }

    /// <summary>Yuklab, tekshirib, o'rnatuvchini ishga tushiradi. true bo'lsa, dastur yopilishi kerak.</summary>
    public static async Task<bool> Install()
    {
        if (Found is not { } u || Progress != null) return false;
        Progress = 0; Changed?.Invoke();
        try
        {
            var dir = Directory.CreateTempSubdirectory("notcha-yangilash-").FullName; var file = Path.Combine(dir, $"Notcha-Setup-{u.Version}.exe");
            await using (var to = new FileStream(file, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
            {
                using var r = await Http.GetAsync(u.Url, HttpCompletionOption.ResponseHeadersRead); r.EnsureSuccessStatusCode();
                await using var from = await r.Content.ReadAsStreamAsync(); var buf = new byte[1 << 17]; long done = 0; var shown = 0;
                for (int n; (n = await from.ReadAsync(buf)) > 0;)
                {
                    await to.WriteAsync(buf.AsMemory(0, n)); done += n;
                    if (u.Size > 0 && (int)(done * 100 / u.Size) is var p && p != shown) { shown = p; Progress = Math.Min(1, p / 100.0); Changed?.Invoke(); }
                }
                to.Position = 0;
                if (!Convert.ToHexString(await SHA256.HashDataAsync(to)).Equals(u.Sha256, StringComparison.OrdinalIgnoreCase)) throw new IOException("Yuklangan fayl buzilgan");
            }
            Process.Start(new ProcessStartInfo(file, "/SILENT /SUPPRESSMSGBOXES /NORESTART") { UseShellExecute = true })?.Dispose();
            return true;
        }
        catch (Exception e) when (Web.IsNet(e) || e is UnauthorizedAccessException or System.ComponentModel.Win32Exception) { Log.Write(e); return false; }
        finally { Progress = null; Changed?.Invoke(); }
    }
}
#endif
