using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using Microsoft.Win32;

namespace Encore.Services;

public static class CleanTools
{
    private static readonly string Local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    private static readonly string Roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

    private static readonly string[] BrowserCaches = [@"Cache\Cache_Data", "Code Cache", "GPUCache"];

    public static IEnumerable<Tool> Create()
    {
        var areas = Cleaner.Areas.Select((area, index) => ("area" + index, area)).Concat(Caches(Local, Roaming, Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string));
        foreach (var (key, area) in areas)
            yield return new Tool("clean-" + key, area.Title, area.Hint, Groups.Clean)
            {
                Button = "Clear",
                Applies = () => area.Folders.Any(Directory.Exists),
                Run = () => Task.Run(() => Tell(Cleaner.Clean(area)))
            };
        yield return Make("bin", "Empty the Recycle Bin", "Deletes what's in it for good", "Empty", () => Task.FromResult(SHEmptyRecycleBin(IntPtr.Zero, null, 7) == 0 ? "The Recycle Bin is empty." : "It was already empty.")) with { Question = "This can't be undone. Click again to empty it." };
        yield return Make("clipboard", "Clear the clipboard", "Removes what you copied last, like a password", "Clear", () =>
        {
            Clipboard.Clear();
            return Task.FromResult("The clipboard is empty.");
        });
        yield return Make("recentfiles", "Clear recent files", "Clears the list in File Explorer. Your files stay.", "Clear", () =>
        {
            SHAddToRecentDocs(2, IntPtr.Zero);
            return Task.FromResult("The list is empty.");
        });
        yield return Make("runhistory", "Clear the Run history", "Forgets what you typed into Windows+R", "Clear", () => Forget("RunMRU"));
        yield return Make("pathhistory", "Clear typed folder paths", "Forgets what you typed into the File Explorer address bar", "Clear", () => Forget("TypedPaths"));
        yield return Make("windowstemp", "Windows temporary files", "Opens Windows' own Disk Clean-up, which can also remove old updates", "Open", () => Task.FromResult(Shell.Open("cleanmgr.exe")));
        yield return Make("components", "Old Windows update files", "Removes parts of updates that were replaced. It can take 10 minutes.", "Start", () => Task.FromResult(Shell.OpenAsAdministrator("dism /online /cleanup-image /startcomponentcleanup")));
        yield return Make("hibernation", "Remove the hibernation file", "Frees several GB. Hibernate and fast startup stop working until you turn it on again with powercfg /h on.", "Remove", () => Task.FromResult(Shell.OpenAsAdministrator("powercfg /h off"))) with
        {
            Safe = false,
            Question = "This turns hibernation off. Click again to go on.",
            Applies = () => File.Exists(Path.Combine(Path.GetPathRoot(Environment.SystemDirectory)!, "hiberfil.sys"))
        };
    }

