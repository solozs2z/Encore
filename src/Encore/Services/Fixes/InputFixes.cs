using Encore.Native;

namespace Encore.Services;

public static class InputFixes
{
    private const int Shortcut = 4;

    public static IEnumerable<Fix> Create(IInputSettings input)
    {
        yield return Keys("sticky", "No Sticky Keys pop-up", "Pressing Shift five times no longer throws you out of a game", () => input.StickyKeys, flags => input.StickyKeys = flags);
        yield return Keys("filter", "No Filter Keys pop-up", "Holding Right Shift for eight seconds no longer changes how your keyboard works", () => input.FilterKeys, flags => input.FilterKeys = flags);
        yield return new Fix("mouse", "No mouse acceleration", "Your aim moves the same distance however fast you move the mouse. It feels different at first.",
            () => input.Mouse is [_, _, 0],
            () => string.Join(',', input.Mouse),
            () =>
            {
                input.Mouse = [0, 0, 0];
                return Task.FromResult<string?>(null);
            },
            old =>
            {
                if (input.Mouse is [0, 0, 0])
                    input.Mouse = old.Split(',').Select(int.Parse).ToArray();
                return Task.FromResult<string?>(null);
            })
        {
            Suggested = false,
            Group = Groups.Input,
            Gain = Gain.Medium
        };
        yield return Keys("toggle", "No Toggle Keys pop-up", "Holding Num Lock for five seconds no longer turns on key sounds", () => input.ToggleKeys, flags => input.ToggleKeys = flags) with { Extra = true };
        yield return Keys("mousekeys", "No Mouse Keys pop-up", "Alt, Shift and Num Lock together no longer turn your number pad into a mouse", () => input.MouseKeys, flags => input.MouseKeys = flags) with { Extra = true };
        yield return Flag("trails", "No mouse trails", "A pointer without a tail is easier to follow", 0x5E, 0x5D, 0, Gain.Low, now => now < 2);
        yield return Flag("snap", "Pointer doesn't jump to buttons", "Windows no longer moves your mouse when a window opens", 0x5F, 0x60, 0, Gain.Low);
        yield return Flag("sonar", "No circle around the pointer", "Pressing Ctrl no longer draws rings around the mouse", 0x101C, 0x101D, 0, Gain.Low);
        yield return Flag("vanish", "Pointer stays while typing", "Windows no longer hides the mouse when you press keys", 0x1020, 0x1021, 0, Gain.None);
        yield return Flag("pointershadow", "No pointer shadow", "Removes the soft shadow under the mouse", 0x101A, 0x101B, 0, Gain.None);
        yield return Flag("keydelay", "Shortest key repeat delay", "Held keys start repeating sooner in Windows and in menus", 0x16, 0x17, 0, Gain.Low);
        yield return Flag("keyspeed", "Fastest key repeat", "Held keys repeat as fast as Windows allows", 0x0A, 0x0B, 31, Gain.Low);
        yield return Flag("menudelay", "Menus open at once", "Removes the short wait before Windows menus open", 0x6A, 0x6B, 0, Gain.None);
        yield return Look("fades", "No window animations", "Windows and apps open at once instead of fading in", 0x1042, 0x1043, Gain.Low);
        yield return Look("menufade", "No menu fading", "Menus appear without a fade", 0x1012, 0x1013);
        yield return Look("menuslide", "No menu animation", "Menus appear without sliding", 0x1002, 0x1003);
        yield return Look("combo", "No drop-down animation", "Lists open at once", 0x1004, 0x1005);
        yield return Look("lists", "No smooth list scrolling", "Older Windows lists scroll at once", 0x1006, 0x1007);
        yield return Look("selection", "No fade after a click", "The menu item you picked disappears at once", 0x1014, 0x1015);
        yield return Look("tooltips", "No tooltip animation", "Small help labels show at once", 0x1016, 0x1017);
        yield return Look("shadows", "No window shadows", "A little less to draw on weak graphics", 0x1024, 0x1025, Gain.Low);
        yield return Flag("dragging", "Only show an outline when dragging", "Moving a window is lighter on weak PCs", 0x26, 0x25, 0, Gain.None) with { Group = Groups.Look };
        yield return Flag("arrange", "No window snapping", "Windows no longer resize when you drag them to the edge of the screen", 0x82, 0x83, 0, Gain.None) with { Group = Groups.Look };
        yield return Flag("saver", "No screen saver", "Nothing covers your screen while you watch or wait", 0x10, 0x11, 0, Gain.None) with { Group = Groups.Look };
        yield return Flag("beep", "No Windows beep", "Silences the warning beep", 0x01, 0x02, 0, Gain.None) with { Group = Groups.Look };
        yield return new Fix("minimize", "No minimize animation", "Alt+Tab and minimizing feel quicker",
            () => !input.Minimizing,
            () => "on",
            () =>
            {
                input.Minimizing = false;
                return Task.FromResult<string?>(null);
            },
            _ =>
            {
                input.Minimizing = true;
                return Task.FromResult<string?>(null);
            })
        {
            Extra = true,
            Group = Groups.Look,
            Gain = Gain.Low
        };

        Fix Look(string key, string title, string detail, uint get, uint set, Gain gain = Gain.None) => Flag(key, title, detail, get, set, 0, gain) with { Group = Groups.Look };

        Fix Flag(string key, string title, string detail, uint get, uint set, int wanted, Gain gain, Func<int, bool>? good = null) => new("windows-" + key, title, detail,
            () => good is null ? input[get, set] == wanted : good(input[get, set]),
            () => input[get, set].ToString(),
            () =>
            {
                input[get, set] = wanted;
                return Task.FromResult<string?>(null);
            },
            old =>
            {
                if (input[get, set] == wanted)
                    input[get, set] = int.Parse(old);
                return Task.FromResult<string?>(null);
            })
        {
            Extra = true,
            Group = Groups.Input,
            Gain = gain
        };
    }

    private static Fix Keys(string key, string title, string detail, Func<int> read, Action<int> write) => new(key, title, detail,
        () => (read() & Shortcut) == 0,
        () => (read() & Shortcut).ToString(),
        () =>
        {
            write(read() & ~Shortcut);
            return Task.FromResult<string?>(null);
        },
        old =>
        {
            write(read() | int.Parse(old));
            return Task.FromResult<string?>(null);
        })
    {
        Group = Groups.Input,
        Gain = Gain.Low
    };
}
