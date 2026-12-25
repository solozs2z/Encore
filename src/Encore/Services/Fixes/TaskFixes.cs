using System.IO;
using System.Runtime.InteropServices;
using Microsoft.CSharp.RuntimeBinder;

namespace Encore.Services;

public sealed record PlannedTask(string Key, string Folder, string Name, string Title, string Detail, Gain Gain = Gain.None, bool Safe = true);

public static class TaskFixes
{
    public const string Order = "task";

    private const string Windows = @"\Microsoft\Windows\";
    private const string On = "on";
    private const string Off = "off";
    private const int Hidden = 1;

    private static readonly Lock Gate = new();

    private static Dictionary<string, bool>? _seen;
    private static long _seenAt;

    public static IReadOnlyList<PlannedTask> Known { get; } =
    [
        new("appraiser", Windows + "Application Experience", "Microsoft Compatibility Appraiser", "No program scan for Microsoft", "This nightly scan looks through all your programs and is known for using a lot of processor and drive", Gain.Medium),
        new("appraiser-exp", Windows + "Application Experience", "Microsoft Compatibility Appraiser Exp", "No second program scan", "A newer version of the same scan", Gain.Low),
        new("proxy", Windows + "Application Experience", "ProgramDataUpdater", "No program data collection", "Gathers facts about the programs you install", Gain.Low),
        new("mare", Windows + "Application Experience", "MareBackup", "No app compatibility backup", "Collects data about your apps for the next Windows version", Gain.Low),
        new("pca", Windows + "Application Experience", "PcaPatchDbTask", "No updates for the compatibility helper", "Keeps a list of old programs with known problems"),
        new("startupapp", Windows + "Application Experience", "StartupAppTask", "No startup app scan", "Looks through your startup apps to tell you about them"),
        new("uri-daily", Windows + "ApplicationData", "appuriverifierdaily", "No daily check of app links", "Checks each day which websites may open in apps"),
        new("uri-install", Windows + "ApplicationData", "appuriverifierinstall", "No link check after installing apps", "The same check, run after each new app"),
        new("applist", Windows + "AppListBackup", "Backup", "No backup of your app list", "Windows saves which apps you have in your Microsoft account"),
        new("applist-old", Windows + "AppListBackup", "BackupNonMaintenance", "No second app list backup", "The same backup, run at other times"),
        new("autochk", Windows + "Autochk", "Proxy", "No drive check reports", "Sends the results of drive checks to Microsoft. The checks themselves stay."),
        new("oobe", Windows + "CloudExperienceHost", "CreateObjectTask", "No cloud setup task", "Prepares setup pages you already went through"),
        new("cloudrestore", Windows + "CloudRestore", "Backup", "No settings backup to the cloud", "Saves your settings for a new PC. Turn it on again if you use Windows Backup."),
        new("ceip", Windows + "Customer Experience Improvement Program", "Consolidator", "No usage data upload", "Collects how you use Windows and sends it to Microsoft", Gain.Low),
        new("usbceip", Windows + "Customer Experience Improvement Program", "UsbCeip", "No USB usage data", "Collects which USB devices you use", Gain.Low),
        new("device", Windows + "Device Information", "Device", "No device report", "Sends a list of your hardware to Microsoft", Gain.Low),
        new("device-user", Windows + "Device Information", "Device User", "No device report for your account", "The same report, for the account you use", Gain.Low),
        new("troubleshoot", Windows + "Diagnosis", "RecommendedTroubleshootingScanner", "No scan for recommended fixes", "Looks for problems Microsoft has a fix for"),
        new("diagnosis", Windows + "Diagnosis", "Scheduled", "No scheduled diagnosis", "Windows no longer checks itself for problems in the background", Gain.Low),
        new("codepath", Windows + "Diagnosis", "UnexpectedCodepath", "No odd behavior reports", "Collects data when parts of Windows act strangely"),
        new("footprint", Windows + "DiskFootprint", "Diagnostics", "No drive space report", "Measures what fills your drive and reports it", Gain.Low),
        new("siuf", Windows + "Feedback\\Siuf", "DmClient", "No feedback collection", "Prepares the questions Windows asks you"),
        new("siuf-download", Windows + "Feedback\\Siuf", "DmClientOnScenarioDownload", "No feedback downloads", "Downloads new feedback questions"),
        new("filehistory", Windows + "FileHistory", "File History (maintenance mode)", "No File History upkeep", "Only useful if you back up files with File History. Leave it on if you do.", Safe: false),
        new("flighting", Windows + "Flighting\\FeatureConfig", "UsageDataReporting", "No feature usage reports", "Tells Microsoft which new features you use", Gain.Low),
        new("flighting-flush", Windows + "Flighting\\FeatureConfig", "UsageDataFlushing", "No feature usage collection", "Writes down which new features you use"),
        new("flighting-start", Windows + "Flighting\\FeatureConfig", "BootstrapUsageDataReporting", "No feature reports after starting", "The same reports, sent when your PC starts"),
        new("flighting-governed", Windows + "Flighting\\FeatureConfig", "GovernedFeatureUsageProcessing", "No processing of feature usage", "Prepares the feature reports"),
        new("flighting-receiver", Windows + "Flighting\\FeatureConfig", "UsageDataReceiver", "No feature usage receiver", "Takes in feature usage from apps"),
        new("sync-pen", Windows + "Input", "PenSyncDataAvailable", "No pen settings sync", "Copies pen settings between PCs"),
        new("sync-touchpad", Windows + "Input", "TouchpadSyncDataAvailable", "No touchpad settings sync", "Copies touchpad settings between PCs"),
        new("sync-mouse", Windows + "Input", "MouseSyncDataAvailable", "No mouse settings sync", "Your mouse speed can no longer change because of another PC", Gain.Low),
        new("sync-input", Windows + "Input", "InputSettingsRestoreDataAvailable", "No input settings restore", "Brings back typing and pointer settings from your account"),
        new("sync-local", Windows + "Input", "LocalUserSyncDataAvailable", "No local input sync", "Another part of the same sync"),
        new("sync-remote-mouse", Windows + "Input", "RemoteMouseSyncDataAvailable", "No mouse settings from other PCs", "The receiving side of the mouse settings sync", Gain.Low),
        new("sync-remote-pen", Windows + "Input", "RemotePenSyncDataAvailable", "No pen settings from other PCs", "The receiving side of the pen settings sync"),
        new("sync-remote-touchpad", Windows + "Input", "RemoteTouchpadSyncDataAvailable", "No touchpad settings from other PCs", "The receiving side of the touchpad settings sync"),
        new("sync-pen-old", Windows + "Input", "syncpensettings", "No older pen sync", "An older version of the pen settings sync"),
        new("sync-language", Windows + "International", "Synchronize Language Settings", "No language sync", "Another PC can no longer change your keyboard languages", Gain.Low),
        new("location", Windows + "Location", "WindowsActionDialog", "No location questions", "Shows a message when something asks for your location"),
        new("winsat", Windows + "Maintenance", "WinSAT", "No Windows speed test", "Measures your PC in the background, which uses all of it for a minute", Gain.Low),
        new("maps-toast", Windows + "Maps", "MapsToastTask", "No map messages", "Reminds you about offline maps"),
        new("maps-update", Windows + "Maps", "MapsUpdateTask", "No map updates", "Downloads offline maps you may never open"),
        new("memory-full", Windows + "MemoryDiagnostic", "RunFullMemoryDiagnostic", "No memory test while idle", "Checks your memory when you leave the PC. You can still test it yourself."),
        new("memory-events", Windows + "MemoryDiagnostic", "ProcessMemoryDiagnosticEvents", "No memory test after a crash", "Plans a memory test after certain crashes"),
        new("memory-decompress", Windows + "MemoryDiagnostic", "AutomaticOfflineMemoryDiagnostic", "No automatic offline memory test", "A newer version of the same test"),
        new("trace-request", Windows + "PerformanceTrace", "RequestTrace", "No performance recording on request", "Records what your PC does when Microsoft asks for it", Gain.Low),
        new("trace-whes", Windows + "PerformanceTrace", "WhesvcToast", "No performance messages", "Tells you about performance recordings"),
        new("trace-feedback", Windows + "PerformanceTrace", "ShowFeedbackToast", "No questions after a performance recording", "Asks how your PC felt while it was recorded"),
        new("energy", Windows + "Power Efficiency Diagnostics", "AnalyzeSystem", "No power use analysis", "Looks for things that waste power. Mostly useful on laptops.", Gain.Low),
        new("family", Windows + "Shell", "FamilySafetyMonitor", "No family safety monitor", "Only for child accounts. Leave it on if you have one on this PC.", Safe: false),
        new("family-refresh", Windows + "Shell", "FamilySafetyRefreshTask", "No family safety refresh", "Downloads rules for child accounts. Leave it on if you have one on this PC.", Safe: false),
        new("indexer", Windows + "Shell", "IndexerAutomaticMaintenance", "No search index upkeep", "Tidies the list of your files while your PC is idle", Gain.Low),
        new("theme-images", Windows + "Shell", "ThemesSyncedImageDownload", "No synced wallpaper downloads", "Downloads wallpapers from your other PCs"),
        new("license-enable", Windows + "Subscription", "EnableLicenseAcquisition", "No subscription license check", "Only for companies that rent Windows"),
        new("license", Windows + "Subscription", "LicenseAcquisition", "No subscription license download", "Only for companies that rent Windows"),
        new("carbon", Windows + "Sustainability", "PowerGridForecastTask", "No power grid forecast", "Downloads how green your electricity is"),
        new("carbon-status", Windows + "Sustainability", "SustainabilityTelemetry", "No energy use reports", "Tells Microsoft how much power your PC uses", Gain.Low),
        new("sysmain-hybrid", Windows + "Sysmain", "HybridDriveCachePrepopulate", "No hybrid drive cache", "Only for old drives that mix an SSD and a hard drive"),
        new("sysmain-rebalance", Windows + "Sysmain", "HybridDriveCacheRebalance", "No hybrid drive cache upkeep", "Only for old drives that mix an SSD and a hard drive"),
        new("sysmain-swap", Windows + "Sysmain", "ResPriStaticDbSync", "No preload list sync", "Updates the list of apps that Windows loads early"),
        new("sysmain-assess", Windows + "Sysmain", "WsSwapAssessmentTask", "No memory swap check", "Checks if Store apps can be moved out of memory"),
        new("errors", Windows + "Windows Error Reporting", "QueueReporting", "No waiting crash reports", "Sends crash reports that are still in the queue", Gain.Low),
        new("work-logon", Windows + "Work Folders", "Work Folders Logon Synchronization", "No work folder sync", "Only for companies that use Work Folders"),
        new("work-maintenance", Windows + "Work Folders", "Work Folders Maintenance Work", "No work folder upkeep", "Only for companies that use Work Folders"),
        new("xbox-save", @"\Microsoft\XblGameSave", "XblGameSaveTask", "No Xbox save sync while idle", "Xbox games still sync when you start them. Leave it on if you use Game Pass on more than one PC.", Safe: false),
        new("visualstudio", @"\Microsoft\VisualStudio\Updates", "BackgroundDownload", "No Visual Studio downloads", "Visual Studio no longer downloads updates while you play", Gain.Low),
        new("nvidia-driver", @"\", "NvDriverUpdateCheckDaily_*", "No daily NVIDIA driver check", "The NVIDIA App still finds drivers when you open it", Gain.Low),
        new("nvidia-app", @"\", "NVIDIA App SelfUpdate_*", "No NVIDIA App updates in the background", "It still updates when you open it", Gain.Low),
        new("nvidia-report", @"\", "NvTmRep_*", "No NVIDIA usage reports", "Sends usage data to NVIDIA", Gain.Low),
        new("nvidia-report-app", @"\", "NvTmRepOnLogon_*", "No NVIDIA reports at sign-in", "Sends usage data to NVIDIA when you sign in", Gain.Low),
        new("adobe-cc", @"\", "Launch Adobe CCXProcess", "No Adobe helper at sign-in", "Loads tips and templates for Adobe apps before you open one", Gain.Low),
        new("adobe-uninstall", @"\", "Adobe Uninstaller", "No Adobe uninstaller task", "Waits for removed Adobe apps"),
        new("adobe-reader", @"\", "Adobe Acrobat Update Task", "No Adobe Reader update task", "Reader still updates when you open it", Gain.Low),
        new("ubisoft", @"\", "Ubisoft Connect Background Update", "No Ubisoft Connect updates in the background", "It still updates when you open it", Gain.Low),
        new("gigabyte-card", @"\", "GraphicsCardEngine", "No Gigabyte graphics card helper", "Gigabyte's fan and light settings may not load until you open its app", Gain.Low, false),
        new("gigabyte-tune", @"\", "EasyTune*", "No EasyTune at sign-in", "Gigabyte's overclock settings may not load until you open the app", Gain.Low, false),
        new("edge-core", @"\", "MicrosoftEdgeUpdateTaskMachineCore*", "No Edge update task at sign-in", "Edge still updates when you open it", Gain.Low),
        new("edge-hourly", @"\", "MicrosoftEdgeUpdateTaskMachineUA*", "No hourly Edge update check", "Edge still updates when you open it", Gain.Low),
        new("chrome-hourly", @"\GoogleSystem\GoogleUpdater", "GoogleUpdaterTaskSystem*", "No hourly Chrome update check", "Chrome still updates when you open it", Gain.Low),
        new("brave-core", @"\", "BraveSoftwareUpdateTaskMachineCore*", "No Brave update task at sign-in", "Brave still updates when you open it", Gain.Low),
        new("brave-hourly", @"\", "BraveSoftwareUpdateTaskMachineUA*", "No hourly Brave update check", "Brave still updates when you open it", Gain.Low),
        new("opera", @"\", "Opera scheduled Autoupdate*", "No Opera update check in the background", "Opera still updates when you open it", Gain.Low),
        new("opera-gx", @"\", "Opera GX scheduled Autoupdate*", "No Opera GX update check in the background", "Opera GX still updates when you open it", Gain.Low),
        new("dropbox", @"\", "DropboxUpdateTaskMachineUA*", "No hourly Dropbox update check", "Dropbox still updates now and then", Gain.Low),
        new("onedrive-report", @"\", "OneDrive Reporting Task-*", "No OneDrive reports", "Sends usage data about OneDrive", Gain.Low),
        new("onedrive-update", @"\", "OneDrive Standalone Update Task-*", "No OneDrive update task", "OneDrive still updates while it runs", Gain.Low),
        new("office-telemetry", @"\Microsoft\Office", "OfficeTelemetryAgentLogOn2016", "No Office usage reports", "Collects which documents and add-ins you use", Gain.Low),
        new("office-background", @"\Microsoft\Office", "Office Performance Monitor", "No Office performance monitor", "Watches how fast Office is on your PC", Gain.Low),
        new("softlanding", @"\SoftLanding\*", "SoftLandingCreativeManagementTask", "No Windows tips task", "Plans the tips and offers that Windows shows you", Gain.Low),
        new("ccleaner", @"\", "CCleaner Update", "No CCleaner update check", "CCleaner still updates when you open it", Gain.Low),
        new("ccleaner-report", @"\", "CCleanerCrashReporting", "No CCleaner crash reports", "Sends crash reports", Gain.Low),
        new("hidhide", @"\", "nefarius_HidHide_Updater", "No HidHide update check", "Looks for a new version of this controller tool", Gain.Low),
        new("overwolf", @"\", "Overwolf Updater Task", "No Overwolf update check", "Overwolf still updates when you open it", Gain.Low),
        new("intel-usage", @"\", "USER_ESRV_SVC_QUEENCREEK", "No Intel usage measuring", "Measures how you use your PC for Intel", Gain.Low),
        new("hp-health", @"\Hewlett-Packard\HP Support Assistant", "HP Support Assistant Quick Start", "No HP Support Assistant start", "Opens HP's helper in the background", Gain.Low),
        new("lenovo", @"\Lenovo\ImController\TimeBasedEvents", "*", "No Lenovo helper tasks", "Runs small Lenovo jobs in the background", Gain.Low)
    ];

    public static IEnumerable<Fix> Create() => Known.Select(task => new Fix("task-" + task.Key, task.Title, task.Detail,
        () => IsOff(task) == true,
        () => Remember(task),
        () => Task.FromResult<string?>(null),
        _ => Task.FromResult<string?>(null))
    {
        Extra = true,
        Group = Groups.Tasks,
        Gain = task.Gain,
        Safe = task.Safe,
        Applies = () => IsOff(task) is not null,
        Order = $"{Order}:{task.Key}:{Off}",
        UndoOrder = old => $"{Order}:{task.Key}:{old}"
    });

    public static bool Choose(string key, string state) => Known.FirstOrDefault(task => task.Key == key) is { } wanted && Set(wanted, state);

    public static bool Set(PlannedTask wanted, string state)
    {
        if (state != Off && state.Split(',')[0] != On)
            return false;
        var before = state.Split(',').Skip(1).Select(Uri.UnescapeDataString).ToHashSet();
        try
        {
            var matches = Matching(Service(), wanted);
            foreach (var task in matches.Where(task => state == Off || before.Count == 0 || before.Contains((string)task.Name)))
                task.Enabled = state != Off;
            return matches.Count > 0;
        }
        catch (COMException error) when (error.HResult == unchecked((int)0x80070005))
        {
            throw new UnauthorizedAccessException();
        }
        catch (Exception error) when (error is COMException or IOException or RuntimeBinderException)
        {
            return false;
        }
        finally
        {
            Forget();
        }
    }

    public static bool Matches(string key, string state) => Known.FirstOrDefault(task => task.Key == key) is { } task && IsOff(task) == (state == Off);

    public static void Forget()
    {
        lock (Gate)
            _seen = null;
    }

    public static string Remember(PlannedTask wanted)
    {
        try
        {
            return string.Join(',', [On, .. Matching(Service(), wanted).Where(task => (bool)task.Enabled).Select(task => Uri.EscapeDataString((string)task.Name))]);
        }
        catch (Exception error) when (error is COMException or IOException or UnauthorizedAccessException or RuntimeBinderException)
        {
            return On;
        }
    }

    private static bool? IsOff(PlannedTask task)
    {
        lock (Gate)
        {
            if (_seen is null || Environment.TickCount64 - _seenAt > 5000)
                (_seen, _seenAt) = (Look(), Environment.TickCount64);
            return _seen.TryGetValue(task.Key, out var off) ? off : null;
        }
    }

    private static Dictionary<string, bool> Look()
    {
        var found = new Dictionary<string, bool>();
        try
        {
            var service = Service();
            foreach (var task in Known)
                if (Matching(service, task) is { Count: > 0 } matches)
                    found[task.Key] = matches.All(match => !(bool)match.Enabled);
        }
        catch (Exception error) when (error is COMException or IOException or UnauthorizedAccessException or RuntimeBinderException)
        {
        }
        return found;
    }

    private static object Service()
    {
        dynamic service = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service", true)!)!;
        service.Connect();
        return (object)service;
    }

    private static List<dynamic> Matching(object scheduler, PlannedTask wanted)
    {
        dynamic service = scheduler;
        var found = new List<dynamic>();
        try
        {
            var parent = wanted.Folder.EndsWith(@"\*") ? wanted.Folder[..^2] : null;
            var folders = new List<dynamic>();
            if (parent is null)
                folders.Add(service.GetFolder(wanted.Folder));
            else
                foreach (var folder in service.GetFolder(parent).GetFolders(0))
                    folders.Add(folder);
            foreach (var folder in folders)
                foreach (var task in folder.GetTasks(Hidden))
                    if (Fits((string)task.Name, wanted.Name))
                        found.Add(task);
        }
        catch (Exception error) when (error is COMException { HResult: not unchecked((int)0x80070005) } or IOException)
        {
        }
        return found;
    }

    private static bool Fits(string name, string wanted) => wanted.EndsWith('*')
        ? name.StartsWith(wanted[..^1], StringComparison.OrdinalIgnoreCase)
        : name.Equals(wanted, StringComparison.OrdinalIgnoreCase);
}
