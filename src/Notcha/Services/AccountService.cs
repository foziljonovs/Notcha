using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace Notcha.Services;

/// <summary>Google orqali ixtiyoriy kirish. Dasturning boshqa hech bir qismi bunga bog'liq emas.</summary>
public static class AccountService
{
    sealed record Config(string? ClientId);
    sealed record Profile(string Name, string Email, string? Picture, bool News);
    sealed record Reply(string Token, Profile User);

    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(20) };
    static readonly string Base = Address(Environment.GetEnvironmentVariable("NOTCHA_API") ?? Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "Api")?.Value);
    static CancellationTokenSource? waiting;

    public static event Action? Changed;
    /// <summary>Server manzili berilmagan yig'ilmada kirish umuman ko'rinmaydi.</summary>
    public static bool Enabled => Base.Length > 0;
    public static Account? Current => Store.Data.Account;
    public static bool Busy => waiting != null;
    public static string Version { get; } = Assembly.GetExecutingAssembly().GetName().Version!.ToString(3);

    /// <summary>Kalit ochiq tarmoqda ketmasligi uchun faqat https (yoki shu kompyuter) qabul qilinadi.</summary>
    public static string Address(string? s) =>
        Uri.TryCreate(s, UriKind.Absolute, out var u) && (u.Scheme == "https" || u is { Scheme: "http", IsLoopback: true }) ? u.ToString().TrimEnd('/') : "";
    static string Url64(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    public static string Challenge(string verifier) => Url64(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));

    public static void Cancel() => waiting?.Cancel();

    /// <summary>Xato bo'lsa, foydalanuvchiga ko'rsatiladigan matnni qaytaradi; muvaffaqiyatda null.</summary>
    public static async Task<string?> SignIn()
    {
        if (!Enabled || Busy) return null;
        using var stop = waiting = new CancellationTokenSource(TimeSpan.FromMinutes(3)); Changed?.Invoke();
        try
        {
            var id = (await Http.GetFromJsonAsync<Config>(Base + "/auth/config", stop.Token))?.ClientId;
            if (string.IsNullOrEmpty(id)) return "Kirish hozircha ishlamayapti";
            using var web = Listen(out var redirect);
            string verifier = Url64(RandomNumberGenerator.GetBytes(32)), state = Url64(RandomNumberGenerator.GetBytes(16));
            if (!Sys.OpenUrl("https://accounts.google.com/o/oauth2/v2/auth?response_type=code&prompt=select_account&code_challenge_method=S256&scope=openid%20email%20profile" +
                $"&client_id={Uri.EscapeDataString(id)}&redirect_uri={Uri.EscapeDataString(redirect)}&state={state}&code_challenge={Challenge(verifier)}")) return "Brauzer ochilmadi";
            if (await Code(web, state, stop.Token) is not { } code) return "Kirish bekor qilindi";
            using var r = await Http.PostAsJsonAsync(Base + "/auth/google", new { code, verifier, redirect, version = Version }, stop.Token);
            if (!r.IsSuccessStatusCode || await r.Content.ReadFromJsonAsync<Reply>(stop.Token) is not { } x) return "Kirib bo‘lmadi, qayta urinib ko‘ring";
            Store.Data.Account = new() { Token = Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(x.Token), null, DataProtectionScope.CurrentUser)) }; Fill(x.User);
            return null;
        }
        catch (OperationCanceledException) { return "Kirish bekor qilindi"; }
        catch (Exception e) when (Web.IsNet(e) || e is HttpListenerException or SocketException or CryptographicException) { Log.Write(e); return "Serverga ulanib bo‘lmadi"; }
        finally { waiting = null; Changed?.Invoke(); }
    }

    static HttpListener Listen(out string url)
    {
        int port; using (var t = new TcpListener(IPAddress.Loopback, 0)) { t.Start(); port = ((IPEndPoint)t.LocalEndpoint).Port; }
        var l = new HttpListener(); l.Prefixes.Add(url = $"http://127.0.0.1:{port}/"); l.Start(); return l;
    }

    /// <summary>Brauzer qaytishini kutadi. state mos kelmagan so'rovlar (boshqa sahifalar) e'tiborsiz qoladi.</summary>
    public static async Task<string?> Code(HttpListener web, string state, CancellationToken stop)
    {
        while (true)
        {
            var c = await web.GetContextAsync().WaitAsync(stop); var q = c.Request.QueryString;
            var ours = c.Request.Url?.AbsolutePath == "/" && q["state"] == state; var code = ours ? q["code"] : null;
            c.Response.StatusCode = ours ? 200 : 404; c.Response.ContentType = "text/html; charset=utf-8";
            if (ours)
            {
                var html = Encoding.UTF8.GetBytes("<!DOCTYPE html><html lang=uz><meta charset=utf-8><title>Notcha</title><body style=\"font:20px 'Segoe UI',sans-serif;background:#0d1117;color:#f5f6f7;display:grid;place-items:center;height:90vh\"><p>"
                    + (code != null ? "Notcha’ga qaytishingiz mumkin. Bu oynani yoping." : "Kirish bekor qilindi. Bu oynani yoping."));
                try { await c.Response.OutputStream.WriteAsync(html, stop); } catch (HttpListenerException) { /* brauzer oynasi yopilgan */ }
            }
            try { c.Response.Close(); } catch (HttpListenerException) { }
            if (ours) return code;
        }
    }

    static void Fill(Profile p) { var a = Store.Data.Account!; a.Name = p.Name; a.Email = p.Email; a.News = p.News; Store.Save(); Changed?.Invoke(); }

    static async Task<HttpResponseMessage> Send(HttpMethod m, string path, object? body = null)
    {
        using var r = new HttpRequestMessage(m, Base + path);
        r.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(Current!.Token), null, DataProtectionScope.CurrentUser)));
        if (body != null) r.Content = JsonContent.Create(body, body.GetType());
        return await Http.SendAsync(r);
    }
    static void Forget() { Store.Data.Account = null; Store.Save(); Changed?.Invoke(); }

    /// <summary>Ishga tushganda: profil yangilanadi. Internet bo'lmasa, hech narsa o'zgarmaydi.</summary>
    public static async Task Seen()
    {
        if (!Enabled || Current == null) return;
        try
        {
            using var r = await Send(HttpMethod.Post, "/me/seen", new { version = Version });
            if (r.StatusCode == HttpStatusCode.Unauthorized) Forget();
            else if (r.IsSuccessStatusCode && Current != null && await r.Content.ReadFromJsonAsync<Profile>() is { } p) Fill(p);
        }
        catch (CryptographicException) { Forget(); }   // boshqa kompyuterdan ko'chirilgan fayl
        catch (Exception e) when (Web.IsNet(e)) { }
    }
    static async Task<bool> Try(HttpMethod m, string path, object? body = null)
    {
        try { using var r = await Send(m, path, body); return r.IsSuccessStatusCode || r.StatusCode == HttpStatusCode.Unauthorized; }
        catch (Exception e) when (Web.IsNet(e) || e is CryptographicException) { return false; }
    }
    public static async Task<bool> News(bool on)
    {
        if (Current is not { } a || !await Try(HttpMethod.Put, "/me/news", new { on })) return false;
        a.News = on; Store.Save(); return true;
    }
    public static async Task SignOut() { if (Current == null) return; await Try(HttpMethod.Post, "/auth/logout"); Forget(); }
    /// <summary>Serverdagi ma'lumot ham o'chadi. Server javob bermasa, hisob saqlanib qoladi.</summary>
    public static async Task<bool> Delete() { if (Current == null || !await Try(HttpMethod.Delete, "/me")) return false; Forget(); return true; }
}
