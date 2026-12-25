using System.Diagnostics;

namespace Encore.Services;

public static class RepairTools
{
    public static IEnumerable<Tool> Create()
    {
        yield return Make("explorer", "Restart File Explorer", "Fixes a stuck taskbar or Start menu, and shows changes from the Windows group. Open folders close.", "Restart", RestartExplorerAsync);
        yield return Make("frozen", "Close frozen apps", "Closes programs that no longer answer. Unsaved work in them is lost.", "Close", CloseFrozenAsync) with { Question = "Unsaved work in frozen apps is lost. Click again to close them." };
        yield return Admin("restore", "Make a restore point", "Saves your Windows settings, so you can go back. Do this before big changes.", "Make", "powershell -NoProfile -Command \"Checkpoint-Computer -Description 'Encore' -RestorePointType MODIFY_SETTINGS; Get-ComputerRestorePoint | Select-Object -Last 1\"");
        yield return Admin("files", "Repair Windows files", "Checks every Windows file and fixes broken ones. Takes about 10 minutes.", "Start", "sfc /scannow");
        yield return Admin("image", "Repair the Windows image", "Use this if Repair Windows files found problems it couldn't fix. Needs internet.", "Start", "dism /online /cleanup-image /restorehealth");
        yield return Admin("disk", "Check your drive for errors", "Only looks and reports. You can keep using your PC.", "Start", "chkdsk C: /scan");
        yield return Admin("optimize", "Optimize your drives", "Trims SSDs and defragments hard drives", "Start", "defrag /C /O /U");
        yield return Admin("sound", "Restart Windows sound", "Fixes missing or crackling sound without a restart", "Restart", "net stop Audiosrv && net start Audiosrv");
        yield return Admin("clock", "Set the clock", "A wrong clock breaks logins and websites", "Set", "net start w32time & w32tm /resync /force");
        yield return Admin("arp", "Forget nearby devices", "Fixes PCs and routers that stopped seeing each other", "Clear", "arp -d *") with { Group = Groups.Ping };
        yield return Admin("winsock", "Reset the network", "Fixes internet that stays broken. Some VPNs must be installed again. Restart after.", "Reset", "netsh winsock reset & netsh int ip reset") with { Group = Groups.Ping, Safe = false, After = After.Restart, Question = "VPN programs may need to be installed again. Click again to go on." };
        yield return Admin("address", "Get a new network address", "Your internet drops for a few seconds", "Renew", "ipconfig /release & ipconfig /renew") with { Group = Groups.Ping, Question = "Your internet drops for a few seconds. Click again to go on." };
        yield return Admin("energy", "Find what wastes power", "Watches your PC for a minute and writes a report", "Start", "cd /d %TEMP% & powercfg /energy /output encore-energy.html & start encore-energy.html") with { Group = Groups.Power };
        yield return Make("store", "Reset the Microsoft Store", "Fixes a Store that doesn't open or download", "Reset", () => Task.FromResult(Shell.Open("wsreset.exe")));
        yield return Make("memorytest", "Test your memory", "Windows restarts and looks for bad memory. You choose when.", "Open", () => Task.FromResult(Shell.Open("mdsched.exe")));
        yield return Make("bios", "Restart into the BIOS", "For turning on XMP, EXPO or Resizable BAR. Save your work first.", "Restart", async () => await Shell.ReadAsync("shutdown.exe", "/r /fw /t 5")) with { Question = "Your PC restarts in five seconds. Click again to go on." };
        yield return Make("restart", "Restart your PC", "Finishes changes that need a restart. Save your work first.", "Restart", async () => await Shell.ReadAsync("shutdown.exe", "/r /t 5")) with { Question = "Your PC restarts in five seconds. Click again to go on." };
        yield return Make("offtimer", "Turn off in one hour", "Good for long downloads. Cancel it with the tool below.", "Set", async () => await Shell.ReadAsync("shutdown.exe", "/s /t 3600") is { Length: > 0 } problem ? problem : "Your PC turns off in one hour.") with { Group = Groups.Power };
        yield return Make("cancel", "Cancel the off timer", "Stops a planned shutdown or restart", "Cancel", async () => await Shell.ReadAsync("shutdown.exe", "/a") is { Length: > 0 } problem ? problem : "Cancelled.") with { Group = Groups.Power };
        yield return Make("wakers", "What can wake your PC", "Lists devices that may turn it on", "Show", async () => await Shell.ReadAsync("powercfg.exe", "/devicequery wake_armed")) with { Group = Groups.Power };
        yield return Make("plans", "Your power plans", "Shows which plan is active", "Show", async () => await Shell.ReadAsync("powercfg.exe", "/list")) with { Group = Groups.Power };
        yield return Make("sleepstates", "Sleep types your PC has", "Shows what your PC can and can't do", "Show", async () => await Shell.ReadAsync("powercfg.exe", "/availablesleepstates")) with { Group = Groups.Power };
    }

    private static Tool Make(string key, string title, string detail, string button, Func<Task<string>> run) => new("repair-" + key, title, detail, Groups.Repair) { Button = button, Run = run };

    private static Tool Admin(string key, string title, string detail, string button, string command) => Make(key, title, detail, button, () => Task.FromResult(Shell.OpenAsAdministrator(command)));

    private static async Task<string> RestartExplorerAsync()
    {
        var session = Process.GetCurrentProcess().SessionId;
        foreach (var process in Process.GetProcessesByName("explorer").Where(process => process.SessionId == session))
        {
            process.Kill();
            await process.WaitForExitAsync();
        }
        for (var i = 0; i < 12; i++)
        {
            await Task.Delay(250);
            if (Process.GetProcessesByName("explorer").Any(process => process.SessionId == session))
                return "File Explorer is back.";
        }
        Shell.Open("explorer.exe");
        return "File Explorer is back.";
    }

    private static async Task<string> CloseFrozenAsync()
    {
        var frozen = Process.GetProcesses().Where(process => process.MainWindowHandle != IntPtr.Zero && !process.Responding && !FocusService.IsProtected(process.ProcessName)).ToList();
        await Task.Delay(1500);
        var closed = new List<string>();
        foreach (var process in frozen)
        {
            try
            {
                process.Refresh();
                if (process.HasExited || process.Responding)
                    continue;
                process.Kill();
                closed.Add(process.ProcessName);
            }
            catch (Exception error) when (error is System.ComponentModel.Win32Exception or InvalidOperationException)
            {
            }
        }
        return closed.Count == 0 ? "Nothing is frozen." : $"Closed {string.Join(", ", closed)}.";
    }
}
