using System.Diagnostics;
using System.IO;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Windows;

namespace Encore.Services;

public static class TestTools
{
    private const int Block = 1 << 20;

    public static IEnumerable<Tool> Create()
    {
        yield return Make("mouse", "Mouse speed test", "Counts how often your mouse reports. Move it in fast circles for five seconds.", "Test", MouseTest.RunAsync) with { Group = Groups.Input };
        yield return Make("ready", "Is my PC ready to play?", "Looks at your screen, memory, drives, drivers and connection in one go", "Check", ReadyAsync);
        yield return Make("processor", "Processor speed test", "Gives a score for one core and for all of them. Run it before and after a change.", "Test", () => Task.Run(Processor));
        yield return Make("ram", "Memory speed test", "Shows how fast your memory copies. XMP or EXPO raises this.", "Test", () => Task.Run(Memory));
        yield return Make("drive", "Drive speed test", "Writes and reads a 512 MB test file, then deletes it", "Test", () => Task.Run(Drive));
        yield return Make("card", "Graphics card details", "Temperature, power, link and Resizable BAR of your NVIDIA card", "Show", CardAsync) with { Applies = () => Hardware.Current.Maker == CardMaker.Nvidia };
        yield return Make("summary", "Copy my PC's parts", "Copies your parts as text, for asking for help. It has no names or addresses in it.", "Copy", CopyAsync);
        yield return Make("battery", "Battery report", "Shows how much your battery has worn down", "Open", () => ReportAsync("/batteryreport", "battery.html")) with { Applies = () => System.Windows.Forms.SystemInformation.PowerStatus.BatteryChargeStatus != System.Windows.Forms.BatteryChargeStatus.NoSystemBattery };
        yield return Make("health", "Drive health", "Asks each drive if it still feels well", "Show", () => Shell.ScriptAsync("Get-PhysicalDisk | ForEach-Object { $r = $_ | Get-StorageReliabilityCounter; '{0} ({1}, {2:N0} GB): {3}{4}{5}' -f $_.FriendlyName, $_.MediaType, ($_.Size / 1GB), $_.HealthStatus, $(if ($r.Temperature) { ', ' + $r.Temperature + ' C' }), $(if ($r.Wear -ne $null) { ', ' + $r.Wear + '% worn' }) }"));
        yield return Make("space", "Space on your drives", "Windows needs about 10% free to stay fast", "Show", () => Shell.ScriptAsync("Get-Volume | Where-Object { $_.DriveLetter -and $_.Size } | Sort-Object DriveLetter | ForEach-Object { '{0}: {1:N0} GB free of {2:N0} GB' -f $_.DriveLetter, ($_.SizeRemaining / 1GB), ($_.Size / 1GB) }"));
        yield return Make("crashes", "Recent crashes", "Programs that crashed in the last 30 days", "Show", () => Shell.ScriptAsync("Get-WinEvent -FilterHashtable @{ LogName = 'Application'; ProviderName = 'Application Error'; Id = 1000; StartTime = (Get-Date).AddDays(-30) } | Group-Object { $_.Properties[0].Value } | Sort-Object Count -Descending | Select-Object -First 15 | ForEach-Object { '{0}: {1} times, last on {2:d}' -f $_.Name, $_.Count, $_.Group[0].TimeCreated }"));
        yield return Make("shutdowns", "Sudden shutdowns", "Times your PC lost power or froze in the last 60 days", "Show", () => Shell.ScriptAsync("Get-WinEvent -FilterHashtable @{ LogName = 'System'; ProviderName = 'Microsoft-Windows-Kernel-Power'; Id = 41; StartTime = (Get-Date).AddDays(-60) } | ForEach-Object { '{0:g}' -f $_.TimeCreated }"));
        yield return Make("hardware", "Hardware errors", "Problems your processor, memory or graphics card reported in the last 60 days", "Show", () => Shell.ScriptAsync("Get-WinEvent -FilterHashtable @{ LogName = 'System'; ProviderName = 'Microsoft-Windows-WHEA-Logger'; StartTime = (Get-Date).AddDays(-60) } -MaxEvents 30 | ForEach-Object { '{0:g}: {1}' -f $_.TimeCreated, ($_.Message -split [Environment]::NewLine)[0] }"));
        yield return Make("driverresets", "Graphics driver crashes", "Times the graphics driver stopped in the last 60 days", "Show", () => Shell.ScriptAsync("Get-WinEvent -FilterHashtable @{ LogName = 'System'; ProviderName = 'Display'; Id = 4101; StartTime = (Get-Date).AddDays(-60) } | ForEach-Object { '{0:g}' -f $_.TimeCreated }"));
        yield return Make("devices", "Devices with a problem", "Parts that are missing a driver or don't work", "Show", () => Shell.ScriptAsync("Get-CimInstance Win32_PnPEntity -Filter 'ConfigManagerErrorCode <> 0' | ForEach-Object { '{0} (code {1})' -f $_.Name, $_.ConfigManagerErrorCode }"));
        yield return Make("drivers", "Oldest drivers", "Drivers from other companies, oldest first", "Show", () => Shell.ScriptAsync("Get-CimInstance Win32_PnPSignedDriver | Where-Object { $_.DriverDate -and $_.DriverProviderName -and $_.DriverProviderName -notmatch 'Microsoft' } | Sort-Object DriverDate | Select-Object -First 15 | ForEach-Object { '{0:yyyy-MM-dd} {1}' -f $_.DriverDate, $_.DeviceName } | Select-Object -Unique"));
        yield return Make("memory", "Memory sticks", "Size, speed and slot of each stick", "Show", () => Shell.ScriptAsync("Get-CimInstance Win32_PhysicalMemory | ForEach-Object { '{0}: {1:N0} GB at {2} MT/s, {3} {4}' -f $_.DeviceLocator, ($_.Capacity / 1GB), $_.ConfiguredClockSpeed, $_.Manufacturer, $_.PartNumber }"));
        yield return Make("board", "Motherboard and BIOS", "What to search for when you want a BIOS update", "Show", () => Shell.ScriptAsync("$b = Get-CimInstance Win32_BaseBoard; $i = Get-CimInstance Win32_BIOS; '{0} {1}' -f $b.Manufacturer, $b.Product; 'BIOS {0} from {1:d}' -f $i.SMBIOSBIOSVersion, $i.ReleaseDate"));
        yield return Make("screens", "Your screens", "Resolution and refresh rate", "Show", () => Shell.ScriptAsync("Get-CimInstance Win32_VideoController | Where-Object CurrentHorizontalResolution | ForEach-Object { '{0}: {1} x {2} at {3} Hz' -f $_.Name, $_.CurrentHorizontalResolution, $_.CurrentVerticalResolution, $_.CurrentRefreshRate }"));
        yield return Make("usb", "USB devices", "Everything that is plugged in", "Show", () => Shell.ScriptAsync("Get-PnpDevice -PresentOnly -Class USB, HIDClass, Mouse, Keyboard, Media | Where-Object FriendlyName | Sort-Object Class, FriendlyName | ForEach-Object { '{0}: {1}' -f $_.Class, $_.FriendlyName } | Select-Object -Unique"));
        yield return Make("tasks", "Scheduled tasks from apps", "Things other programs run in the background", "Show", () => Shell.ScriptAsync("Get-ScheduledTask | Where-Object { $_.TaskPath -notlike '\\Microsoft\\*' -and $_.State -ne 'Disabled' } | Sort-Object TaskName | ForEach-Object { $_.TaskName }"));
        yield return Make("services", "Services from apps", "Background programs that don't come with Windows", "Show", () => Shell.ScriptAsync("Get-CimInstance Win32_Service -Filter 'State = ''Running''' | Where-Object { $_.PathName -notmatch '\\\\Windows\\\\' } | Sort-Object DisplayName | ForEach-Object { $_.DisplayName }"));
        yield return Make("biggest", "Biggest files in your folders", "The 20 largest files in Downloads, Videos, Documents and Desktop", "Find", () => Shell.ScriptAsync("$f = 'MyVideos', 'MyDocuments', 'Desktop' | ForEach-Object { [Environment]::GetFolderPath($_) }; $f += Join-Path $env:USERPROFILE 'Downloads'; Get-ChildItem $f -Recurse -File | Sort-Object Length -Descending | Select-Object -First 20 | ForEach-Object { '{0:N1} GB  {1}' -f ($_.Length / 1GB), $_.FullName }", 90));
        yield return Make("programs", "Biggest programs", "What takes the most space on your PC", "Show", () => Shell.ScriptAsync("Get-ItemProperty 'HKLM:\\Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\*', 'HKLM:\\Software\\WOW6432Node\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\*', 'HKCU:\\Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\*' | Where-Object { $_.EstimatedSize -and $_.DisplayName } | Sort-Object EstimatedSize -Descending -Unique | Select-Object -First 20 | ForEach-Object { '{0:N1} GB  {1}' -f ($_.EstimatedSize / 1MB), $_.DisplayName }"));
        yield return Make("updates", "Latest Windows updates", "What was installed and when", "Show", () => Shell.ScriptAsync("Get-HotFix | Sort-Object InstalledOn -Descending | Select-Object -First 12 | ForEach-Object { '{0:d} {1} {2}' -f $_.InstalledOn, $_.HotFixID, $_.Description }"));
        yield return Make("uptime", "When your PC started", "A restart every few days keeps it quick", "Show", () => Shell.ScriptAsync("$o = Get-CimInstance Win32_OperatingSystem; 'Started on {0:f}, {1:N0} hours ago' -f $o.LastBootUpTime, ((Get-Date) - $o.LastBootUpTime).TotalHours"));
    }

