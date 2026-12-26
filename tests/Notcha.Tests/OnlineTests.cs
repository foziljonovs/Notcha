using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text.Json.Nodes;
using Notcha.Services;

namespace Notcha.Tests;

public class OnlineTests
{
    static readonly Version Now = new(1, 1, 0);
    const string Good = "https://github.com/foziljonovs/Notcha/releases/download/v1.2.0/Notcha-Setup-1.2.0.exe";
    static JsonNode Release(string tag, string url = Good, string? digest = null, string name = "Notcha-Setup-1.2.0.exe") => JsonNode.Parse(new JsonObject
    {
        ["tag_name"] = tag, ["assets"] = new JsonArray(new JsonObject { ["name"] = name, ["browser_download_url"] = url, ["digest"] = digest ?? "sha256:" + new string('a', 64), ["size"] = 5 })
    }.ToJsonString())!;

    [Fact]
    public void Yangi_versiya_topiladi()
    {
        var u = UpdateService.Parse(Release("v1.2.0"), Now)!; Assert.Equal(new Version(1, 2, 0), u.Version); Assert.Equal(new string('a', 64), u.Sha256);
        Assert.NotNull(UpdateService.Parse(Release("v1.10.0"), new(1, 9, 0)));
    }

    [Theory]
    [InlineData("v1.1.0")]
    [InlineData("v1.0.9")]
    [InlineData("beta")]
    public void Eski_yoki_tushunarsiz_versiya_olinmaydi(string tag) => Assert.Null(UpdateService.Parse(Release(tag), Now));

    [Fact]
    public void Shubhali_fayl_olinmaydi()
    {
        Assert.Null(UpdateService.Parse(Release("v1.2.0", "https://evil.example/Notcha-Setup.exe"), Now));
        Assert.Null(UpdateService.Parse(Release("v1.2.0", digest: ""), Now));
        Assert.Null(UpdateService.Parse(Release("v1.2.0", name: "source.zip"), Now));
    }

    [Theory]
    [InlineData("https://api.example.uz/", "https://api.example.uz")]
    [InlineData("http://localhost:5000", "http://localhost:5000")]
    [InlineData("http://api.example.uz", "")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Server_manzili_faqat_xavfsiz(string? s, string expected) => Assert.Equal(expected, AccountService.Address(s));

    // RFC 7636, B ilova
    [Fact]
    public void PKCE_standartga_mos() => Assert.Equal("E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM", AccountService.Challenge("dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk"));

    [Fact]
    public async Task Faqat_state_mos_kelgan_javob_qabul_qilinadi()
    {
        int port; using (var t = new TcpListener(IPAddress.Loopback, 0)) { t.Start(); port = ((IPEndPoint)t.LocalEndpoint).Port; }
        var url = $"http://127.0.0.1:{port}/"; using var web = new HttpListener(); web.Prefixes.Add(url); web.Start(); using var http = new HttpClient();
        var code = AccountService.Code(web, "togri", new CancellationTokenSource(10000).Token);
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync(url + "?state=begona&code=yomon")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync(url + "favicon.ico")).StatusCode);
        Assert.True((await http.GetAsync(url + "?state=togri&code=yaxshi")).IsSuccessStatusCode);
        Assert.Equal("yaxshi", await code);
    }
}
