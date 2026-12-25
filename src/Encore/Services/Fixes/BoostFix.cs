using System.Text.Json;
using Encore.Core;

namespace Encore.Services;

public static class BoostFix
{
    public static Fix Create(FocusOptions focus) => new("boost", "Boost while you play", "Holds back busy apps and uses the High performance power plan, only while a game is open",
        () => focus is { Enabled: true, Apps.Count: > 0 } && (focus.HighPerformance || Hardware.Current.TwoChipX3D),
        () => JsonSerializer.Serialize(new Boost(focus.Enabled, focus.HighPerformance, focus.Apps)),
        () => TurnOnAsync(focus),
        old =>
        {
            if (JsonSerializer.Deserialize<Boost>(old) is { } was)
                (focus.Enabled, focus.HighPerformance, focus.Apps) = (was.Enabled, was.HighPerformance, was.Apps);
            return Task.FromResult<string?>(null);
        })
    {
        Gain = Gain.Medium
    };

    private static async Task<string?> TurnOnAsync(FocusOptions focus)
    {
        var busy = await Task.Run(() =>
        {
            var monitor = new UsageMonitor();
            monitor.Read();
            Thread.Sleep(1200);
            return monitor.Read().Apps.Where(app => app is { Kind: AppKind.App, Delicate: false } && (app.Processor >= 1 || app.Megabytes >= 1024)).Select(app => app.Name).ToList();
        });
        focus.Apps = focus.Apps.Union(busy).ToList();
        focus.HighPerformance = true;
        focus.Enabled = true;
        return null;
    }

    private sealed record Boost(bool Enabled, bool HighPerformance, List<string> Apps);
}
