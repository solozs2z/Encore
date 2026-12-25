using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Encore.Core;

namespace Encore.Services;

public static class Footprint
{
    public static OwnUsage Level { get; private set; }

    public static double DrawInterval => Level switch { OwnUsage.Full => 15, OwnUsage.Light => 32, _ => 49 };

    public static void Apply(OwnUsage level)
    {
        Level = level;
        using var own = Process.GetCurrentProcess();
        try
        {
            _ = D3DKMTSetProcessSchedulingPriorityClass(own.Handle, level switch { OwnUsage.Full => 2, OwnUsage.Light => 1, _ => 0 });
            own.PriorityClass = level == OwnUsage.Lightest ? ProcessPriorityClass.BelowNormal : ProcessPriorityClass.Normal;
        }
        catch (Win32Exception)
        {
        }
    }

    [DllImport("gdi32.dll")]
    private static extern int D3DKMTSetProcessSchedulingPriorityClass(IntPtr process, int priority);
}
