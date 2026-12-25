using System.IO;
using System.Runtime.InteropServices;
using Encore.Core;
using Encore.Native;

namespace Encore.Services;

public sealed record Finding(string Title, string Detail, string? Button = null, string? Link = null);

public static class PcCheck
{
    private const int ManyApps = 8;

    public static IReadOnlyList<Finding> Run(IntPtr window)
    {
        var findings = new List<Finding>();
        var laptop = GetSystemPowerStatus(out var power) && (power.Battery & 128) == 0;
        if (laptop && power.Plugged == 0)
            findings.Add(new Finding("Your PC is running on battery", "Plug it in. Laptops slow down a lot without the charger"));
        if (RefreshRate(window) is { } rate && rate.Current + 1 < rate.Best)
            findings.Add(new Finding($"Your screen runs at {rate.Current} Hz", $"It can do {rate.Best} Hz, which looks smoother", "Open", "ms-settings:display-advanced"));
        var (cap, sync) = NvidiaProfile.Limits();
        if (cap > 0)
            findings.Add(new Finding($"NVIDIA limits your FPS to {cap}", "Turn off Max Frame Rate for the game in the NVIDIA app"));
        if (sync)
            findings.Add(new Finding("NVIDIA forces V-Sync on", "It caps your FPS and adds input delay. Change it in the NVIDIA app"));
        var memory = new Win32.MemoryStatus { Length = (uint)Marshal.SizeOf<Win32.MemoryStatus>() };
        if (Win32.GlobalMemoryStatusEx(ref memory) && memory.AvailablePhysical < 4ul << 30)
            findings.Add(new Finding($"Only {memory.AvailablePhysical / (double)(1 << 30):0.0} GB of memory is free", "Closing browser tabs and launchers can stop stutters", "Open", "encore:Apps"));
        findings.AddRange(PartCheck.Run(laptop));
        var parts = Hardware.Current;
        if (parts.SlowMemory)
            findings.Add(new Finding($"Your memory runs at {parts.MemorySpeed} MT/s", "Turn on XMP or EXPO in your PC's BIOS. It's one of the biggest gains when the processor is the limit"));
        if (parts.Sticks == 1)
            findings.Add(new Finding("Your PC has one stick of memory", "A second matching stick can raise FPS a lot"));
        var drive = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)!);
        if (drive.AvailableFreeSpace < 15L << 30)
            findings.Add(new Finding($"Only {drive.AvailableFreeSpace / (double)(1 << 30):0} GB is free on {drive.Name[..2]}", "Windows slows down when its drive is nearly full. Clean up can free some space", "Open", "encore:Clean up"));
        if (StartupApps.Find(new RegistryArea()).Count(app => app.On) is >= ManyApps and var count)
            findings.Add(new Finding($"{count} apps start with Windows", "Fewer means a faster start and more free memory", "Open", "encore:Startup"));
        return findings;
    }

    public static int? Hertz(IntPtr window) => RefreshRate(window)?.Current;

    private static (int Current, int Best)? RefreshRate(IntPtr window)
    {
        var monitor = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (!GetMonitorInfo(MonitorFromWindow(window, 1), ref monitor))
            return null;
        var mode = new DisplayMode { Size = (ushort)Marshal.SizeOf<DisplayMode>() };
        if (!EnumDisplaySettings(monitor.Device, -1, ref mode) || mode.Frequency <= 1)
            return null;
        var (width, height, current) = (mode.Width, mode.Height, mode.Frequency);
        var best = current;
        for (var i = 0; EnumDisplaySettings(monitor.Device, i, ref mode); i++)
            if (mode.Width == width && mode.Height == height)
                best = Math.Max(best, mode.Frequency);
        return (current, best);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MonitorInfo
    {
        public int Size;
        public PixelRect Area;
        public PixelRect Work;
        public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Device;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DisplayMode
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Device;
        public ushort SpecVersion;
        public ushort DriverVersion;
        public ushort Size;
        public ushort DriverExtra;
        public uint Fields;
        public int X;
        public int Y;
        public uint Orientation;
        public uint FixedOutput;
        public short Color;
        public short Duplex;
        public short YResolution;
        public short TrueType;
        public short Collate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Form;
        public ushort LogPixels;
        public uint BitsPerPixel;
        public int Width;
        public int Height;
        public uint DisplayFlags;
        public int Frequency;
        public uint IcmMethod;
        public uint IcmIntent;
        public uint MediaType;
        public uint DitherType;
        public uint Reserved1;
        public uint Reserved2;
        public uint PanningWidth;
        public uint PanningHeight;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PowerStatus
    {
        public byte Plugged;
        public byte Battery;
        public byte Percent;
        public byte Saver;
        public int Left;
        public int Full;
    }

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemPowerStatus(out PowerStatus status);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr window, uint fallback);

    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

    [DllImport("user32.dll", EntryPoint = "EnumDisplaySettingsW", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplaySettings(string device, int index, ref DisplayMode mode);
}
