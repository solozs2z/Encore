using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using Encore.Native;
using Microsoft.Win32;

namespace Encore.Services;

public sealed record InstalledGame(string Name, string Folder);

public sealed record OpenGame(string Name, IntPtr Window, int ProcessId);

public static class GameLibrary
{
    private const string Recognized = @"System\GameConfigStore\Children";

    private const string FortniteProgram = "FortniteClient-Win64-Shipping";

    private static readonly string[] NotPrograms = ["RobloxStudioBeta", "Encore"];

    private static readonly Dictionary<string, string> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        ["FortniteClient-Win64-Shipping"] = "Fortnite",
        ["javaw"] = "Minecraft (Java)",
        ["java"] = "Minecraft (Java)",
        ["Minecraft.Windows"] = "Minecraft",
        ["RobloxPlayerBeta"] = "Roblox",
        ["RocketLeague"] = "Rocket League",
        ["VALORANT-Win64-Shipping"] = "VALORANT"
    };

    private static readonly HashSet<string> Always = new(StringComparer.OrdinalIgnoreCase) { "FortniteClient-Win64-Shipping", "Minecraft.Windows", "RobloxPlayerBeta", "RocketLeague", "VALORANT-Win64-Shipping", "cs2", "r5apex_dx12" };

    private static readonly string[] NotGames = ["Steamworks Common Redistributables", "Proton", "Steam Linux Runtime", "SteamVR", "Wallpaper Engine", "OBS Studio", "Blender", "Soundpad"];

    public static IReadOnlyList<InstalledGame> Find(string? steam = null, string? epic = null)
    {
        steam ??= Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
        epic ??= Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Epic", "EpicGamesLauncher", "Data", "Manifests");
        return Steam(steam).Concat(Epic(epic)).Concat(Listed(@"SOFTWARE\GOG.com\Games", "gameName", "path")).Concat(Listed(@"SOFTWARE\Ubisoft\Launcher\Installs", null, "InstallDir"))
            .Where(game => Directory.Exists(game.Folder) && !NotGames.Any(name => game.Name.StartsWith(name, StringComparison.OrdinalIgnoreCase)))
            .DistinctBy(game => game.Folder, StringComparer.OrdinalIgnoreCase)
            .OrderBy(game => game.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public static IReadOnlyList<InstalledGame> All(IEnumerable<string> added)
    {
        var found = Find().ToList();
        found.AddRange(added.Where(path => File.Exists(path) && !IsInside(path, found.Select(game => game.Folder).ToList())).Select(path => new InstalledGame(NameOf(path), path)));
        found.AddRange(Known(new RegistryArea()).Where(game => !IsInside(game.Folder, found.Select(other => other.Folder).ToList())).ToList());
        return found.OrderBy(game => game.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public static IEnumerable<InstalledGame> Known(RegistryArea registry) => registry.Folders(Recognized)
        .Select(key => registry.Get(Recognized + "\\" + key, "MatchedExeFullPath") as string)
        .OfType<string>()
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .Where(path => !NotPrograms.Contains(Path.GetFileNameWithoutExtension(path), StringComparer.OrdinalIgnoreCase) && !path.Contains("oculus", StringComparison.OrdinalIgnoreCase) && File.Exists(path))
        .Select(path => new InstalledGame(NameOf(path), path));

    public static bool IsKnown(string process) => Always.Contains(process);

    public static OpenGame? Open(IReadOnlyCollection<InstalledGame> games)
    {
        OpenGame? found = null;
        var largest = 0L;
        Win32.EnumWindows((window, _) =>
        {
            if (!Win32.IsWindowVisible(window) || Win32.IsIconic(window) && found is not null)
                return true;
            var id = (int)Win32.ProcessOf(window);
            var size = Win32.ClientBounds(window) is { } bounds ? (long)bounds.Width * bounds.Height : Win32.IsIconic(window) ? 1 : 0;
            if (size <= largest || ProcessTable.PathOf(id) is not { } path)
                return true;
            var name = games.FirstOrDefault(game => IsInside(path, [game.Folder]))?.Name ?? (IsKnown(Path.GetFileNameWithoutExtension(path)) ? NameOf(path) : null);
            if (name is null)
                return true;
            (found, largest) = (new OpenGame(name, window, id), size);
            return true;
        }, IntPtr.Zero);
        return found;
    }

    public static string NameOf(string path)
    {
        var file = Path.GetFileNameWithoutExtension(path);
        if (Names.TryGetValue(file, out var name))
            return name;
        var about = FileVersionInfo.GetVersionInfo(path);
        return new[] { about.ProductName, about.FileDescription }.FirstOrDefault(text => !string.IsNullOrWhiteSpace(text) && text.Length < 50)?.Trim() ?? file;
    }

    public static string TitleOf(OpenGame game)
    {
        if (ProcessTable.PathOf(game.ProcessId) is not { } path || !Path.GetFileNameWithoutExtension(path).Equals(FortniteProgram, StringComparison.OrdinalIgnoreCase))
            return game.Name;
        return IsRetrac(path) ? "Retrac" : "Fortnite";
    }

    public static bool IsRetrac(string path) => !File.Exists(Path.Combine(Path.GetDirectoryName(path) ?? "", FortniteProgram + "_EAC_EOS.exe"));

    public static bool IsInside(string path, IEnumerable<string> folders) =>
        folders.Any(folder => path.Equals(folder, StringComparison.OrdinalIgnoreCase) || path.StartsWith(folder.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase));

    private static IEnumerable<InstalledGame> Steam(string? steam)
    {
        if (steam is null || Read(Path.Combine(steam, "steamapps", "libraryfolders.vdf")) is not { } libraries)
            yield break;
        foreach (Match library in Pair("path").Matches(libraries))
        {
            var apps = Path.Combine(library.Groups[1].Value.Replace(@"\\", @"\"), "steamapps");
            if (!Directory.Exists(apps))
                continue;
            foreach (var file in Directory.EnumerateFiles(apps, "appmanifest_*.acf"))
                if (Read(file) is { } text && Pair("name").Match(text) is { Success: true } name && Pair("installdir").Match(text) is { Success: true } folder)
                    yield return new InstalledGame(name.Groups[1].Value.StartsWith("appid_") ? folder.Groups[1].Value : name.Groups[1].Value, Path.Combine(apps, "common", folder.Groups[1].Value));
        }
    }

    private static IEnumerable<InstalledGame> Epic(string folder)
    {
        if (!Directory.Exists(folder))
            yield break;
        foreach (var file in Directory.EnumerateFiles(folder, "*.item"))
        {
            InstalledGame? game = null;
            try
            {
                using var text = JsonDocument.Parse(Read(file) ?? "{}");
                if (text.RootElement.TryGetProperty("DisplayName", out var name) && text.RootElement.TryGetProperty("InstallLocation", out var place) && name.GetString() is { } title && place.GetString() is { Length: > 3 } path)
                    game = new InstalledGame(title, path.Replace('/', '\\'));
            }
            catch (JsonException)
            {
            }
            if (game is not null)
                yield return game;
        }
    }

    private static IEnumerable<InstalledGame> Listed(string place, string? nameValue, string folderValue)
    {
        using var root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32);
        using var list = root.OpenSubKey(place);
        foreach (var key in list?.GetSubKeyNames() ?? [])
        {
            using var entry = list!.OpenSubKey(key);
            if (entry?.GetValue(folderValue) is not string { Length: > 3 } found)
                continue;
            var folder = Path.TrimEndingDirectorySeparator(found.Replace('/', '\\'));
            yield return new InstalledGame(nameValue is null ? Path.GetFileName(folder) : entry.GetValue(nameValue) as string ?? Path.GetFileName(folder), folder);
        }
    }

    private static string? Read(string path)
    {
        try
        {
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static Regex Pair(string key) => new($"\"{key}\"\\s+\"([^\"]+)\"");
}
