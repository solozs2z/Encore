using System.Runtime.InteropServices;

namespace Encore.Services;

internal sealed class GpuMeter
{
    private const uint FormatDouble = 0x200;
    private const ulong HeatReasons = 0x20 | 0x40;
    private const uint MoreData = 0x800007D2;

    private readonly IntPtr _query;
    private readonly IntPtr _counter;
    private readonly IntPtr _device;
    private readonly IntPtr _everything;
    private readonly IntPtr _engines;

    public GpuMeter()
    {
        if (PdhOpenQuery(null, IntPtr.Zero, out _query) == 0
            && PdhAddEnglishCounter(_query, @"\GPU Engine(*engtype_3D)\Utilization Percentage", IntPtr.Zero, out _counter) == 0)
            _ = PdhCollectQueryData(_query);
        if (PdhOpenQuery(null, IntPtr.Zero, out _everything) == 0
            && PdhAddEnglishCounter(_everything, @"\GPU Engine(*)\Utilization Percentage", IntPtr.Zero, out _engines) == 0)
            _ = PdhCollectQueryData(_everything);
        try
        {
            if (NvmlInit() == 0 && NvmlDeviceGetHandleByIndex(0, out var device) == 0)
                _device = device;
        }
        catch (Exception error) when (error is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
        }
    }

    public double? Usage()
    {
        if (_counter == IntPtr.Zero || PdhCollectQueryData(_query) != 0)
            return null;
        return Items(_counter) is { } items ? Math.Clamp(items.Sum(item => item.Value), 0, 100) : null;
    }

    public (IReadOnlyDictionary<int, double> Processes, double? Card) ByProcess()
    {
        var processes = new Dictionary<(int Id, string Kind), double>();
        var engines = new Dictionary<string, double>();
        if (_engines == IntPtr.Zero || PdhCollectQueryData(_everything) != 0 || Items(_engines) is not { } items)
            return (new Dictionary<int, double>(), null);
        foreach (var (name, value) in items)
        {
            var parts = name.Split('_');
            if (parts.Length < 3 || !int.TryParse(parts[1], out var id))
                continue;
            var kind = name[(name.LastIndexOf('_') + 1)..];
            processes[(id, kind)] = processes.GetValueOrDefault((id, kind)) + value;
            var engine = string.Join('_', parts.Skip(2));
            engines[engine] = engines.GetValueOrDefault(engine) + value;
        }
        return (processes.GroupBy(entry => entry.Key.Id).ToDictionary(group => group.Key, group => group.Max(entry => entry.Value)),
            engines.Count == 0 ? null : Math.Clamp(engines.Values.Max(), 0, 100));
    }

    private static List<(string Name, double Value)>? Items(IntPtr counter)
    {
        uint size = 0;
        if (PdhGetFormattedCounterArray(counter, FormatDouble, ref size, out _, IntPtr.Zero) != MoreData)
            return null;
        var buffer = Marshal.AllocHGlobal((int)size);
        try
        {
            if (PdhGetFormattedCounterArray(counter, FormatDouble, ref size, out var count, buffer) != 0)
                return null;
            var items = new List<(string, double)>();
            var stride = Marshal.SizeOf<CounterItem>();
            for (var i = 0; i < count; i++)
            {
                var item = Marshal.PtrToStructure<CounterItem>(buffer + i * stride);
                if (item.Status is 0 or 1)
                    items.Add((Marshal.PtrToStringUni(item.Name) ?? "", item.Value));
            }
            return items;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    public static (uint Now, uint Best)? Lanes() => Ask(device =>
        NvmlDeviceGetCurrPcieLinkWidth(device, out var now) == 0 && NvmlDeviceGetMaxPcieLinkWidth(device, out var best) == 0 && now > 0 ? (now, best) : ((uint, uint)?)null);

    public static bool Hot() => Ask(device => NvmlDeviceGetCurrentClocksThrottleReasons(device, out var reasons) == 0 ? (reasons & HeatReasons) != 0 : (bool?)null) ?? false;

    private static T? Ask<T>(Func<IntPtr, T?> question) where T : struct
    {
        try
        {
            return NvmlInit() == 0 && NvmlDeviceGetHandleByIndex(0, out var device) == 0 ? question(device) : null;
        }
        catch (Exception error) when (error is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            return null;
        }
    }

    public int? Temperature() =>
        _device != IntPtr.Zero && NvmlDeviceGetTemperature(_device, 0, out var degrees) == 0 ? (int)degrees : null;

    [StructLayout(LayoutKind.Sequential)]
    private struct CounterItem
    {
        public IntPtr Name;
        public uint Status;
        public double Value;
    }

    [DllImport("pdh.dll", EntryPoint = "PdhOpenQueryW", CharSet = CharSet.Unicode)]
    private static extern uint PdhOpenQuery(string? source, IntPtr user, out IntPtr query);

    [DllImport("pdh.dll", EntryPoint = "PdhAddEnglishCounterW", CharSet = CharSet.Unicode)]
    private static extern uint PdhAddEnglishCounter(IntPtr query, string path, IntPtr user, out IntPtr counter);

    [DllImport("pdh.dll")]
    private static extern uint PdhCollectQueryData(IntPtr query);

    [DllImport("pdh.dll", EntryPoint = "PdhGetFormattedCounterArrayW")]
    private static extern uint PdhGetFormattedCounterArray(IntPtr counter, uint format, ref uint size, out uint count, IntPtr buffer);

    [DllImport("nvml.dll", EntryPoint = "nvmlInit_v2")]
    private static extern int NvmlInit();

    [DllImport("nvml.dll", EntryPoint = "nvmlDeviceGetHandleByIndex_v2")]
    private static extern int NvmlDeviceGetHandleByIndex(uint index, out IntPtr device);

    [DllImport("nvml.dll", EntryPoint = "nvmlDeviceGetCurrPcieLinkWidth")]
    private static extern int NvmlDeviceGetCurrPcieLinkWidth(IntPtr device, out uint width);

    [DllImport("nvml.dll", EntryPoint = "nvmlDeviceGetMaxPcieLinkWidth")]
    private static extern int NvmlDeviceGetMaxPcieLinkWidth(IntPtr device, out uint width);

    [DllImport("nvml.dll", EntryPoint = "nvmlDeviceGetCurrentClocksThrottleReasons")]
    private static extern int NvmlDeviceGetCurrentClocksThrottleReasons(IntPtr device, out ulong reasons);

    [DllImport("nvml.dll", EntryPoint = "nvmlDeviceGetTemperature")]
    private static extern int NvmlDeviceGetTemperature(IntPtr device, uint sensor, out uint degrees);
}
