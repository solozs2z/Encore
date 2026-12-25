using System.Globalization;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using Encore.Native;
using Microsoft.Win32;
using Vortice.DXGI;

namespace Encore.Services;

public static class PartCheck
{
    private const int OldDriver = 270;
    private const int LongUptime = 7;

    private static List<NetworkInterface> _seen = [];
    private static long _seenAt = long.MinValue / 2;

    public static bool OnWifi => Connected().Any(network => network.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
        && Connected().All(network => network.NetworkInterfaceType != NetworkInterfaceType.Ethernet);

    public static bool IsInUse(string id) => Connected().Any(network => network.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    public static IEnumerable<Finding> Run(bool laptop)
    {
        var parts = Hardware.Current;
        if (!laptop && parts.TwoCards && ScreenOnWeakCard(parts))
            yield return new Finding("Your screen is plugged into the motherboard", $"Move the cable to the {parts.Card}. This is the biggest gain you can get");
        if (GpuMeter.Lanes() is { } lanes && lanes.Now * 2 <= lanes.Best)
            yield return new Finding($"Your graphics card uses {lanes.Now} of {lanes.Best} lanes", "Check that it's pushed in all the way and sits in the top slot");
        if (GpuMeter.Hot())
            yield return new Finding("Your graphics card is slowing down from heat", "Clean the dust out of its fans and give your PC more air");
        if (DriverDate(parts.Card) is { } date && (DateTime.Today - date).TotalDays > OldDriver)
            yield return new Finding($"Your graphics driver is from {date.ToString("MMMM yyyy", CultureInfo.CurrentCulture)}", "A newer one can add FPS and fix crashes", Guides.DriverPage(parts.Maker) is null ? null : "Get it", Guides.DriverPage(parts.Maker));
        if (Environment.TickCount64 / 86_400_000 is >= LongUptime and var days)
            yield return new Finding($"Your PC has been on for {days} days", "Restart it. That clears leftovers that slow games down");
        if (NoPageFile())
            yield return new Finding("The Windows page file is off", "Games can crash when memory runs out. Let Windows manage it again", "Open", "SystemPropertiesPerformance.exe");
        if (Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\FileSystem", "DisableDeleteNotification", 0) is 1)
            yield return new Finding("TRIM is off for your SSD", "SSDs get slower without it. Run Optimize Drives to check yours", "Open", "dfrgui.exe");
        if (OnWifi)
            yield return new Finding("You're playing on Wi-Fi", "A network cable gives a steadier ping");
        else if (Connected().FirstOrDefault(network => network is { NetworkInterfaceType: NetworkInterfaceType.Ethernet, Speed: > 0 and <= 100_000_000 }) is not null)
            yield return new Finding("Your network cable runs at 100 Mbps", "Most reach 1,000. A worn or old cable is the usual reason");
    }

    private static List<NetworkInterface> Connected()
    {
        if (Environment.TickCount64 - _seenAt > 3000)
            (_seen, _seenAt) = (Look(), Environment.TickCount64);
        return _seen;
    }

    private static List<NetworkInterface> Look() => NetworkInterface.GetAllNetworkInterfaces()
        .Where(network => network.OperationalStatus == OperationalStatus.Up
            && network.NetworkInterfaceType is NetworkInterfaceType.Ethernet or NetworkInterfaceType.Wireless80211
            && network.OperationalStatus == OperationalStatus.Up
            && network.GetIPProperties().GatewayAddresses.Count > 0)
        .ToList();

    private static bool ScreenOnWeakCard(Hardware parts)
    {
        var (strong, weak) = (false, false);
        using var factory = DXGI.CreateDXGIFactory1<IDXGIFactory1>();
        for (uint i = 0; factory.EnumAdapters1(i, out var adapter).Success; i++)
        {
            using (adapter)
            {
                if (adapter.Description1.Flags.HasFlag(AdapterFlags.Software) || adapter.EnumOutputs(0, out var output).Failure)
                    continue;
                output.Dispose();
                if (adapter.Description1.Description.Trim() == parts.Card)
                    strong = true;
                else
                    weak = true;
            }
        }
        return weak && !strong;
    }

    private static DateTime? DriverDate(string card)
    {
        using var cards = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}");
        foreach (var name in (cards?.GetSubKeyNames() ?? []).Where(name => name.All(char.IsDigit)))
        {
            using var entry = cards!.OpenSubKey(name);
            if (entry?.GetValue("DriverDesc") as string == card && DateTime.TryParseExact(entry.GetValue("DriverDate") as string, "M-d-yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                return date;
        }
        return null;
    }

    private static bool NoPageFile()
    {
        var memory = new Win32.MemoryStatus { Length = (uint)Marshal.SizeOf<Win32.MemoryStatus>() };
        return Win32.GlobalMemoryStatusEx(ref memory) && memory.TotalPageFile <= memory.TotalPhysical + (64ul << 20);
    }
}
