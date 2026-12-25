using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace Encore.Services;

public static class MouseTest
{
    private const int InputMessage = 0xFF;
    private const uint EvenInBackground = 0x100;

    public static async Task<string> RunAsync()
    {
        var times = new List<long>(50000);
        using var window = new HwndSource(new HwndSourceParameters("EncoreMouseTest") { ParentWindow = new IntPtr(-3), WindowStyle = 0 });
        window.AddHook((IntPtr _, int message, IntPtr _, IntPtr _, ref bool _) =>
        {
            if (message == InputMessage)
                times.Add(Stopwatch.GetTimestamp());
            return IntPtr.Zero;
        });
        var device = new Device { Page = 1, Usage = 2, Flags = EvenInBackground, Window = window.Handle };
        if (!RegisterRawInputDevices(ref device, 1, (uint)Marshal.SizeOf<Device>()))
            return "Windows didn't allow the test.";
        await Task.Delay(5000);
        device.Flags = 1;
        device.Window = IntPtr.Zero;
        RegisterRawInputDevices(ref device, 1, (uint)Marshal.SizeOf<Device>());
        return Describe(times.Select(time => time * 1000d / Stopwatch.Frequency).ToList());
    }

    public static string Describe(IReadOnlyList<double> times)
    {
        if (times.Count < 200)
            return "Move your mouse the whole time, then try again.";
        var best = 0;
        for (int start = 0, end = 0; end < times.Count; end++)
        {
            while (times[end] - times[start] > 250)
                start++;
            best = Math.Max(best, end - start + 1);
        }
        var rate = best * 4;
        var usual = new[] { 125, 250, 500, 1000, 2000, 4000, 8000 }.MinBy(step => Math.Abs(step - rate));
        return $"Your mouse reports about {rate} times a second, so it's set to around {usual} Hz.{(usual < 1000 ? " If your mouse can do 1,000 Hz, set that in its own app." : "")}";
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Device
    {
        public ushort Page;
        public ushort Usage;
        public uint Flags;
        public IntPtr Window;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterRawInputDevices(ref Device devices, uint count, uint size);
}
