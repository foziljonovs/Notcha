using System.Diagnostics;
using Microsoft.Win32;

namespace Notcha.Services;

/// <summary>Windows amallari.</summary>
public static class Sys
{
    const string Personalize = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public static bool Awake { get; private set; }

    public static bool Open(string target, string args = "")
    {
        try { Process.Start(new ProcessStartInfo(target, args) { UseShellExecute = true })?.Dispose(); return true; }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or FileNotFoundException or InvalidOperationException) { return false; }
    }
    public static bool OpenUrl(string url) => Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme is "http" or "https" && Open(url);
    public static void Reveal(string path) => Open("explorer.exe", $"/select,\"{path}\"");
    static string System32(string n) => Path.Combine(Environment.SystemDirectory, n);
    public static void Downloads() => Open(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"));
    public static void TaskManager() => Open(System32("Taskmgr.exe"));
    public static void Shutdown() => Open(System32("shutdown.exe"), "/s /t 0");
    public static void Restart() => Open(System32("shutdown.exe"), "/r /t 0");
    public static void Sleep() => Task.Run(() => Native.SetSuspendState(false, false, false));
    public static void Desktop()
    {
        if (Type.GetTypeFromProgID("Shell.Application") is { } t) { dynamic s = Activator.CreateInstance(t)!; s.ToggleDesktop(); }
    }
    public static void ToggleTheme()
    {
        using var k = Registry.CurrentUser.CreateSubKey(Personalize);
        var v = k.GetValue("AppsUseLightTheme") is 0 ? 1 : 0;
        k.SetValue("AppsUseLightTheme", v, RegistryValueKind.DWord); k.SetValue("SystemUsesLightTheme", v, RegistryValueKind.DWord);
        Task.Run(Native.BroadcastTheme);
    }
    /// <summary>Ekran va kompyuter uxlab qolmasin. UI oqimidan chaqiriladi, chunki holat oqimga bog'langan.</summary>
    public static bool ToggleAwake() { Awake = !Awake; Native.SetThreadExecutionState(Awake ? 0x80000003 : 0x80000000); return Awake; }

    public static void ApplyAutostart()
    {
        using var k = Registry.CurrentUser.CreateSubKey(RunKey);
        if (Store.Settings.Autostart) k.SetValue("Notcha", $"\"{Environment.ProcessPath}\""); else k.DeleteValue("Notcha", false);
    }
}
