using Windows.Media.Control;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;

namespace Notcha.Services;

/// <summary>Windows media sessiyasi: Spotify, brauzer va boshqa pleyerlar.</summary>
public static class MediaService
{
    static GlobalSystemMediaTransportControlsSessionManager? mgr;
    static Session? session;
    static Dispatcher ui = null!;
    static TimeSpan pos; static DateTimeOffset posAt; static int version;

    public static event Action? Changed;
    public static string Title { get; private set; } = "";
    public static string Artist { get; private set; } = "";
    public static bool Playing { get; private set; }
    public static BitmapSource? Art { get; private set; }
    public static TimeSpan Duration { get; private set; }
    public static bool Has => session != null && (Title.Length > 0 || Artist.Length > 0);
    public static TimeSpan Position
    {
        get
        {
            var p = Playing && posAt != default ? pos + (DateTimeOffset.Now - posAt) : pos;
            return p < TimeSpan.Zero ? TimeSpan.Zero : p > Duration ? Duration : p;
        }
    }

    public static async Task Start()
    {
        ui = Dispatcher.CurrentDispatcher;
        try
        {
            mgr = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            mgr.CurrentSessionChanged += (_, _) => ui.BeginInvoke(Attach);
            Attach();
        }
        catch (Exception e) { Log.Write(e); }
    }

    static void Attach()
    {
        if (session != null) { session.MediaPropertiesChanged -= OnProps; session.PlaybackInfoChanged -= OnPlay; session.TimelinePropertiesChanged -= OnTime; }
        session = mgr?.GetCurrentSession();
        if (session != null) { session.MediaPropertiesChanged += OnProps; session.PlaybackInfoChanged += OnPlay; session.TimelinePropertiesChanged += OnTime; }
        ReadPlay(); ReadTime(); _ = ReadProps();
    }
    static void OnProps(Session s, object e) => ui.BeginInvoke(() => _ = ReadProps());
    static void OnPlay(Session s, object e) => ui.BeginInvoke(() => { ReadPlay(); ReadTime(); Changed?.Invoke(); });
    static void OnTime(Session s, object e) => ui.BeginInvoke(() => { ReadTime(); Changed?.Invoke(); });

    static void ReadPlay()
    {
        try { Playing = session?.GetPlaybackInfo()?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing; }
        catch (Exception) { Playing = false; }
    }
    static void ReadTime()
    {
        try
        {
            var t = session?.GetTimelineProperties();
            Duration = t == null ? default : t.EndTime - t.StartTime; pos = t?.Position ?? default; posAt = t?.LastUpdatedTime ?? default;
            if (posAt.Year < 2000) posAt = DateTimeOffset.Now;
        }
        catch (Exception) { Duration = default; }
    }
    static async Task ReadProps()
    {
        var my = ++version;
        string title = "", artist = ""; BitmapSource? art = null;
        try
        {
            if (session != null && await session.TryGetMediaPropertiesAsync() is { } p)
            {
                title = p.Title ?? ""; artist = p.Artist ?? "";
                if (p.Thumbnail != null)
                {
                    using var s = await p.Thumbnail.OpenReadAsync();
                    using var ms = new MemoryStream(); await s.AsStreamForRead().CopyToAsync(ms);
                    if (ms.Length > 0) art = Images.Decode(ms.ToArray(), 240);
                }
            }
        }
        catch (Exception) { /* pleyer yopilayotgan bo'lishi mumkin */ }
        if (my != version) return;
        Title = title; Artist = artist; Art = art;
        Changed?.Invoke();
    }

    static async void Do(Func<Session, Task<bool>> f)
    {
        try { if (session != null) await f(session); } catch (Exception e) { Log.Write(e); }
    }
    public static void Toggle() => Do(s => s.TryTogglePlayPauseAsync().AsTask());
    public static void Next() => Do(s => s.TrySkipNextAsync().AsTask());
    public static void Prev() => Do(s => s.TrySkipPreviousAsync().AsTask());
    public static void Seek(double fraction)
    {
        var t = Duration * fraction; pos = t; posAt = DateTimeOffset.Now;
        Do(s => s.TryChangePlaybackPositionAsync(t.Ticks).AsTask());
    }
}
