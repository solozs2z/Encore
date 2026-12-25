using System.IO;
using System.Text.Json;
using Encore.Core;
using Encore.Native;

namespace Encore.Services;

public sealed record DriverSwitch(string Key, uint Setting, uint Value, string Title, string Hint, bool Suggested = false, bool AllGames = false, uint AtLeast = 0, bool Extra = false, Gain Gain = Gain.Low, bool Rtx = false, bool OneGame = false)
{
    public bool Matches(uint? now) => now == Value || AtLeast > 0 && now >= AtLeast;
}

public enum DriverResult
{
    Done,
    NeedsAdministrator,
    Failed
}

public static class NvidiaProfile
{
    private const string Program = "FortniteClient-Win64-Shipping.exe";
    private const uint FrameLimit = 0x10835002;
    private const uint VerticalSync = 0x00A879CF;
    private const uint VerticalSyncForced = 0x47814940;

    private static readonly Lock Gate = new();

    private static IReadOnlyDictionary<string, bool>? _seen;
    private static long _seenAt = long.MinValue / 2;

    public static IReadOnlyList<DriverSwitch> Switches { get; } =
    [
        new("power", 0x1057EB71, 1, "Fortnite: full speed graphics card", "Stops the card from slowing down in lighter moments, only in Fortnite", Extra: true, Gain: Gain.Medium, OneGame: true),
        new("all-power", 0x1057EB71, 1, "Full speed graphics card", "Stops the card from slowing down in lighter moments, which evens out your FPS. It stays warmer on the desktop too.", AllGames: true, Gain: Gain.Medium),
        new("textures", 0x00CE2691, 20, "Faster textures", "Slightly lower texture quality for a little more FPS when the graphics card is the limit", AllGames: true),
        new("latency", 0x007BA09E, 1, "Low latency", "Less input delay when the graphics card is the limit. Reflex does it better where a game has it.", AllGames: true),
        new("refresh", 0x0064B541, 1, "Highest refresh rate", "Full screen games always use the fastest refresh rate your screen has", true, true),
        new("sync", 0x00A879CF, 0x08416747, "V-Sync always off", "Removes the FPS cap and delay from V-Sync, but the picture can tear", AllGames: true, Gain: Gain.Medium),
        new("cache", 0x00AC8497, 0x4000, "Room for shaders", "Keeps up to 16 GB of ready-made shaders for all games, so they stutter less", true, true, 0x2800, Gain: Gain.Medium),
        new("samples", 0x00E73211, 1, "Fewer texture samples", "A small gain that you can only see on floors far away", AllGames: true, Extra: true),
        new("filter", 0x0084CD70, 1, "Simpler texture filter", "A small gain, with slightly blurrier surfaces at an angle", AllGames: true, Extra: true),
        new("shimmer", 0x0019BB68, 1, "Less texture shimmer", "Stops textures from flickering when you move. Not for more FPS.", AllGames: true, Extra: true, Gain: Gain.None),
        new("fxaa", 0x1034CB89, 0, "Never add FXAA", "Stops the driver from blurring edges, which costs a little FPS", AllGames: true, Extra: true),
        new("gl-sync", 0x206A6582, 0xF0000000, "V-Sync off in OpenGL games", "For games like Minecraft Java and older ones", AllGames: true, Extra: true, Gain: Gain.Medium),
        new("gl-threads", 0x20C1221E, 1, "OpenGL uses more cores", "Can help Minecraft Java and emulators a lot. Turn it off if one gets slower.", AllGames: true, Extra: true, Gain: Gain.Medium),
        new("gl-present", 0x20D690F8, 1, "Modern windows for OpenGL and Vulkan", "Smoother Alt+Tab and less delay in borderless games", AllGames: true, Extra: true),
        new("gl-textures", 0x20797D6C, 20, "Faster textures in OpenGL games", "Slightly lower texture quality for a little more FPS", AllGames: true, Extra: true),
        new("dlss", 0x10E41E01, 1, "Newest DLSS", "Games with DLSS use the newest version your driver has. It looks better, not faster.", AllGames: true, Extra: true, Gain: Gain.None, Rtx: true),
        new("dlss-rays", 0x10E41E02, 1, "Newest DLSS for ray tracing", "Cleaner ray tracing in games with Ray Reconstruction", AllGames: true, Extra: true, Gain: Gain.None, Rtx: true),
        new("dlss-frames", 0x10E41E03, 1, "Newest DLSS frame generation", "For RTX 40 cards and newer, in games that have it", AllGames: true, Extra: true, Gain: Gain.None, Rtx: true),
        new("dlss-preset", 0x10E41DF3, 0xFFFFFF, "Newest DLSS picture model", "Always picks the latest model. Turn on Newest DLSS too. Older RTX cards can lose a little FPS.", AllGames: true, Extra: true, Gain: Gain.None, Rtx: true),
        new("dlss-rays-preset", 0x10E41DF7, 0xFFFFFF, "Newest DLSS ray tracing model", "Works together with Newest DLSS for ray tracing", AllGames: true, Extra: true, Gain: Gain.None, Rtx: true),
        new("dlss-frames-preset", 0x10E41DF1, 0xFFFFFF, "Newest DLSS frame generation model", "Works together with Newest DLSS frame generation", AllGames: true, Extra: true, Gain: Gain.None, Rtx: true),
        new("ansel", 0x1075D972, 0, "No Ansel photo mode", "Games no longer load NVIDIA's photo tool when they start", AllGames: true, Extra: true),
        new("interleaved", 0x0098C1AC, 1, "Cheaper edge smoothing", "Games that use MSAA get smoother edges for the same FPS", AllGames: true, Extra: true),
        new("gl-frames", 0x208E55E3, 1, "Fewer waiting frames in OpenGL games", "Less input delay in games like Minecraft Java. Can cost a little FPS.", AllGames: true, Extra: true)
    ];

