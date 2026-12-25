using System.Runtime.InteropServices;
using Encore.Native;

namespace Encore.Services;

public static class WindowsFixes
{
    private const string Recorder = @"Software\Microsoft\Windows\CurrentVersion\GameDVR";

    public static IEnumerable<Fix> Create(RegistryArea registry)
    {
        yield return registry.Number("gamemode", "Windows Game Mode", "Keeps Windows from installing updates and doing other work while you play", @"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1, true) with { Gain = Gain.Low };
        yield return registry.Number("recording", "No background recording", "Stops Windows from recording every game all the time", Recorder, "HistoricalCaptureEnabled", 0, true) with { Gain = Gain.Medium };
        yield return registry.Number("capture", "No Game Bar capture", "Turns off Windows' own recorder. Leave it on if you record with Win+Alt+R.", Recorder, "AppCaptureEnabled", 0, false) with { Gain = Gain.Low, Suggested = false };
        yield return registry.Graphics("windowed", "Faster windowed games", "Shows windowed and borderless games with less delay", "DirectXUserGlobalSettings", "SwapEffectUpgradeEnable", "1") with { Gain = Gain.Medium };
        yield return registry.Graphics("vrr", "Variable refresh in more games", "Lets G-SYNC and FreeSync screens match games that don't support it themselves", "DirectXUserGlobalSettings", "VRROptimizeEnable", "1") with { Gain = Gain.Low, Suggested = false };
        yield return registry.Number("transparency", "No see-through windows", "Windows spends a little less graphics power on its own menus. Helps weak cards the most.", @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 0, false, Announce) with
        {
            Gain = Gain.Low, Group = Groups.Look,
            Suggested = Hardware.Current.WeakCard
        };
        yield return registry.Number("suggestions", "No surprise apps", "Stops Windows from installing suggested apps in the background", @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SilentInstalledAppsEnabled", 0, false) with { Group = Groups.Background };
        yield return new Fix("scheduling", "Graphics card scheduling", "Lets the graphics card plan its own work, which DLSS frame generation needs. Turn it off again if games stutter.",
            () => CardScheduling.On,
            () => CardScheduling.Chosen?.ToString() ?? RegistryArea.Missing,
            () => Task.FromResult<string?>(null),
            _ => Task.FromResult<string?>(null))
        {
            Gain = Gain.Low, Safe = false, Group = Groups.Card, After = After.Restart,
            Applies = () => CardScheduling.Supported,
            Suggested = false,
            Order = "scheduling:2",
            UndoOrder = old => "scheduling:" + old
        };
    }

    private static void Announce() => Task.Run(() => SendMessageTimeout(0xFFFF, 0x1A, IntPtr.Zero, "ImmersiveColorSet", 2, 200, out _));

    [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW", CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessageTimeout(IntPtr window, uint message, IntPtr wide, string data, uint flags, uint time, out IntPtr result);
}