    public static IEnumerable<(string Key, CleanArea Area)> Caches(string local, string roaming, string? steam)
    {
        IEnumerable<string> Browser(string folder)
        {
            var root = Path.Combine(local, folder, "User Data");
            return Directory.Exists(root)
                ? Directory.EnumerateDirectories(root).Where(profile => Path.GetFileName(profile) is "Default" || Path.GetFileName(profile).StartsWith("Profile ")).SelectMany(profile => BrowserCaches.Select(cache => Path.Combine(profile, cache)))
                : [];
        }

        (string, CleanArea) Cache(string key, string title, string hint, params IEnumerable<string> folders) => (key, new CleanArea(title, hint, false, folders.ToList(), "*", TimeSpan.Zero));

        const string sites = "Close it first. You stay signed in, and websites load a little slower once.";
        yield return Cache("chrome", "Chrome cache", sites, Browser(@"Google\Chrome"));
        yield return Cache("edge", "Edge cache", sites, Browser(@"Microsoft\Edge"));
        yield return Cache("brave", "Brave cache", sites, Browser(@"BraveSoftware\Brave-Browser"));
        yield return Cache("vivaldi", "Vivaldi cache", sites, Browser("Vivaldi"));
        yield return Cache("opera", "Opera cache", sites, BrowserCaches.SelectMany(cache => new[] { Path.Combine(local, "Opera Software", "Opera Stable", cache), Path.Combine(local, "Opera Software", "Opera GX Stable", cache) }));
        var firefox = Path.Combine(local, "Mozilla", "Firefox", "Profiles");
        yield return Cache("firefox", "Firefox cache", sites, Directory.Exists(firefox) ? Directory.EnumerateDirectories(firefox).Select(profile => Path.Combine(profile, "cache2")) : []);
        yield return Cache("discord", "Discord cache", "Close Discord first. Pictures and clips load again when you see them.", new[] { "discord", "discordptb", "discordcanary" }.SelectMany(name => BrowserCaches.Select(cache => Path.Combine(roaming, name, cache))));
        yield return Cache("spotify", "Spotify cache", "Close Spotify first. Songs you play load again. Downloads for offline use stay.", Path.Combine(local, "Spotify", "Data"));
        yield return Cache("epic", "Epic Games Launcher cache", "Close the launcher first. Fixes empty or broken store pages.", Directory.Exists(Path.Combine(local, "EpicGamesLauncher", "Saved")) ? Directory.EnumerateDirectories(Path.Combine(local, "EpicGamesLauncher", "Saved"), "webcache*") : []);
        yield return Cache("steamweb", "Steam store cache", "Close Steam first. Fixes empty or broken store pages.", BrowserCaches.Select(cache => Path.Combine(local, "Steam", "htmlcache", cache)).Concat(BrowserCaches.Select(cache => Path.Combine(local, "Steam", "htmlcache", "Default", cache))));
        yield return Cache("steamshaders", "Steam shader cache", "Can take many GB. Games stutter at first until it's rebuilt.", steam is null ? [] : [Path.Combine(steam.Replace('/', '\\'), "steamapps", "shadercache")]);
        yield return Cache("teams", "Teams cache", "Close Teams first. Fixes a slow or stuck Teams.", Path.Combine(local, "Packages", "MSTeams_8wekyb3d8bbwe", "LocalCache", "Microsoft", "MSTeams", "EBWebView", "Default", "Cache"));
        yield return Cache("code", "Visual Studio Code cache", "Close it first. Your settings and files stay.", BrowserCaches.Append("CachedData").Select(cache => Path.Combine(roaming, "Code", cache)));
        yield return ("thumbnails", new CleanArea("Picture previews", "Fixes wrong or missing previews. Windows makes them again.", false, [Path.Combine(local, "Microsoft", "Windows", "Explorer")], "thumbcache_*.db", TimeSpan.Zero));
        yield return ("errorreports", new CleanArea("Windows error reports", "Reports about crashes that wait to be sent", false, [Path.Combine(local, "Microsoft", "Windows", "WER")], "*", TimeSpan.Zero));
        yield return ("oldinternet", new CleanArea("Old internet cache", "Left by Internet Explorer and older apps", false, [Path.Combine(local, "Microsoft", "Windows", "INetCache")], "*", TimeSpan.Zero));
    }

    private static Tool Make(string key, string title, string detail, string button, Func<Task<string>> run) => new("clean-" + key, title, detail, Groups.Clean) { Button = button, Run = run };

    private static string Tell(CleanResult result)
    {
        var size = result.Bytes >= 1e9 ? $"{result.Bytes / 1e9:0.0} GB" : $"{result.Bytes / 1e6:0} MB";
        return result.Files == 0 && result.Skipped == 0 ? "It's already clean." : $"Freed {size}.{(result.Skipped > 0 ? $" {result.Skipped:N0} files are in use and stayed." : "")}";
    }

    private static Task<string> Forget(string list)
    {
        Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Explorer\" + list, false);
        return Task.FromResult("The history is empty.");
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHEmptyRecycleBin(IntPtr window, string? drive, uint flags);

    [DllImport("shell32.dll")]
    private static extern void SHAddToRecentDocs(uint kind, IntPtr item);
}
