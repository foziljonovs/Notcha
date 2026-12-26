using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Notcha.Api;

var b = WebApplication.CreateBuilder(args);
b.Services.AddSingleton<Db>().AddSingleton<GoogleAuth>();
b.Services.AddHttpClient("google", c => c.Timeout = TimeSpan.FromSeconds(15));
b.Services.Configure<ForwardedHeadersOptions>(o => o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);
// Admin kaliti va sessiyalar shifrlanmay ketmasin: http so'rovlar https'ga o'tkaziladi
b.Services.AddHttpsRedirection(o => { o.HttpsPort = 443; o.RedirectStatusCode = 308; });
b.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(c =>
    {
        // Kirish va admin kalitini tanlab topishga urinishlar qattiqroq cheklanadi
        var strict = c.Request.Path.StartsWithSegments("/auth") || c.Request.Path.StartsWithSegments("/admin");
        return RateLimitPartition.GetFixedWindowLimiter($"{strict}|{c.Connection.RemoteIpAddress}", _ => new() { PermitLimit = strict ? 30 : 120, Window = TimeSpan.FromMinutes(1) });
    });
});

var app = b.Build();
app.Services.GetRequiredService<Db>();
app.UseForwardedHeaders();
if (!app.Environment.IsDevelopment()) app.UseHsts().UseHttpsRedirection();
app.UseRateLimiter();
app.UseStaticFiles();

static string? Token(HttpContext c) => c.Request.Headers.Authorization.ToString() is var h && h.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? h[7..].Trim() : null;
static object Public(User u) => new { u.Name, u.Email, u.Picture, u.News };
static string Ver(string? v) => v is { Length: > 0 and <= 20 } && Rx.Version().IsMatch(v) ? v : "?";

app.MapGet("/", (IWebHostEnvironment e) => Results.File(Path.Combine(e.WebRootPath, "index.html"), "text/html; charset=utf-8"));
app.MapGet("/privacy", (IWebHostEnvironment e) => Results.File(Path.Combine(e.WebRootPath, "privacy.html"), "text/html; charset=utf-8"));
app.MapGet("/health", () => "ok");
app.MapGet("/auth/config", (GoogleAuth g) => g.ClientId.Length > 0 ? Results.Ok(new { g.ClientId }) : Results.StatusCode(503));

app.MapPost("/auth/google", async (SignInBody x, GoogleAuth g, Db db, CancellationToken ct) =>
{
    if (x.Code is not { Length: > 0 and < 2048 } || x.Verifier is not { Length: >= 43 and <= 128 } || x.Redirect is null || !Rx.Loopback().IsMatch(x.Redirect)) return Results.BadRequest();
    GoogleUser? who;
    try { who = await g.Exchange(x.Code, x.Verifier, x.Redirect, ct); }
    catch (Exception e) when (e is HttpRequestException || e is TaskCanceledException && !ct.IsCancellationRequested) { return Results.StatusCode(502); }
    if (who == null) return Results.Unauthorized();
    var (token, user) = db.SignIn(who, Ver(x.Version));
    return Results.Ok(new { Token = token, User = Public(user) });
});
app.MapPost("/auth/logout", (HttpContext c, Db db) => { if (Token(c) is { } t) db.SignOut(t); return Results.NoContent(); });

var me = app.MapGroup("/me").AddEndpointFilter(async (c, next) =>
{
    if (Token(c.HttpContext) is not { } t || c.HttpContext.RequestServices.GetRequiredService<Db>().Find(t) is not { } u) return Results.Unauthorized();
    c.HttpContext.Items["user"] = u; return await next(c);
});
static User Me(HttpContext c) => (User)c.Items["user"]!;
me.MapGet("", (HttpContext c) => Public(Me(c)));
me.MapPost("/seen", (HttpContext c, SeenBody x, Db db) => { db.Seen(Me(c).Id, Ver(x.Version)); return Public(Me(c)); });
me.MapPut("/news", (HttpContext c, NewsBody x, Db db) => { db.News(Me(c).Id, x.On); return Results.NoContent(); });
me.MapDelete("", (HttpContext c, Db db) => { db.Delete(Me(c).Id); return Results.NoContent(); });

app.MapGet("/admin", (IWebHostEnvironment e) => Results.File(Path.Combine(e.WebRootPath, "admin.html"), "text/html; charset=utf-8"));
app.MapGet("/admin/users", (HttpContext c, IConfiguration cfg, Db db) =>
{
    var key = cfg["AdminKey"] ?? ""; var got = c.Request.Headers["X-Admin-Key"].ToString();
    if (key.Length < 16 || !CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(key)), SHA256.HashData(Encoding.UTF8.GetBytes(got)))) return Results.Unauthorized();
    c.Response.Headers.CacheControl = "no-store"; return Results.Ok(db.All());
});

app.Run();

public sealed record SignInBody(string? Code, string? Verifier, string? Redirect, string? Version);
public sealed record SeenBody(string? Version);
public sealed record NewsBody(bool On);
static partial class Rx
{
    [GeneratedRegex(@"^http://127\.0\.0\.1:\d{4,5}/\z")] public static partial Regex Loopback();
    [GeneratedRegex(@"^\d+(\.\d+){1,3}\z")] public static partial Regex Version();
}
public partial class Program;
