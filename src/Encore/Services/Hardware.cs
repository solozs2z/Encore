using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
using Vortice.DXGI;

namespace Encore.Services;

public enum CardMaker
{
    Other,
    Nvidia,
    Amd,
    Intel
}

public sealed record Hardware(string Processor, int Cores, int Threads, string Card, CardMaker Maker, double CardMemory, bool TwoCards, double Memory, int Sticks, int MemorySpeed, int MemoryLimit, int MemoryType, long CardId)
{
    private const int Ddr4 = 0x1A;
    private const int Ddr5 = 0x22;

    private static readonly Lazy<Hardware> Found = new(Read);

    public static Hardware Current => Found.Value;

    public bool TwoChipX3D { get; } = Regex.IsMatch(Processor, "79[05]0X3D|99[05]0X3D|HX3D");

    public bool MixedCores { get; } = Regex.IsMatch(Processor, @"Core Ultra|i[3579]-1[2-5]\d{2,3}");

    public bool WeakCard => Maker == CardMaker.Intel || CardMemory < 2.5;

    public bool SlowMemory => MemorySpeed > 0 && (MemoryLimit > MemorySpeed + 100 || MemoryType == Ddr4 && MemorySpeed <= 2666 || MemoryType == Ddr5 && MemorySpeed <= 4800);

    public IEnumerable<string> ProcessorTips(double? load)
    {
        if (load is < 93)
            yield return "This is what limits your FPS, or an FPS cap is.";
        yield return Cores >= 6
            ? "Has cores to spare, so games and a voice call fit side by side."
            : "Close browsers and launchers while you play. They fight with your game for its few cores.";
        if (SlowMemory)
            yield return $"Your memory runs at {MemorySpeed} MT/s. Turning on XMP or EXPO in the BIOS can raise FPS a lot.";
        else if (Processor.Contains("Ryzen", StringComparison.OrdinalIgnoreCase) && MemorySpeed > 0)
            yield return $"Ryzen likes fast memory, and yours runs at a good {MemorySpeed} MT/s.";
    }

    public IEnumerable<string> CardTips(double? load)
    {
        if (load is >= 93)
            yield return "This is what limits your FPS. Lower the 3D resolution, then Shadows and Effects.";
        else if (load is { } value)
            yield return $"Only {value:0}% busy while you play, so a lower 3D resolution won't add FPS.";
        if (WeakCard)
            yield return "A lower 3D resolution in the game helps this card the most.";
        else if (CardMemory >= 5.5)
            yield return $"With {CardMemory:0} GB, Textures can go up without losing much FPS.";
        if (Maker == CardMaker.Amd)
            yield return "In AMD Software, turn off Radeon Chill and Frame Rate Target Control. They cap your FPS.";
    }

    public static bool HasBattery { get; } = System.Windows.Forms.SystemInformation.PowerStatus.BatteryChargeStatus != System.Windows.Forms.BatteryChargeStatus.NoSystemBattery;

    public static bool AnyHardDrive { get; } = DriveInfo.GetDrives().Any(drive => drive.DriveType == DriveType.Fixed && OnHardDrive(drive.Name));

