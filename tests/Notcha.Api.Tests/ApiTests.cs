using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Notcha.Api.Tests;

public sealed class ApiTests : IDisposable
{
    const string Admin = "sinov-admin-kaliti-123";
    static readonly string Verifier = new('v', 43);
    readonly string dir = Directory.CreateTempSubdirectory("notcha-api").FullName;
    readonly WebApplicationFactory<Program> app;
    readonly FakeGoogle google = new();

    public ApiTests() => app = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
    {
        b.UseSetting("Db", Path.Combine(dir, "t.db")); b.UseSetting("Google:ClientId", "mijoz"); b.UseSetting("Google:ClientSecret", "maxfiy"); b.UseSetting("AdminKey", Admin);
        b.ConfigureServices(s => s.AddHttpClient("google").ConfigurePrimaryHttpMessageHandler(() => google));
    });
    public void Dispose() { app.Dispose(); Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); Directory.Delete(dir, true); }

    sealed class FakeGoogle : HttpMessageHandler
    {
        public Dictionary<string, object> Claims = new() { ["iss"] = "https://accounts.google.com", ["aud"] = "mijoz", ["exp"] = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds(), ["sub"] = "1", ["email"] = "ali@example.com", ["email_verified"] = true, ["name"] = "Ali" };
        public HttpStatusCode Status = HttpStatusCode.OK; public string Sent = "";
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage m, CancellationToken ct)
        {
            Sent = await m.Content!.ReadAsStringAsync(ct);
            var p = Convert.ToBase64String(JsonSerializer.SerializeToUtf8Bytes(Claims)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            return new(Status) { Content = new StringContent(JsonSerializer.Serialize(new { id_token = $"h.{p}.s" }), Encoding.UTF8, "application/json") };
        }
    }

    static Task<HttpResponseMessage> Post(HttpClient c, string redirect = "http://127.0.0.1:50123/", string version = "1.1.0") =>
        c.PostAsJsonAsync("/auth/google", new { code = "kod", verifier = Verifier, redirect, version });
    async Task<HttpClient> SignedIn()
    {
        var c = app.CreateClient(); var r = await Post(c); r.EnsureSuccessStatusCode();
        c.DefaultRequestHeaders.Authorization = new("Bearer", (string)(await r.Content.ReadFromJsonAsync<JsonNode>())!["token"]!); return c;
    }
    async Task<JsonArray> Users()
    {
        var c = app.CreateClient(); c.DefaultRequestHeaders.Add("X-Admin-Key", Admin); return (await c.GetFromJsonAsync<JsonNode>("/admin/users"))!.AsArray();
    }

    [Fact]
    public async Task Kirish_foydalanuvchini_saqlaydi_va_PKCE_yuboradi()
    {
        var c = await SignedIn();
        Assert.Equal("Ali", (string?)(await c.GetFromJsonAsync<JsonNode>("/me"))!["name"]);
        Assert.Contains("code_verifier=" + Verifier, google.Sent); Assert.Contains("client_secret=maxfiy", google.Sent);
        await SignedIn(); var u = Assert.Single(await Users()); Assert.Equal("1.1.0", (string?)u!["version"]);
    }

    [Theory]
    [InlineData("aud", "boshqa")]
    [InlineData("iss", "https://evil.example")]
    [InlineData("exp", 1000L)]
    [InlineData("email_verified", false)]
    public async Task Notogri_token_rad_etiladi(string claim, object value)
    {
        google.Claims[claim] = value;
        Assert.Equal(HttpStatusCode.Unauthorized, (await Post(app.CreateClient())).StatusCode); Assert.Empty(await Users());
    }

    [Fact]
    public async Task Google_rad_etsa_kirilmaydi()
    {
        google.Status = HttpStatusCode.BadRequest; Assert.Equal(HttpStatusCode.Unauthorized, (await Post(app.CreateClient())).StatusCode);
    }

    [Theory]
    [InlineData("https://evil.example/")]
    [InlineData("http://127.0.0.1:50123/x")]
    [InlineData("http://127.0.0.1:50123/\n")]
    public async Task Begona_qaytish_manzili_rad_etiladi(string redirect) => Assert.Equal(HttpStatusCode.BadRequest, (await Post(app.CreateClient(), redirect)).StatusCode);

    [Fact]
    public async Task Versiya_rozilik_va_chiqish()
    {
        var c = await SignedIn();
        await c.PostAsJsonAsync("/me/seen", new { version = "1.2.0" }); await c.PutAsJsonAsync("/me/news", new { on = true });
        var u = Assert.Single(await Users()); Assert.Equal("1.2.0", (string?)u!["version"]); Assert.True((bool)u["news"]!);
        await c.PostAsync("/auth/logout", null); Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/me")).StatusCode); Assert.Single(await Users());
    }

    [Fact]
    public async Task Hisob_ochirilsa_malumot_qolmaydi()
    {
        var c = await SignedIn(); var other = await SignedIn();
        Assert.Equal(HttpStatusCode.NoContent, (await c.DeleteAsync("/me")).StatusCode);
        Assert.Empty(await Users()); Assert.Equal(HttpStatusCode.Unauthorized, (await other.GetAsync("/me")).StatusCode);
    }

    [Fact]
    public async Task Kalitsiz_royxat_yopiq()
    {
        var c = app.CreateClient(); Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/admin/users")).StatusCode); Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/me")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/admin")).StatusCode);
    }

    [Fact]
    public async Task Serverda_http_https_ga_otadi()
    {
        using var prod = app.WithWebHostBuilder(b => b.UseSetting("environment", "Production"));
        var r = await prod.CreateClient(new() { BaseAddress = new("http://notcha.test"), AllowAutoRedirect = false }).GetAsync("/admin");
        Assert.Equal(HttpStatusCode.PermanentRedirect, r.StatusCode); Assert.Equal("https://notcha.test/admin", r.Headers.Location!.ToString());
        Assert.Equal(HttpStatusCode.OK, (await prod.CreateClient(new() { BaseAddress = new("https://notcha.test") }).GetAsync("/admin")).StatusCode);
    }

    // Google kirishni ommaga ochish uchun shu ikki sahifani talab qiladi
    [Theory]
    [InlineData("/", "/privacy")]
    [InlineData("/privacy", "Google")]
    public async Task Ochiq_sahifalar_bor(string path, string text) => Assert.Contains(text, await app.CreateClient().GetStringAsync(path));
}
