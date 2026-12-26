using System.Net.NetworkInformation;
using System.Runtime.InteropServices;

namespace Notcha.Services;

public sealed record Stats(double Cpu, double MemUsed, double MemTotal, double DiskFree, double DiskTotal, double Down, double Up, int? Battery, bool Charging, TimeSpan Uptime);

public static class StatsService
{
    static long idle0, total0, rx0, tx0; static DateTime at;

    public static Stats Read()
    {
        Native.GetSystemTimes(out var idle, out var kernel, out var user);
        var total = kernel + user; double cpu = total0 == 0 || total == total0 ? 0 : 1 - (double)(idle - idle0) / (total - total0);
        idle0 = idle; total0 = total;
        var m = new Native.MEMORYSTATUSEX { Length = (uint)Marshal.SizeOf<Native.MEMORYSTATUSEX>() }; Native.GlobalMemoryStatusEx(ref m);
        double free = 0, size = 0;
        try { var d = new DriveInfo(Environment.GetEnvironmentVariable("SystemDrive") ?? "C:"); free = d.AvailableFreeSpace; size = d.TotalSize; } catch (IOException) { }

        long rx = 0, tx = 0;
        try
        {
            foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (n.OperationalStatus != OperationalStatus.Up || n.NetworkInterfaceType is not (NetworkInterfaceType.Ethernet or NetworkInterfaceType.Wireless80211) || n.GetIPProperties().GatewayAddresses.Count == 0) continue;
                var s = n.GetIPStatistics(); rx += s.BytesReceived; tx += s.BytesSent;
            }
        }
        catch (NetworkInformationException) { }
        var sec = (DateTime.UtcNow - at).TotalSeconds; var first = at == default || sec > 10;
        double down = first ? 0 : Math.Max(0, (rx - rx0) / sec), up = first ? 0 : Math.Max(0, (tx - tx0) / sec);
        rx0 = rx; tx0 = tx; at = DateTime.UtcNow;

        var (level, charging) = Battery();
        return new(Math.Clamp(cpu, 0, 1), m.Total - m.Avail, m.Total, free, size, down, up, level, charging, TimeSpan.FromMilliseconds(Environment.TickCount64));
    }
    public static (int? Level, bool Charging) Battery() =>
        Native.GetSystemPowerStatus(out var p) && (p.Flag & 128) == 0 && p.Percent <= 100 ? (p.Percent, p.AC == 1) : (null, true);
}
