using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows.Threading;
using Encore.Core;
using Encore.Native;

namespace Encore.Services;

public sealed class FocusService
{
    private static readonly HashSet<string> Protected = new(StringComparer.OrdinalIgnoreCase)
    {
        "explorer", "Encore", "ApplicationFrameHost", "TextInputHost",
        "ShellExperienceHost", "StartMenuExperienceHost", "SystemSettings", "dwm", "csrss", "winlogon", "Idle", "System", "nvcontainer", "powershell", "conhost"
    };

    private static readonly HashSet<string> Delicate = new(StringComparer.OrdinalIgnoreCase)
    {
        "Discord", "DiscordPTB", "DiscordCanary", "obs64", "obs32", "Streamlabs OBS", "TeamSpeak", "ts3client_win64", "Medal", "MedalEncoder"
    };

    private readonly FocusOptions _options;
    private readonly GameTracker _game;
    private readonly DispatcherTimer _timer = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(8) };
    private readonly Dictionary<int, Lowered> _lowered = [];

    public FocusService(FocusOptions options, GameTracker game)
    {
        _options = options;
        _game = game;
        RestoreJournal();
        PowerPlan.Recover();
        options.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(FocusOptions.Strong))
                RestoreApps();
            Apply();
            Changed?.Invoke();
        };
        game.Changed += () =>
        {
            Apply();
            Changed?.Invoke();
        };
        _timer.Tick += (_, _) => Apply();
        _timer.Start();
    }

    public event Action? Changed;

    public string? Boosted => _options.Enabled && _game.Open is { } open && !_options.SkippedGames.Contains(open.Name) ? open.Name : null;

    public int LoweredCount => _lowered.Count;

    private static string JournalPath => Path.Combine(SettingsStore.Folder, "focus.json");

    public static bool IsProtected(string name) => Protected.Contains(name) || GameLibrary.IsKnown(name);

    public static bool IsDelicate(string name) => Delicate.Contains(name);

    public static async Task<bool> CloseAsync(string name)
    {
        var ids = new HashSet<uint>();
        foreach (var process in Process.GetProcessesByName(name))
        {
            ids.Add((uint)process.Id);
            process.Dispose();
        }
        Win32.EnumWindows((window, _) =>
        {
            if (Win32.IsWindowVisible(window) && ids.Contains(Win32.ProcessOf(window)))
                Win32.PostMessage(window, Win32.WmClose, IntPtr.Zero, IntPtr.Zero);
            return true;
        }, IntPtr.Zero);
        for (var i = 0; i < 12; i++)
        {
            await Task.Delay(250);
            var left = Process.GetProcessesByName(name);
            foreach (var process in left)
                process.Dispose();
            if (left.Length == 0)
                return true;
        }
        return false;
    }

    public void Restore()
    {
        RestoreApps();
        PowerPlan.Restore();
    }

    private void RestoreApps()
    {
        foreach (var (id, entry) in _lowered)
            Restore(id, entry);
        _lowered.Clear();
        File.Delete(JournalPath);
    }

    private void Apply()
    {
        var before = _lowered.Count;
        var active = Boosted is not null;
        if (active && _options.HighPerformance)
            PowerPlan.Raise();
        else
            PowerPlan.Restore();
        if (!active || _options.Apps.Count == 0)
        {
            if (_lowered.Count > 0)
                RestoreApps();
        }
        else
        {
            var wanted = _options.Apps.Where(name => !IsProtected(name)).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var (id, entry) in _lowered.Where(pair => !wanted.Contains(pair.Value.Name)).ToList())
            {
                Restore(id, entry);
                _lowered.Remove(id);
            }
            foreach (var name in wanted)
                Lower(name);
            SaveJournal();
        }
        if (before != _lowered.Count)
            Changed?.Invoke();
    }

    private void Lower(string name)
    {
        var strong = _options.Strong && !Delicate.Contains(name);
        var target = strong ? ProcessPriorityClass.Idle : ProcessPriorityClass.BelowNormal;
        foreach (var process in Process.GetProcessesByName(name))
        {
            using (process)
            {
                try
                {
                    if (_lowered.ContainsKey(process.Id) || process.PriorityClass == target || process.PriorityClass == ProcessPriorityClass.Idle || process.Id == _game.Open?.ProcessId || ProcessTable.PathOf(process.Id) is { } path && GameLibrary.IsInside(path, _game.Games.Select(game => game.Folder)))
                        continue;
                    var entry = new Lowered(process.ProcessName, process.StartTime.Ticks, process.PriorityClass, strong && Efficiency.Enable(process.SafeHandle));
                    _lowered[process.Id] = entry;
                    process.PriorityClass = target;
                }
                catch (Exception error) when (error is Win32Exception or InvalidOperationException)
                {
                }
            }
        }
    }

    private static void Restore(int id, Lowered entry)
    {
        try
        {
            using var process = Process.GetProcessById(id);
            if (process.StartTime.Ticks != entry.Started)
                return;
            if (entry.Slowed)
                Efficiency.Disable(process.SafeHandle);
            process.PriorityClass = entry.Priority;
        }
        catch (Exception error) when (error is ArgumentException or Win32Exception or InvalidOperationException)
        {
        }
    }

    private void SaveJournal()
    {
        try
        {
            File.WriteAllText(JournalPath, JsonSerializer.Serialize(_lowered));
        }
        catch (IOException)
        {
        }
    }

    private static void RestoreJournal()
    {
        try
        {
            if (!File.Exists(JournalPath))
                return;
            foreach (var (id, entry) in JsonSerializer.Deserialize<Dictionary<int, Lowered>>(File.ReadAllText(JournalPath)) ?? [])
                Restore(id, entry);
            File.Delete(JournalPath);
        }
        catch (Exception error) when (error is IOException or JsonException)
        {
        }
    }

    private sealed record Lowered(string Name, long Started, ProcessPriorityClass Priority, bool Slowed = false);
}
