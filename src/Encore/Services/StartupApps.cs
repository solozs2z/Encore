using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace Encore.Services;

public sealed record StartupApp(string Name, string Title, string? Path, bool On, bool CanChange, string List);

public static class StartupApps
{
    public const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public const string Approved = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";

    public static IReadOnlyList<StartupApp> Find(RegistryArea user, string? folder = null)
    {
        var apps = new List<StartupApp>();
        foreach (var name in user.Names(Run).Where(name => name.Length > 0))
            apps.Add(Describe(name, user.Get(Run, name) as string, IsOn(user.Get(Approved + "Run", name)), true, "Run"));
        foreach (var (path, list) in new[] { (Run, "Run"), (@"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run", "Run32") })
        {
            using var shared = Registry.LocalMachine.OpenSubKey(path);
            using var states = Registry.LocalMachine.OpenSubKey(Approved + list);
            foreach (var name in (shared?.GetValueNames() ?? []).Where(name => name.Length > 0))
                apps.Add(Describe(name, shared!.GetValue(name) as string, IsOn(states?.GetValue(name)), false, list));
        }
        folder ??= Environment.GetFolderPath(Environment.SpecialFolder.Startup);
        if (Directory.Exists(folder))
            foreach (var file in Directory.EnumerateFiles(folder).Where(file => !file.EndsWith(".ini", StringComparison.OrdinalIgnoreCase)))
                apps.Add(new StartupApp(Path.GetFileName(file), Path.GetFileNameWithoutExtension(file), file, IsOn(user.Get(Approved + "StartupFolder", Path.GetFileName(file))), true, "StartupFolder"));
        return apps.OrderByDescending(app => app.On).ThenBy(app => app.Title, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public static bool Set(RegistryArea user, StartupApp app, bool on)
    {
        if (!app.CanChange)
            return false;
        var state = new byte[12];
        state[0] = (byte)(on ? 2 : 3);
        if (!on)
            BitConverter.GetBytes(DateTime.UtcNow.ToFileTimeUtc()).CopyTo(state, 4);
        try
        {
            user.Set(Approved + app.List, app.Name, state, RegistryValueKind.Binary);
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    public static bool IsOn(object? state) => state is not byte[] { Length: > 0 } bytes || bytes[0] % 2 == 0;

    private static StartupApp Describe(string name, string? command, bool on, bool canChange, string list)
    {
        var path = PathOf(command);
        var title = path is null ? null : FileVersionInfo.GetVersionInfo(path).FileDescription?.Trim();
        return new StartupApp(name, string.IsNullOrEmpty(title) || title is "Update" or "Updater" ? name : title, path, on, canChange, list);
    }

    public static string? PathOf(string? command)
    {
        if (string.IsNullOrWhiteSpace(command))
            return null;
        command = Environment.ExpandEnvironmentVariables(command.Trim());
        var end = command.StartsWith('"') ? command.IndexOf('"', 1) : command.IndexOf(".exe", StringComparison.OrdinalIgnoreCase) + 4;
        if (end < 4)
            return null;
        var path = command[..end].Trim('"');
        return File.Exists(path) ? path : null;
    }
}
