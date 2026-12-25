using System.Runtime.InteropServices;
using Encore.Native;

namespace Encore.Services;

public sealed record LoadSample(double Processor, double? Card, int? Heat, double Used, double Total);

public sealed class LoadMeter
{
    private const double Gigabyte = 1024d * 1024 * 1024;

    private readonly GpuMeter _card = new();
    private long _idle;
    private long _total;

    public LoadSample Read()
    {
        var memory = new Win32.MemoryStatus { Length = (uint)Marshal.SizeOf<Win32.MemoryStatus>() };
        Win32.GlobalMemoryStatusEx(ref memory);
        return new LoadSample(Processor(), _card.Usage(), _card.Temperature(), (memory.TotalPhysical - memory.AvailablePhysical) / Gigabyte, memory.TotalPhysical / Gigabyte);
    }

    private double Processor()
    {
        if (!Win32.GetSystemTimes(out var idle, out var kernel, out var user))
            return 0;
        var total = kernel + user;
        var elapsed = total - _total;
        var usage = _total == 0 || elapsed <= 0 ? 0 : 100d * (1 - (double)(idle - _idle) / elapsed);
        (_idle, _total) = (idle, total);
        return Math.Clamp(usage, 0, 100);
    }
}
