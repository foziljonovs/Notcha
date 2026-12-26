using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;

namespace Notcha.Api;

public sealed record User(long Id, string Email, string Name, string Picture, bool News, string Version, DateTime Created, DateTime Seen);

/// <summary>Foydalanuvchilar va sessiyalar. Sessiya kalitining o'zi emas, faqat xeshi saqlanadi.</summary>
public sealed class Db
{
    static readonly TimeSpan SessionLife = TimeSpan.FromDays(365);
    readonly string cs;

    public Db(IConfiguration cfg)
    {
        cs = new SqliteConnectionStringBuilder { DataSource = cfg["Db"] is { Length: > 0 } p ? p : "notcha.db", ForeignKeys = true, DefaultTimeout = 10 }.ToString();
        Run("""
            PRAGMA journal_mode=WAL;
            CREATE TABLE IF NOT EXISTS users(id INTEGER PRIMARY KEY, sub TEXT NOT NULL UNIQUE, email TEXT NOT NULL, name TEXT NOT NULL, picture TEXT NOT NULL,
                news INTEGER NOT NULL DEFAULT 0, version TEXT NOT NULL, created TEXT NOT NULL, seen TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS sessions(hash TEXT PRIMARY KEY, user_id INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE, created TEXT NOT NULL);
            CREATE INDEX IF NOT EXISTS sessions_user ON sessions(user_id);
            """);
    }

    SqliteConnection Open() { var c = new SqliteConnection(cs); c.Open(); return c; }
    static SqliteCommand Cmd(SqliteConnection c, string sql, (string, object)[] args)
    {
        var x = c.CreateCommand(); x.CommandText = sql; foreach (var (n, v) in args) x.Parameters.AddWithValue(n, v); return x;
    }
    int Run(string sql, params (string, object)[] args) { using var c = Open(); using var x = Cmd(c, sql, args); return x.ExecuteNonQuery(); }
    List<User> Read(string sql, params (string, object)[] args)
    {
        using var c = Open(); using var x = Cmd(c, sql, args); using var r = x.ExecuteReader(); var l = new List<User>();
        while (r.Read()) l.Add(new(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetBoolean(4), r.GetString(5), r.GetDateTime(6), r.GetDateTime(7)));
        return l;
    }
    const string Cols = "u.id, u.email, u.name, u.picture, u.news, u.version, u.created, u.seen";
    static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public (string Token, User User) SignIn(GoogleUser g, string version)
    {
        var now = DateTime.UtcNow;
        var u = Read($"""
            INSERT INTO users AS u(sub, email, name, picture, version, created, seen) VALUES(@s, @e, @n, @p, @v, @t, @t)
            ON CONFLICT(sub) DO UPDATE SET email=@e, name=@n, picture=@p, version=@v, seen=@t
            RETURNING id, email, name, picture, news, version, created, seen
            """, ("@s", g.Sub), ("@e", g.Email), ("@n", g.Name), ("@p", g.Picture), ("@v", version), ("@t", now))[0];
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        Run("DELETE FROM sessions WHERE created < @old; INSERT INTO sessions VALUES(@h, @u, @t)", ("@old", now - SessionLife), ("@h", Hash(token)), ("@u", u.Id), ("@t", now));
        return (token, u);
    }
    public User? Find(string token) =>
        Read($"SELECT {Cols} FROM sessions s JOIN users u ON u.id = s.user_id WHERE s.hash = @h AND s.created >= @old", ("@h", Hash(token)), ("@old", DateTime.UtcNow - SessionLife)).FirstOrDefault();
    public void Seen(long id, string version) => Run("UPDATE users SET seen=@t, version=@v WHERE id=@i", ("@t", DateTime.UtcNow), ("@v", version), ("@i", id));
    public void News(long id, bool on) => Run("UPDATE users SET news=@n WHERE id=@i", ("@n", on), ("@i", id));
    public void SignOut(string token) => Run("DELETE FROM sessions WHERE hash=@h", ("@h", Hash(token)));
    public void Delete(long id) => Run("DELETE FROM users WHERE id=@i", ("@i", id));
    public List<User> All() => Read($"SELECT {Cols} FROM users u ORDER BY u.created DESC");
}