    public static bool OnHardDrive(string folder)
    {
        using var drive = CreateFile($@"\\.\{folder[..2]}", 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
        var query = new SeekQuery { Property = 7 };
        return !drive.IsInvalid
            && DeviceIoControl(drive, 0x2D1400, ref query, Marshal.SizeOf<SeekQuery>(), out var answer, Marshal.SizeOf<SeekAnswer>(), out _, IntPtr.Zero)
            && answer.HasPenalty != 0;
    }

    private static Hardware Read()
    {
        var name = Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString", null) as string ?? "Unknown processor";
        foreach (var extra in new[] { "(R)", "(TM)", " CPU", " Processor" })
            name = name.Replace(extra, "", StringComparison.OrdinalIgnoreCase);
        name = Regex.Replace(name, @"\s+(\d+-Core|with .*|@ .*)", "").Trim();
        var cards = Cards();
        var card = cards.OrderByDescending(found => found.Memory).FirstOrDefault(("Unknown graphics card", CardMaker.Other, 0d, 0L));
        var memory = new Native.Win32.MemoryStatus { Length = (uint)Marshal.SizeOf<Native.Win32.MemoryStatus>() };
        Native.Win32.GlobalMemoryStatusEx(ref memory);
        var sticks = ReadSticks();
        return new Hardware(name, CountCores(), Environment.ProcessorCount, card.Item1, card.Item2, card.Item3,
            cards.Select(found => found.Maker).Where(maker => maker != CardMaker.Other).Distinct().Count() > 1,
            Math.Round(memory.TotalPhysical / (double)(1 << 30)), sticks.Count,
            sticks.Count == 0 ? 0 : sticks.Min(stick => stick.Speed), sticks.Count == 0 ? 0 : sticks.Min(stick => stick.Limit), sticks.Count == 0 ? 0 : sticks[0].Type, card.Item4);
    }

    private static List<(string Name, CardMaker Maker, double Memory, long Id)> Cards()
    {
        var cards = new List<(string, CardMaker, double, long)>();
        using var factory = DXGI.CreateDXGIFactory1<IDXGIFactory1>();
        for (uint i = 0; factory.EnumAdapters1(i, out var adapter).Success; i++)
        {
            using (adapter)
            {
                var about = adapter.Description1;
                if (about.Flags.HasFlag(AdapterFlags.Software))
                    continue;
                var maker = (uint)about.VendorId switch
                {
                    0x10DE => CardMaker.Nvidia,
                    0x1002 => CardMaker.Amd,
                    0x8086 => CardMaker.Intel,
                    _ => CardMaker.Other
                };
                cards.Add((about.Description.Trim(), maker, (ulong)about.DedicatedVideoMemory / (double)(1 << 30), (long)about.Luid.HighPart << 32 | about.Luid.LowPart));
            }
        }
        return cards;
    }

    private static int CountCores()
    {
        const int size = 32;
        var length = 0;
        GetLogicalProcessorInformation(IntPtr.Zero, ref length);
        if (length == 0)
            return Environment.ProcessorCount;
        var buffer = Marshal.AllocHGlobal(length);
        try
        {
            if (!GetLogicalProcessorInformation(buffer, ref length))
                return Environment.ProcessorCount;
            return Enumerable.Range(0, length / size).Count(index => Marshal.ReadInt32(buffer, index * size + 8) == 0);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static List<(int Speed, int Limit, int Type)> ReadSticks()
    {
        const uint provider = 0x52534D42;
        var sticks = new List<(int, int, int)>();
        var table = new byte[GetSystemFirmwareTable(provider, 0, null, 0)];
        if (table.Length < 8 || GetSystemFirmwareTable(provider, 0, table, (uint)table.Length) != table.Length)
            return sticks;
        for (var at = 8; at + 4 <= table.Length;)
        {
            int length = table[at + 1];
            if (length < 4 || at + length > table.Length)
                break;
            if (table[at] == 17 && length >= 0x22 && BitConverter.ToUInt16(table, at + 0x0C) != 0)
                sticks.Add((BitConverter.ToUInt16(table, at + 0x20), BitConverter.ToUInt16(table, at + 0x15), table[at + 0x12]));
            at += length;
            while (at + 1 < table.Length && (table[at] != 0 || table[at + 1] != 0))
                at++;
            at += 2;
        }
        return sticks;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SeekQuery
    {
        public int Property;
        public int Kind;
        public int Extra;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SeekAnswer
    {
        public int Version;
        public int Size;
        public byte HasPenalty;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetLogicalProcessorInformation(IntPtr buffer, ref int length);

    [DllImport("kernel32.dll")]
    private static extern uint GetSystemFirmwareTable(uint provider, uint table, byte[]? buffer, uint size);

    [DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode)]
    private static extern SafeFileHandle CreateFile(string path, uint access, uint share, IntPtr security, uint mode, uint flags, IntPtr template);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeviceIoControl(SafeFileHandle device, uint code, ref SeekQuery query, int querySize, out SeekAnswer answer, int answerSize, out int written, IntPtr overlapped);
}
