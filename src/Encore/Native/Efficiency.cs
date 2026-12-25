using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Encore.Native;

internal static class Efficiency
{
    private const int PowerThrottling = 4;
    private const uint ExecutionSpeed = 1;

    public static bool Enable(SafeProcessHandle process)
    {
        var state = new State { Version = 1 };
        if (!GetProcessInformation(process, PowerThrottling, ref state, Marshal.SizeOf<State>()) || state.Control != 0)
            return false;
        state = new State { Version = 1, Control = ExecutionSpeed, Mask = ExecutionSpeed };
        return SetProcessInformation(process, PowerThrottling, ref state, Marshal.SizeOf<State>());
    }

    public static void Disable(SafeProcessHandle process)
    {
        var state = new State { Version = 1 };
        SetProcessInformation(process, PowerThrottling, ref state, Marshal.SizeOf<State>());
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct State
    {
        public uint Version;
        public uint Control;
        public uint Mask;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetProcessInformation(SafeProcessHandle process, int kind, ref State state, int size);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetProcessInformation(SafeProcessHandle process, int kind, ref State state, int size);
}
