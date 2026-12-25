namespace Encore.Services;

public sealed record PickList(string Name, string Note, IReadOnlyList<string> Keys)
{
    public int Place(string key)
    {
        for (var i = 0; i < Keys.Count; i++)
        {
            var parts = Keys[i].Split('*');
            if (parts.Length == 1 ? key == Keys[i] : key.StartsWith(parts[0]) && key.EndsWith(parts[1]))
                return i;
        }
        return -1;
    }
}

public static class Picks
{
    public static PickList Playing { get; } = new("Best for games", "Picked for Fortnite and other shooters, the most useful first.",
    [
        "boost", "nvidia-power", "scheduling", "gamemode", "windowed", "recording", "turbo", "limit", "lanes", "nvidia-refresh", "nvidia-cache",
        "mouse", "usb", "windows-language", "windows-barbutton", "sticky", "filter", "toggle",
        "machine-uploads", "machine-updatespeed", "machine-card-*-InterruptModeration", "machine-card-*-EEE",
        "test-ready", "ping-regions", "ping-router", "ping-loss", "ping-epic", "test-mouse", "test-screens"
    ]);

    public static PickList Everyday { get; } = new("Best for everyday", "Picked for a quicker and calmer PC, the most useful first.",
    [
        "machine-chromesaver", "machine-bravesaver", "machine-edgesleep", "machine-chromeback", "machine-braveback", "machine-edgeback", "machine-edgestart",
        "machine-widgets", "machine-service-NahimicService", "machine-activehours", "machine-updatespeed", "machine-uploads", "windows-foldertype", "windows-websearch",
        "machine-trim", "drives", "suggestions", "windows-startads", "windows-tips", "windows-settingsads", "windows-finishsetup", "windows-endtask", "windows-adid", "machine-diagnostics",
        "repair-restore", "test-programs", "clean-windowstemp", "test-health", "test-space", "test-crashes"
    ]);

    public static IReadOnlyList<PickList> All { get; } = [Playing, Everyday];

    public static bool Advises(Fix fix) => fix.Safe && fix.Key != "mouse" && (fix.Suggested || All.Any(picks => picks.Place(fix.Key) >= 0));
}
