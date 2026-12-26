using NAudio.CoreAudioApi;

namespace Notcha.Services;

/// <summary>Asosiy ovoz va mikrofon. Qurilma almashsa, o'zi yangisiga ulanadi.</summary>
public static class VolumeService
{
    static readonly MMDeviceEnumerator Devices = new();
    static MMDevice? device; static string id = ""; static DateTime ownUntil;
    static Dispatcher ui = null!;

    /// <summary>true: ovoz Notcha'dan tashqarida o'zgardi.</summary>
    public static event Action<bool>? Changed;
    public static double Level { get; private set; }
    public static bool Muted { get; private set; }
    public static bool MicMuted { get; private set; }
    public static bool Available => device != null;

    public static void Start() { ui = Dispatcher.CurrentDispatcher; Refresh(); }

    public static void Refresh()
    {
        try
        {
            var d = Devices.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            if (d.ID != id)
            {
                if (device != null) device.AudioEndpointVolume.OnVolumeNotification -= OnNotify;
                device = d; id = d.ID;
                d.AudioEndpointVolume.OnVolumeNotification += OnNotify;
                Level = d.AudioEndpointVolume.MasterVolumeLevelScalar; Muted = d.AudioEndpointVolume.Mute;
                Changed?.Invoke(false);
            }
        }
        catch (Exception) { device = null; id = ""; }
        try { using var m = Devices.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Communications); MicMuted = m.AudioEndpointVolume.Mute; }
        catch (Exception) { MicMuted = false; }
    }

    static void OnNotify(AudioVolumeNotificationData d) => ui.BeginInvoke(() =>
    {
        if (Math.Abs(Level - d.MasterVolume) < .001 && Muted == d.Muted) return;
        Level = d.MasterVolume; Muted = d.Muted;
        Changed?.Invoke(DateTime.UtcNow > ownUntil);
    });

    public static void Set(double v)
    {
        if (device == null) return;
        ownUntil = DateTime.UtcNow.AddMilliseconds(400);
        try
        {
            device.AudioEndpointVolume.MasterVolumeLevelScalar = (float)Math.Clamp(v, 0, 1);
            if (v > 0 && Muted) device.AudioEndpointVolume.Mute = false;
        }
        catch (Exception) { Refresh(); }
    }
    public static void ToggleMute()
    {
        if (device == null) return;
        ownUntil = DateTime.UtcNow.AddMilliseconds(400);
        try { device.AudioEndpointVolume.Mute = !Muted; } catch (Exception) { Refresh(); }
    }
    /// <summary>Mikrofon topilmasa null qaytaradi.</summary>
    public static bool? ToggleMic()
    {
        try
        {
            using var m = Devices.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Communications);
            return MicMuted = m.AudioEndpointVolume.Mute = !m.AudioEndpointVolume.Mute;
        }
        catch (Exception) { return null; }
    }
}
