using H.NotifyIcon;

namespace Notcha;

public partial class App : Application
{
    static Mutex? single; static EventWaitHandle? signal;
    TaskbarIcon? tray;
    public static NotchWindow Notch { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // Sinov nusxasi (boshqa ma'lumot papkasi bilan) asosiy nusxaga xalaqit bermasin
        var id = "Notcha." + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Store.Dir.ToLowerInvariant())))[..12];
        single = new Mutex(true, id, out var first);
        signal = new EventWaitHandle(false, EventResetMode.AutoReset, id + ".open");
        if (!first) { signal.Set(); Shutdown(); return; }

        DispatcherUnhandledException += (_, x) => { Log.Write(x.Exception); x.Handled = true; if (Notch is not { IsLoaded: true }) Shutdown(1); };
        AppDomain.CurrentDomain.UnhandledException += (_, x) => { if (x.ExceptionObject is Exception ex) Log.Write(ex); Store.Flush(); };
        TaskScheduler.UnobservedTaskException += (_, x) => { Log.Write(x.Exception); x.SetObserved(); };

        Store.Load();
        Theme.Apply(Store.Settings.Theme);
        Notch = new NotchWindow(); Notch.Show();
        BuildTray();
        ThreadPool.RegisterWaitForSingleObject(signal, (_, _) => Dispatcher.BeginInvoke(() => Notch.OpenPanel(true)), null, -1, false);
#if DEBUG
        if (e.Args is ["--shots", var dir]) _ = Shots.Run(Notch, dir);
#endif
    }

    void BuildTray()
    {
        var menu = new ContextMenu();
        void Add(string t, Action a) { var i = new MenuItem { Header = t }; i.Click += (_, _) => a(); menu.Items.Add(i); }
        Add("Ochish", () => Notch.OpenPanel(true));
        Add("Sozlamalar", () => { Notch.Go("settings"); Notch.OpenPanel(true); });
        menu.Items.Add(new Separator());
        Add("Chiqish", Quit);
        tray = new TaskbarIcon { IconSource = BitmapFrame.Create(new Uri("pack://application:,,,/Assets/notcha.ico")), ToolTipText = "Notcha", ContextMenu = menu, NoLeftClickDelay = true };
        tray.TrayLeftMouseUp += (_, _) => Notch.OpenPanel(true);
        tray.TrayBalloonTipClicked += (_, _) => { Notch.Go("settings"); Notch.OpenPanel(true); };
        tray.ForceCreate(false);
    }

    /// <summary>Windows bildirishnomasi: ekran oldida bo'lmagan odam keyin bildirishnomalar markazidan ko'radi. Bosilsa, sozlamalar ochiladi.</summary>
    public void Notify(string title, string text)
    {
        try { tray?.ShowNotification(title, text, sound: false); } catch (InvalidOperationException e) { Log.Write(e); }
    }

    public void Quit() { tray?.Dispose(); Store.Flush(); Shutdown(); }
    protected override void OnSessionEnding(SessionEndingCancelEventArgs e) { Store.Flush(); base.OnSessionEnding(e); }
}