    private static async Task<string> ReadyAsync()
    {
        var checking = Task.Run(() => PcCheck.Run(IntPtr.Zero));
        var times = new List<long>();
        using (var ping = new Ping())
            for (var i = 0; i < 8; i++)
            {
                try
                {
                    if (await ping.SendPingAsync("1.1.1.1", 1000) is { Status: IPStatus.Success } reply)
                        times.Add(reply.RoundtripTime);
                }
                catch (PingException)
                {
                    break;
                }
                await Task.Delay(80);
            }
        var findings = await checking;
        var lines = findings.Select(finding => $"{finding.Title}. {finding.Detail.TrimEnd('.')}.").ToList();
        if (times.Count == 0)
            lines.Add("The internet didn't answer. Check your connection.");
        else if (times.Max() - times.Min() > 25)
            lines.Add($"Your ping jumps between {times.Min()} and {times.Max()} ms. Something may be downloading.");
        else
            lines.Add($"Your connection is steady at about {times.Average():0} ms.");
        lines.Insert(0, findings.Count == 0 ? "Your PC is ready." : findings.Count == 1 ? "1 thing to look at:" : $"{findings.Count} things to look at:");
        return string.Join('\n', lines);
    }

    private static Tool Make(string key, string title, string detail, string button, Func<Task<string>> run) => new("test-" + key, title, detail, Groups.Tests) { Button = button, Run = run };