    private static string JournalPath => Path.Combine(SettingsStore.Folder, "nvidia.json");

    public static IReadOnlyDictionary<string, bool>? Read()
    {
        lock (Gate)
        {
            if (Environment.TickCount64 - _seenAt < 3000)
                return _seen;
            using var game = NvidiaSession.Open(Program);
            using var all = NvidiaSession.OpenGlobal();
            _seenAt = Environment.TickCount64;
            return _seen = game is null || all is null ? null : Switches.ToDictionary(item => item.Key, item => item.Matches((item.AllGames ? all : game).Read(item.Setting)?.Value));
        }
    }

    public static void Forget()
    {
        lock (Gate)
            _seenAt = long.MinValue / 2;
    }

    public static (int Cap, bool Sync) Limits()
    {
        lock (Gate)
        {
            using var session = NvidiaSession.Open(Program);
            if (session is null)
                return (0, false);
            return ((int)((session.Read(FrameLimit)?.Value ?? 0) & 0x3FF), session.Read(VerticalSync)?.Value == VerticalSyncForced);
        }
    }

    public static DriverResult Set(string key, bool on)
    {
        if (Switches.FirstOrDefault(item => item.Key == key) is not { } wanted)
            return DriverResult.Failed;
        lock (Gate)
        {
            using var session = wanted.AllGames ? NvidiaSession.OpenGlobal() : NvidiaSession.Open(Program);
            if (session is null)
                return DriverResult.Failed;
            _seenAt = long.MinValue / 2;
            var journal = LoadJournal();
            var result = Change(session, wanted, on, journal);
            if (result == 0)
                result = session.Save();
            if (result == 0)
                SaveJournal(journal);
            return result switch
            {
                0 => DriverResult.Done,
                NvidiaSession.NeedsAdministrator => DriverResult.NeedsAdministrator,
                _ => DriverResult.Failed
            };
        }
    }

    public static int Change(NvidiaSession session, DriverSwitch item, bool on, Dictionary<string, uint> journal)
    {
        if (!on)
        {
            var kept = journal.Remove(item.Key, out var before);
            if (session.Read(item.Setting) is { ChosenByUser: true } now && now.Value != item.Value)
                return 0;
            return kept ? session.Write(item.Setting, before) : session.Clear(item.Setting);
        }
        if (session.Read(item.Setting) is { ChosenByUser: true } old && old.Value != item.Value)
            journal[item.Key] = old.Value;
        return session.Write(item.Setting, item.Value);
    }

    private static Dictionary<string, uint> LoadJournal()
    {
        try
        {
            return File.Exists(JournalPath) ? JsonSerializer.Deserialize<Dictionary<string, uint>>(File.ReadAllText(JournalPath)) ?? [] : [];
        }
        catch (Exception error) when (error is IOException or JsonException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private static void SaveJournal(Dictionary<string, uint> journal)
    {
        try
        {
            File.WriteAllText(JournalPath, JsonSerializer.Serialize(journal));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
        }
    }
}
