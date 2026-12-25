using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Encore.Native;

namespace Encore.Services;

public enum AppKind
{
    App,
    Game,
    System
}

public sealed record AppUsage(string Name, string Title, string? Path, AppKind Kind, bool HasWindow, double Processor, double Graphics, double Megabytes)
{
    public bool Delicate => FocusService.IsDelicate(Name);
}

public sealed record UsageSample(IReadOnlyList<AppUsage> Apps, double Processor, double? Graphics, double MemoryUsed, double MemoryTotal);

public sealed class UsageMonitor
{
    private const double Gigabyte = 1024d * 1024 * 1024;
    private const int Shown = 40;

    private readonly GpuMeter _gpu = new();
    private readonly Dictionary<string, (string Title, string? Path)> _known = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<int, ProcessEntry> _before = [];
    private long _time;

    private static readonly Dictionary<string, string> Plain = new(StringComparer.OrdinalIgnoreCase)
    {
        ["FortniteClient-Win64-Shipping"] = "Fortnite",
        ["dwm"] = "Windows desktop drawing",
        ["System"] = "Windows",
        ["svchost"] = "Windows services",
        ["MsMpEng"] = "Windows Defender",
        ["Registry"] = "Windows registry",
        ["Memory Compression"] = "Windows memory compression",
        ["csrss"] = "Windows sessions",
        ["audiodg"] = "Windows audio"
    };

    private static string WindowsFolder { get; } = Environment.GetFolderPath(Environment.SpecialFolder.Windows) + Path.DirectorySeparatorChar;

    public UsageSample Read()
    {
        var now = ProcessTable.Read();
        var time = Stopwatch.GetTimestamp();
        var available = _time == 0 ? 0 : Stopwatch.GetElapsedTime(_time, time).Ticks * Environment.ProcessorCount;
        var (graphics, card) = _gpu.ByProcess();
        var windows = Windowed();
        var idle = 0d;
        var apps = new List<AppUsage>();
        double Share(ProcessEntry entry) =>
            available > 0 && _before.TryGetValue(entry.Id, out var old) && old.Created == entry.Created ? Math.Max(0, 100d * (entry.Busy - old.Busy) / available) : 0;

        foreach (var group in now.Values.GroupBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase))
        {
            if (group.Key.Length == 0)
            {
                idle = group.Sum(Share);
                continue;
            }
            var processor = group.Sum(Share);
            var load = group.Sum(entry => graphics.GetValueOrDefault(entry.Id));
            var memory = group.Sum(entry => entry.Memory) / 1048576d;
            var windowed = group.Any(entry => windows.Contains((uint)entry.Id));
            if (!windowed && processor < 0.5 && load < 1 && memory < 150)
                continue;
            var (title, path) = Describe(group.Key, group.Select(entry => entry.Id));
            var kind = GameLibrary.IsKnown(group.Key) ? AppKind.Game
                : path is null || FocusService.IsProtected(group.Key) || path.StartsWith(WindowsFolder, StringComparison.OrdinalIgnoreCase) ? AppKind.System
                : AppKind.App;
            apps.Add(new AppUsage(group.Key, title, path, kind, windowed, processor, Math.Min(100, load), memory));
        }
        _before = now;
        _time = time;
        var status = new Win32.MemoryStatus { Length = (uint)Marshal.SizeOf<Win32.MemoryStatus>() };
        Win32.GlobalMemoryStatusEx(ref status);
        return new UsageSample(
            apps.OrderByDescending(app => app.Processor + app.Graphics + app.Megabytes / 200).Take(Shown).ToList(),
            available > 0 ? Math.Clamp(100 - idle, 0, 100) : 0,
            card,
            (status.TotalPhysical - status.AvailablePhysical) / Gigabyte,
            status.TotalPhysical / Gigabyte);
    }

    public static HashSet<uint> Windowed()
    {
        var found = new HashSet<uint>();
        Win32.EnumWindows((window, _) =>
        {
            if (Win32.IsWindowVisible(window) && Win32.GetWindowTextLength(window) > 0)
                found.Add(Win32.ProcessOf(window));
            return true;
        }, IntPtr.Zero);
        return found;
    }

    private (string Title, string? Path) Describe(string name, IEnumerable<int> ids)
    {
        if (_known.TryGetValue(name, out var known))
            return known;
        var path = ids.Select(ProcessTable.PathOf).FirstOrDefault(found => found is not null);
        var title = name;
        try
        {
            if (path is not null && FileVersionInfo.GetVersionInfo(path).FileDescription is { } label && !string.IsNullOrWhiteSpace(label))
                title = label.Trim();
        }
        catch (FileNotFoundException)
        {
        }
        return _known[name] = (Plain.GetValueOrDefault(name, title), path);
    }
}
