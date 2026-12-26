using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Notcha.Api;

public sealed record GoogleUser(string Sub, string Email, string Name, string Picture);

/// <summary>Brauzerdan kelgan bir martalik kodni Google'da foydalanuvchi ma'lumotiga almashtiradi.</summary>
public sealed class GoogleAuth(IHttpClientFactory http, IConfiguration cfg, ILogger<GoogleAuth> log)
{
    public string ClientId => cfg["Google:ClientId"] ?? "";

    public async Task<GoogleUser?> Exchange(string code, string verifier, string redirect, CancellationToken ct)
    {
        using var body = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["code"] = code, ["code_verifier"] = verifier, ["redirect_uri"] = redirect, ["grant_type"] = "authorization_code",
            ["client_id"] = ClientId, ["client_secret"] = cfg["Google:ClientSecret"] ?? ""
        });
        using var r = await http.CreateClient("google").PostAsync("https://oauth2.googleapis.com/token", body, ct);
        var text = await r.Content.ReadAsStringAsync(ct);
        // Xato javobida token bo'lmaydi, uni logga yozish xavfsiz
        if (!r.IsSuccessStatusCode) { log.LogWarning("Google kodni qabul qilmadi: {Status} {Body}", (int)r.StatusCode, text); return null; }
        try { return Read((string?)JsonNode.Parse(text)?["id_token"], ClientId, DateTimeOffset.UtcNow); }
        catch (Exception e) when (e is JsonException or FormatException or InvalidOperationException) { log.LogWarning("Google javobi tushunarsiz"); return null; }
    }

    /// <summary>
    /// id_token to'g'ridan-to'g'ri Google'dan TLS orqali olinadi, shuning uchun imzo qayta tekshirilmaydi (OpenID Connect Core, 3.1.3.7).
    /// Boshqa manbadan (masalan, mijozdan) kelgan tokenni bu yerga bermang.
    /// </summary>
    public static GoogleUser? Read(string? idToken, string clientId, DateTimeOffset now)
    {
        if (idToken?.Split('.') is not [_, var p, _]) return null;
        p = p.Replace('-', '+').Replace('_', '/'); p += new string('=', (4 - p.Length % 4) % 4);
        var j = JsonNode.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(p)))!;
        string S(string k) => (string?)j[k] ?? "";
        if (S("iss") is not ("https://accounts.google.com" or "accounts.google.com") || clientId.Length == 0 || S("aud") != clientId) return null;
        if (((long?)j["exp"] ?? 0) < now.ToUnixTimeSeconds() || (bool?)j["email_verified"] != true || S("sub").Length == 0 || S("email").Length == 0) return null;
        return new(S("sub"), S("email"), S("name") is { Length: > 0 } n ? n : S("email"), S("picture"));
    }
}
