using System.IO;

namespace Encore.Services;

public sealed record GuideTip(string Title, string Detail);

public sealed record Guide(string Name, string Card, string Processor, IReadOnlyList<GuideTip> CardTips, IReadOnlyList<GuideTip> ProcessorTips, string DriverPage, string App, string AppPath)
{
    public string? InstalledApp
    {
        get
        {
            var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), AppPath);
            return File.Exists(path) ? path : null;
        }
    }
}

public static class Guides
{
    public static IReadOnlyDictionary<CardMaker, Guide> All { get; } = new Dictionary<CardMaker, Guide>
    {
        [CardMaker.Nvidia] = new("NVIDIA", "GeForce cards", "",
        [
            new("Turn on Reflex in games that have it", "It cuts input delay more than the driver's own Low Latency setting. Pick On + Boost if your processor is the limit."),
            new("Use DLSS before lowering everything else", "Quality at 1440p or 4K, and Balanced if you need more. At 1080p it can look soft."),
            new("Cap your FPS a little under your screen", "Only with G-SYNC. For a 144 Hz screen, 138 keeps the picture smooth without tearing."),
            new("Turn off Instant Replay and filters", "They're in the NVIDIA overlay and cost a few percent."),
            new("Check Resizable BAR", "RTX 30 cards and newer gain a little in many newer games. You turn it on in the BIOS."),
            new("Leave frame generation off in shooters", "The number goes up, but your aim feels slower. It suits story games.")
        ], [], "https://www.nvidia.com/en-us/drivers/", "NVIDIA App", @"NVIDIA Corporation\NVIDIA App\CEF\NVIDIA App.exe"),
        [CardMaker.Amd] = new("AMD", "Radeon cards", "Ryzen processors",
        [
            new("Turn on Radeon Anti-Lag", "Less input delay when the card is busy. You find it in the Gaming tab of AMD Software."),
            new("Turn off Radeon Chill", "It lowers your FPS when you stand still, to save power"),
            new("Turn off Frame Rate Target Control", "It caps your FPS in every game"),
            new("Set Texture Filtering Quality to Performance", "A small gain that's hard to see"),
            new("Turn off Enhanced Sync if games stutter", "It causes stutters and black screens for some people"),
            new("Use FSR before lowering everything else", "Quality or Balanced. It also works on NVIDIA and Intel cards."),
            new("Turn on Smart Access Memory", "Radeon RX 6000 and newer gain a lot in some games. You turn it on in the BIOS, as Resizable BAR.")
        ],
        [
            new("Turn on EXPO, XMP or DOCP", "Ryzen depends on fast memory more than any other processor. It's one switch in the BIOS."),
            new("Install the AMD chipset driver", "It helps Windows use the right cores. X3D processors with two chips really need it."),
            new("X3D with two chips: keep Game Mode on", "The 7900X3D, 7950X3D, 9900X3D and 9950X3D need it, together with the Balanced power plan. Encore leaves both alone on these."),
            new("Use two matching memory sticks", "One stick halves the speed. Put them in the second and fourth slot from the processor.")
        ], "https://www.amd.com/en/support/download/drivers.html", "AMD Software", @"AMD\CNext\CNext\RadeonSoftware.exe"),
        [CardMaker.Intel] = new("Intel", "Arc and built-in graphics", "Core processors",
        [
            new("Arc: turn on Resizable BAR", "Arc cards lose a lot of FPS without it. You turn it on in the BIOS."),
            new("Arc: keep the driver new", "Intel's updates still add a lot of FPS, mostly in older games"),
            new("Turn on Low Latency Mode", "It's in Intel Graphics Software and cuts input delay"),
            new("Use XeSS where a game has it", "Quality or Balanced looks good on Arc. On built-in graphics, FSR is often faster."),
            new("Built-in graphics: use two memory sticks", "They borrow your PC's memory, so a second stick can add a lot of FPS"),
            new("Built-in graphics: lower the 3D resolution", "It helps more than any other setting.")
        ],
        [
            new("13th and 14th gen: update your BIOS", "Early versions could damage the i5, i7 and i9 desktop models over time and make games crash. Newer ones fix the cause."),
            new("Turn on XMP", "It's one switch in the BIOS that runs your memory at the speed you paid for"),
            new("12th gen and newer: keep Game Mode on", "It helps Windows run games on the fast cores"),
            new("Try Application Optimization", "Intel's APO raises FPS in a short list of games on some newer desktop models"),
            new("Use Intel's default power settings", "Some motherboards push far more power. It makes heat and crashes, and hardly any FPS.")
        ], "https://www.intel.com/content/www/us/en/download-center/home.html", "Intel Graphics Software", @"Intel\Intel Graphics Software\IntelGraphicsSoftware.exe")
    };

    public static string? DriverPage(CardMaker maker) => All.GetValueOrDefault(maker)?.DriverPage;
}