    private static string Processor()
    {
        static long Work(CancellationToken stop)
        {
            var data = new byte[1 << 16];
            var rounds = 0L;
            while (!stop.IsCancellationRequested)
            {
                SHA512.HashData(data, data);
                rounds++;
            }
            return rounds;
        }

        using var first = new CancellationTokenSource(2000);
        var single = Work(first.Token);
        using var second = new CancellationTokenSource(2000);
        var total = 0L;
        var threads = Enumerable.Range(0, Environment.ProcessorCount).Select(_ => new Thread(() => Interlocked.Add(ref total, Work(second.Token))) { IsBackground = true, Priority = ThreadPriority.BelowNormal }).ToList();
        threads.ForEach(thread => thread.Start());
        threads.ForEach(thread => thread.Join());
        return $"One core: {single / 10}\nAll cores: {total / 10}\nHigher is better. Close other apps for a fair result.";
    }

    private static string Memory()
    {
        var from = new byte[256 * Block];
        var to = new byte[256 * Block];
        Random.Shared.NextBytes(from);
        from.CopyTo(to, 0);
        var best = 0d;
        for (var i = 0; i < 8; i++)
        {
            var clock = Stopwatch.StartNew();
            Buffer.BlockCopy(from, 0, to, 0, from.Length);
            best = Math.Max(best, from.Length / clock.Elapsed.TotalSeconds / 1e9);
        }
        return $"Copies {best:0.0} GB per second. Your sticks run at {Hardware.Current.MemorySpeed} MT/s.";
    }

