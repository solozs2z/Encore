using System.IO;

namespace Encore.Services;

public static class Browsers
{
    private static readonly Dictionary<string, string> Programs = new()
    {
        ["edge"] = @"Microsoft\Edge\Application\msedge.exe",
        ["chrome"] = @"Google\Chrome\Application\chrome.exe",
        ["brave"] = @"BraveSoftware\Brave-Browser\Application\brave.exe"
    };

    private static readonly Lazy<HashSet<string>> Installed = new(() => Programs
        .Where(program => new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.LocalApplicationData }
            .Any(place => File.Exists(Path.Combine(Environment.GetFolderPath(place), program.Value))))
        .Select(program => program.Key)
        .ToHashSet());

    public static bool Has(string name) => Installed.Value.Contains(name);
}
