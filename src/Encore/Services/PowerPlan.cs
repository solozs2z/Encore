using System.IO;
using System.Runtime.InteropServices;
using Encore.Core;

namespace Encore.Services;

public static class PowerPlan
{
    private static readonly Guid Balanced = new("381b4222-f694-41f0-9685-ff5bb260df2e");
    private static readonly Guid Saver = new("a1841308-3541-4fab-bc81-f71556f20b4a");
    private static readonly Guid High = new("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");

    private static Guid? _previous;
    private static bool _tried;

    private static string JournalPath => Path.Combine(SettingsStore.Folder, "power.txt");

    public static Guid? Active
    {
        get
        {
            if (PowerGetActiveScheme(IntPtr.Zero, out var pointer) != 0)
                return null;
            var scheme = Marshal.PtrToStructure<Guid>(pointer);
            LocalFree(pointer);
            return scheme;
        }
    }

    public static IReadOnlyList<Guid> Used()
    {
        var plans = new List<Guid>();
        if (Active is { } active)
            plans.Add(active);
        if (!plans.Contains(High) && PowerFixes.Read(High, new("54533251-82be-4824-96c1-47b60b740d00"), new("bc5038f7-23e0-4960-96da-33abaf5935ec")) is not null)
            plans.Add(High);
        return plans;
    }

    public static bool Slow => Active is { } active && (active == Balanced || active == Saver);

    public static void Raise()
    {
        if (_tried || Hardware.Current.TwoChipX3D)
            return;
        _tried = true;
        if (Active is not { } active || active != Balanced && active != Saver)
            return;
        try
        {
            File.WriteAllText(JournalPath, active.ToString());
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return;
        }
        _previous = active;
        var high = High;
        if (PowerSetActiveScheme(IntPtr.Zero, ref high) != 0)
            Forget();
    }

    public static void Restore()
    {
        _tried = false;
        if (_previous is not { } previous)
            return;
        if (Active == High)
            PowerSetActiveScheme(IntPtr.Zero, ref previous);
        Forget();
    }

    public static void Recover()
    {
        try
        {
            if (File.Exists(JournalPath) && Guid.TryParse(File.ReadAllText(JournalPath), out var previous))
                _previous = previous;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return;
        }
        Restore();
    }

    private static void Forget()
    {
        _previous = null;
        try
        {
            File.Delete(JournalPath);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
        }
    }

    [DllImport("powrprof.dll")]
    private static extern uint PowerGetActiveScheme(IntPtr root, out IntPtr scheme);

    [DllImport("powrprof.dll")]
    private static extern uint PowerSetActiveScheme(IntPtr root, ref Guid scheme);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr memory);
}
