using System.IO;

namespace Encore.Services;

public static class GameFixes
{
    private const string Layers = @"Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers";

    public static IEnumerable<Fix> Create(RegistryArea registry, IEnumerable<string> programs)
    {
        var names = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);
        foreach (var path in programs.Concat(GameLibrary.Known(registry).Select(game => game.Folder)).Distinct(StringComparer.OrdinalIgnoreCase).Where(File.Exists))
        {
            var name = GameLibrary.NameOf(path);
            for (var folder = Path.GetDirectoryName(path); !names.Add(name) && folder is { Length: > 3 }; folder = Path.GetDirectoryName(folder))
                name = $"{GameLibrary.NameOf(path)} in {Path.GetFileName(folder)}";
            var key = "game-" + Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(path.ToLowerInvariant())))[..10];
            yield return registry.Word(key + "-fullscreen", $"{name}: classic full screen", "Turns off full screen optimizations. Try it only if this game stutters or feels slow in full screen. Alt+Tab gets slower.", Layers, path, "DISABLEDXMAXIMIZEDWINDOWEDMODE") with { Extra = true, Group = Groups.Games, Gain = Gain.Low };
            yield return registry.Word(key + "-scaling", $"{name}: no Windows scaling", "Fixes a blurry or wrongly sized picture when Windows is set above 100%", Layers, path, "HIGHDPIAWARE") with { Extra = true, Group = Groups.Games };
            yield return registry.Graphics(key + "-card", $"{name}: use the fast graphics card", "Your PC has two. This makes sure the game runs on the stronger one.", path, "GpuPreference", "2") with
            {
                Extra = true,
                Group = Groups.Games,
                Gain = Gain.High,
                Applies = () => Hardware.Current.TwoCards
            };
        }
    }
}