    private static string Drive()
    {
        var path = Path.Combine(Path.GetTempPath(), $"encore-{Guid.NewGuid():N}.tmp");
        const int size = 512;
        const FileOptions direct = (FileOptions)0x20000000;
        if (new DriveInfo(Path.GetPathRoot(path)!).AvailableFreeSpace < 2L * size * Block)
            return "Your drive is too full for this test.";
        var memory = Marshal.AllocHGlobal(Block + 4096);
        try
        {
            unsafe
            {
                var start = (byte*)((memory + 4095) & ~(nint)4095);
                var data = new Span<byte>(start, Block);
                Random.Shared.NextBytes(data);
                double write;
                using (var file = File.OpenHandle(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, direct | FileOptions.WriteThrough))
                {
                    var clock = Stopwatch.StartNew();
                    for (var i = 0; i < size; i++)
                        RandomAccess.Write(file, data, (long)i * Block);
                    write = size / clock.Elapsed.TotalSeconds;
                }
                using (var file = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.None, direct))
                {
                    var clock = Stopwatch.StartNew();
                    for (var i = 0; i < size; i++)
                        RandomAccess.Read(file, data, (long)i * Block);
                    var read = size / clock.Elapsed.TotalSeconds;
                    clock.Restart();
                    for (var i = 0; i < 2000; i++)
                        RandomAccess.Read(file, data[..4096], Random.Shared.NextInt64(size * 256L) * 4096);
                    return $"Drive {Path.GetPathRoot(path)}\nReads {read:N0} MB per second\nWrites {write:N0} MB per second\nFinds a small piece in {clock.Elapsed.TotalMilliseconds / 2000:0.00} ms";
                }
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return "Windows didn't allow the test file.";
        }
        finally
        {
            Marshal.FreeHGlobal(memory);
            File.Delete(path);
        }
    }

    private static async Task<string> CardAsync()
    {
        var answer = await Shell.ReadAsync("nvidia-smi.exe", "--query-gpu=name,driver_version,temperature.gpu,power.draw,power.limit,clocks.gr,clocks.max.gr,pcie.link.gen.max,pcie.link.width.current,memory.total --format=csv,noheader,nounits");
        var parts = answer.Split('\n')[0].Split(", ");
        if (parts.Length < 10)
            return "The NVIDIA driver didn't answer.";
        var bar = await Shell.ReadAsync("nvidia-smi.exe", "-q -d MEMORY");
        var size = System.Text.RegularExpressions.Regex.Match(bar, @"BAR1 Memory Usage\s+Total\s+:\s+(\d+)");
        var resizable = size.Success ? int.Parse(size.Groups[1].Value) > 256 ? "on" : "off. You can turn it on in the BIOS" : "unknown";
        return $"{parts[0]}, driver {parts[1]}\n{parts[2]} C, using {parts[3]} of {parts[4]} W\nRunning at {parts[5]} of {parts[6]} MHz\nPCIe {parts[7]} with {parts[8]} lanes\nResizable BAR is {resizable}";
    }

    private static Task<string> CopyAsync()
    {
        var parts = Hardware.Current;
        var text = $"Processor: {parts.Processor} ({parts.Cores} cores, {parts.Threads} threads)\nGraphics card: {parts.Card} ({parts.CardMemory:0} GB)\nMemory: {parts.Memory:0} GB at {parts.MemorySpeed} MT/s\nWindows: {Environment.OSVersion.Version}";
        try
        {
            Clipboard.SetText(text);
            return Task.FromResult("Copied:\n" + text);
        }
        catch (COMException)
        {
            return Task.FromResult(text);
        }
    }

    private static async Task<string> ReportAsync(string kind, string name)
    {
        var path = Path.Combine(Path.GetTempPath(), "encore-" + name);
        await Shell.ReadAsync("powercfg.exe", $"{kind} /output \"{path}\"");
        return File.Exists(path) ? Shell.Open(path) : "Windows couldn't make the report.";
    }
}
