using System.Net.NetworkInformation;
using Encore.Native;
using Microsoft.Win32;

namespace Encore.Services;

public sealed record MachineValue(string Path, string Name, int Wanted, bool Text = false);

public sealed record MachineSwitch(string Key, string Title, string Detail, bool DoneWhenMissing, IReadOnlyList<MachineValue> Values)
{
    public string Group { get; init; } = Groups.Background;
    public Gain Gain { get; init; }
    public bool Safe { get; init; } = true;
    public After After { get; init; }
    public Func<int, bool>? Good { get; init; }
    public Func<bool> Applies { get; init; } = () => true;
}

public static class MachineFixes
{
    public const string Order = "machine";

    private const string Services = @"SYSTEM\CurrentControlSet\Services\";
    private const string NetworkCards = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e972-e325-11ce-bfc1-08002be10318}";
    private const int PhysicalDevice = 4;
    private const int StartWhenNeeded = 3;

    private static readonly MachineSwitch[] Settings =
    [
        new("uploads", "No update sharing", "Windows no longer uses your internet to send updates to other PCs", false, [new(@"SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization", "DODownloadMode", 0)]) { Group = Groups.Ping, Gain = Gain.Medium },
        new("throttle", "No network limit during sound", "Windows holds back network traffic while music or video plays. This removes the limit.", false, [new(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "NetworkThrottlingIndex", -1)]) { Group = Groups.Ping, Gain = Gain.Low, After = After.Restart },
        new("reserve", "Less processor time kept for background", "Windows keeps 20% for background work during sound and video. This makes it 10%.", false, [new(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "SystemResponsiveness", 10)]) { Group = Groups.Fps, Gain = Gain.Low, After = After.Restart },
        new("lookup", "No name search on the local network", "Stops an old way of finding PCs that slows down lookups. Also safer.", false, [new(@"SOFTWARE\Policies\Microsoft\Windows NT\DNSClient", "EnableMulticast", 0)]) { Group = Groups.Ping },
        new("priority", "More processor time for the open window", "The game in front gets longer turns on the processor", false, [new(@"SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation", 38)]) { Group = Groups.Fps, Gain = Gain.Low },
        new("powerlimit", "No slowdown of background apps", "Windows no longer slows apps down to save power. Good for streaming, bad for laptops.", false, [new(@"SYSTEM\CurrentControlSet\Control\Power\PowerThrottling", "PowerThrottlingOff", 1)]) { Group = Groups.Fps, Gain = Gain.Low, After = After.Restart },
        new("overlays", "No multiplane overlay", "Fixes flicker and stutter on some PCs with two screens. It can add delay in windowed games, so only use it if you have the problem.", false, [new(@"SOFTWARE\Microsoft\Windows\Dwm", "OverlayTestMode", 5)]) { Group = Groups.Fps, Gain = Gain.Low, Safe = false, After = After.Restart },
        new("timer", "Precise timers for every app", "Lets a game's timer work for the whole PC, like before Windows 10. Uses more power.", false, [new(@"SYSTEM\CurrentControlSet\Control\Session Manager\kernel", "GlobalTimerResolutionRequests", 1)]) { Group = Groups.Fps, Gain = Gain.Low, Safe = false, After = After.Restart },
        new("faststart", "No fast startup", "Shutting down really restarts Windows, which fixes many odd driver problems. Starting takes a little longer.", false, [new(@"SYSTEM\CurrentControlSet\Control\Session Manager\Power", "HiberbootEnabled", 0)]) { Group = Groups.Power, Gain = Gain.Low },
        new("lastaccess", "No access times on files", "Windows stops writing down when you last opened each file", false, [new(@"SYSTEM\CurrentControlSet\Control\FileSystem", "NtfsDisableLastAccessUpdate", unchecked((int)0x80000001))]) { Group = Groups.Background, Gain = Gain.Low, After = After.Restart, Good = now => (now & 1) != 0 || now == unchecked((int)0x80000002) },
        new("shortnames", "No old short file names", "Folders with thousands of files get a little faster. Very old programs may need them.", false, [new(@"SYSTEM\CurrentControlSet\Control\FileSystem", "NtfsDisable8dot3NameCreation", 1)]) { Group = Groups.Background, Gain = Gain.Low, Safe = false, After = After.Restart },
        new("longpaths", "Long folder paths", "Apps can use folder paths with more than 260 letters", false, [new(@"SYSTEM\CurrentControlSet\Control\FileSystem", "LongPathsEnabled", 1)]) { Group = Groups.Look, After = After.Restart },
        new("trim", "SSD cleaning on", "Makes sure Windows tells your SSD which space is free, which keeps it fast", true, [new(@"SYSTEM\CurrentControlSet\Control\FileSystem", "DisableDeleteNotification", 0)]) { Group = Groups.Background, Gain = Gain.Medium, After = After.Restart },
        new("widgets", "No widgets", "Removes the widgets panel and the programs behind it, which use memory", false, [new(@"SOFTWARE\Policies\Microsoft\Dsh", "AllowNewsAndInterests", 0)]) { Group = Groups.Background, Gain = Gain.Low, After = After.Restart },
        new("recall", "No Recall snapshots", "Windows can't save pictures of your screen", false, [new(@"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis", 1), new(@"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "AllowRecallEnablement", 0)]) { Group = Groups.Privacy, After = After.Restart },
        new("copilot", "No Windows Copilot", "Turns off the older Copilot side bar", false, [new(@"SOFTWARE\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", 1)]) { Group = Groups.Privacy, After = After.Restart },
        new("diagnostics", "Only required diagnostic data", "Sends Microsoft the least that this Windows version allows", false, [new(@"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", 1)]) { Group = Groups.Privacy, Gain = Gain.Low, After = After.Restart },
        new("activity", "No activity history", "Windows stops saving and uploading what you do", false, [new(@"SOFTWARE\Policies\Microsoft\Windows\System", "EnableActivityFeed", 0), new(@"SOFTWARE\Policies\Microsoft\Windows\System", "PublishUserActivities", 0), new(@"SOFTWARE\Policies\Microsoft\Windows\System", "UploadUserActivities", 0)]) { Group = Groups.Privacy, After = After.Restart },
        new("inventory", "No app inventory", "Windows stops listing your programs for Microsoft", false, [new(@"SOFTWARE\Policies\Microsoft\Windows\AppCompat", "DisableInventory", 1)]) { Group = Groups.Privacy, Gain = Gain.Low, After = After.Restart },
        new("searchweb", "No web search for everyone", "Turns off web results in Start for all accounts", false, [new(@"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "DisableWebSearch", 1), new(@"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "ConnectedSearchUseWeb", 0)]) { Group = Groups.Privacy, After = After.Restart },
        new("highlights", "No search highlights", "Search stops downloading pictures and news", false, [new(@"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "EnableDynamicContentInWSB", 0)]) { Group = Groups.Background, After = After.Restart },
        new("restarts", "No restart while you're signed in", "Windows Update waits for you instead of restarting your PC. Restart it yourself to stay up to date.", false, [new(@"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", "NoAutoRebootWithLoggedOnUsers", 1)]) { Group = Groups.Background },
        new("drivers", "No drivers from Windows Update", "Windows no longer replaces your graphics driver with an older one. You have to update drivers yourself.", false, [new(@"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", "ExcludeWUDriversInQualityUpdate", 1)]) { Group = Groups.Card, Safe = false },
        new("reports", "No error reports", "Crashes are no longer collected and sent to Microsoft", false, [new(@"SOFTWARE\Microsoft\Windows\Windows Error Reporting", "Disabled", 1)]) { Group = Groups.Privacy, Gain = Gain.Low },
        new("maps", "No map downloads", "Offline maps no longer update by themselves", false, [new(@"SYSTEM\Maps", "AutoUpdateEnabled", 0)]) { Group = Groups.Background },
        new("maintenance", "No automatic maintenance", "Stops the nightly clean-up, SSD care and scans. Only for people who do these by hand.", false, [new(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Schedule\Maintenance", "MaintenanceDisabled", 1)]) { Group = Groups.Background, Gain = Gain.Low, Safe = false, After = After.Restart },
        new("lockscreen", "No lock screen", "Goes straight to your password when your PC starts", false, [new(@"SOFTWARE\Policies\Microsoft\Windows\Personalization", "NoLockScreen", 1)]) { Group = Groups.Look, After = After.Restart },
        new("startsound", "No startup sound", "Your PC starts silently", false, [new(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Authentication\LogonUI\BootAnimation", "DisableStartupSound", 1)]) { Group = Groups.Look },
        new("verbose", "Say what Windows is doing", "Shows the step it's on when your PC starts or shuts down slowly", false, [new(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "VerboseStatus", 1)]) { Group = Groups.Look },
        new("bluescreen", "More details on a crash screen", "Shows the codes that help find out why your PC crashed", false, [new(@"SYSTEM\CurrentControlSet\Control\CrashControl", "DisplayParameters", 1)]) { Group = Groups.Repair, After = After.Restart },
        new("stayoncrash", "Stay on the crash screen", "Your PC waits instead of restarting, so you can read the error", false, [new(@"SYSTEM\CurrentControlSet\Control\CrashControl", "AutoReboot", 0)]) { Group = Groups.Repair, After = After.Restart },
        new("assistance", "No Remote Assistance", "Nobody can ask to control your PC through this old feature", false, [new(@"SYSTEM\CurrentControlSet\Control\Remote Assistance", "fAllowToGetHelp", 0)]) { Group = Groups.Privacy },
        new("edgestart", "Edge doesn't load before you open it", "Saves memory. Edge then says it's managed, which is normal.", false, [new(@"SOFTWARE\Policies\Microsoft\Edge", "StartupBoostEnabled", 0)]) { Group = Groups.Background, Gain = Gain.Low },
        new("edgeback", "Edge closes for real", "Edge no longer keeps running after you close it. Edge then says it's managed, which is normal.", false, [new(@"SOFTWARE\Policies\Microsoft\Edge", "BackgroundModeEnabled", 0)]) { Group = Groups.Background, Gain = Gain.Low },
        new("edgeside", "No Edge side bar", "Hides the bar with Copilot and shopping. Edge then says it's managed, which is normal.", false, [new(@"SOFTWARE\Policies\Microsoft\Edge", "HubsSidebarEnabled", 0)]) { Group = Groups.Background },
        new("edgedata", "Edge doesn't personalize ads", "Your browsing in Edge is no longer used for ads and news", false, [new(@"SOFTWARE\Policies\Microsoft\Edge", "PersonalizationReportingEnabled", 0)]) { Group = Groups.Privacy },
        new("chromeback", "Chrome closes for real", "Chrome no longer keeps running after you close it. Chrome then says it's managed, which is normal.", false, [new(@"SOFTWARE\Policies\Google\Chrome", "BackgroundModeEnabled", 0)]) { Group = Groups.Background, Gain = Gain.Low, Applies = () => Browsers.Has("chrome") },
        new("updatespeed", "Updates download slowly in the background", "Windows updates use at most 10% of your internet while you do something else, so your ping stays steady", false, [new(@"SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization", "DOPercentageMaxBackgroundBandwidth", 10)]) { Group = Groups.Ping, Gain = Gain.Medium },
        new("storeupdates", "Store apps don't update by themselves", "No surprise downloads while you play. Update them in the Store now and then.", false, [new(@"SOFTWARE\Policies\Microsoft\WindowsStore", "AutoDownload", 2)]) { Group = Groups.Ping, Gain = Gain.Low },
        new("storeapps", "Store apps stop when you close them", "Frees memory. Apps like WhatsApp from the Store no longer tell you about messages while they are closed.", false, [new(@"SOFTWARE\Policies\Microsoft\Windows\AppPrivacy", "LetAppsRunInBackground", 2)]) { Group = Groups.Background, Gain = Gain.Low, After = After.Restart },
        new("activehours", "No update restarts from 8 AM to 2 AM", "Windows only restarts for updates while you sleep", false, [new(@"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", "SetActiveHours", 1), new(@"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", "ActiveHoursStart", 8), new(@"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", "ActiveHoursEnd", 2)]) { Group = Groups.Background, Gain = Gain.Low },
        new("chromesaver", "Chrome frees unused tabs", "Tabs you haven't used for a while give their memory back and reload when you click them. Chrome then says it's managed, which is normal.", false, [new(@"SOFTWARE\Policies\Google\Chrome", "HighEfficiencyModeEnabled", 1)]) { Group = Groups.Background, Gain = Gain.Medium, Applies = () => Browsers.Has("chrome") },
        new("bravesaver", "Brave frees unused tabs", "Tabs you haven't used for a while give their memory back and reload when you click them. Brave then says it's managed, which is normal.", false, [new(@"SOFTWARE\Policies\BraveSoftware\Brave", "HighEfficiencyModeEnabled", 1)]) { Group = Groups.Background, Gain = Gain.Medium, Applies = () => Browsers.Has("brave") },
        new("braveback", "Brave closes for real", "Brave no longer keeps running after you close it. Brave then says it's managed, which is normal.", false, [new(@"SOFTWARE\Policies\BraveSoftware\Brave", "BackgroundModeEnabled", 0)]) { Group = Groups.Background, Gain = Gain.Low, Applies = () => Browsers.Has("brave") },
        new("edgesleep", "Edge tabs sleep after five minutes", "Tabs you don't look at use less memory and processor. Edge then says it's managed, which is normal.", false, [new(@"SOFTWARE\Policies\Microsoft\Edge", "SleepingTabsEnabled", 1), new(@"SOFTWARE\Policies\Microsoft\Edge", "SleepingTabsTimeout", 300)]) { Group = Groups.Background, Gain = Gain.Low },
        new("dlssinfo", "Show DLSS info in games", "A small line in the corner tells you which DLSS version a game uses", false, [new(@"SOFTWARE\NVIDIA Corporation\Global\NGXCore", "ShowDlssIndicator", 1024)]) { Group = Groups.Card }
    ];

    private static readonly (string Name, string Title, string Detail, Gain Gain, bool Safe)[] Programs =
    [
        ("DiagTrack", "Diagnostic data", "Collects and sends data about your PC", Gain.Low, true),
        ("dmwappushservice", "Device messages", "Used by companies that manage PCs", Gain.None, true),
        ("MapsBroker", "Offline maps", "Only needed by apps that show offline maps", Gain.None, true),
        ("WerSvc", "Error reports", "Sends crash reports", Gain.None, true),
        ("PcaSvc", "Compatibility assistant", "Looks for problems in old programs", Gain.Low, true),
        ("SysMain", "App preloading", "Loads apps into memory before you open them. Some PCs get faster and some slower without it.", Gain.Low, false),
        ("WSearch", "Search index", "Keeps a list of your files. Searching gets slower without it.", Gain.Low, false),
        ("Spooler", "Printing", "You can't print while it's off", Gain.Low, false),
        ("Fax", "Fax", "Sends and receives faxes", Gain.None, true),
        ("RetailDemo", "Store demo", "Only for PCs on display in shops", Gain.None, true),
        ("lfsvc", "Location", "Tells apps where you are", Gain.None, true),
        ("WpcMonSvc", "Parental controls", "Only needed if a child account uses this PC", Gain.None, false),
        ("TrkWks", "Moved file links", "Repairs shortcuts when files move", Gain.None, true),
        ("stisvc", "Scanners and cameras", "Only needed for a scanner or an old camera", Gain.None, false),
        ("PhoneSvc", "Phone", "Used by apps that make calls", Gain.None, true),
        ("WalletService", "Wallet", "Used by an old payment app", Gain.None, true),
        ("DoSvc", "Update sharing", "Downloads and shares updates", Gain.Low, true),
        ("InventorySvc", "App inventory", "Lists your programs for Microsoft", Gain.Low, true),
        ("whesvc", "Health suggestions", "Looks for ways to improve Windows and tells you", Gain.Low, true),
        ("CDPSvc", "Connected devices", "Phone Link and nearby sharing use this", Gain.Low, false),
        ("SSDPSRV", "Device discovery", "Finds TVs and speakers on your network", Gain.None, false),
        ("iphlpsvc", "IPv6 helper", "Lets old networks use IPv6. Xbox party chat can need it.", Gain.None, false),
        ("edgeupdate", "Edge updates", "Edge still updates when you open it", Gain.Low, true),
        ("brave", "Brave updates", "Brave still updates when you open it", Gain.Low, true),
        ("AdobeARMservice", "Adobe Reader updates", "Reader still updates when you open it", Gain.Low, true),
        ("AdobeUpdateService", "Adobe updates", "Creative Cloud still updates when you open it", Gain.Low, true),
        ("PCManager Service Store", "Microsoft PC Manager", "Only runs when you open the app", Gain.Low, true),
        ("Wallpaper Engine Service", "Wallpaper Engine", "Its wallpapers no longer start before you sign in", Gain.Low, true),
        ("EasyTuneEngineService", "Gigabyte EasyTune", "Only needed for Gigabyte overclocking and fan settings", Gain.Low, false),
        ("DSAService", "Intel driver assistant", "Looks for Intel drivers. Open it yourself now and then.", Gain.Low, true),
        ("DSAUpdateService", "Intel driver assistant updates", "Keeps the Intel assistant itself up to date", Gain.Low, true),
        ("ESRV_SVC_QUEENCREEK", "Intel usage reports", "Measures how you use your PC for Intel", Gain.Low, true),
        ("SystemUsageReportSvc_QUEENCREEK", "Intel usage sender", "Sends those reports to Intel", Gain.Low, true),
        ("AUEPLauncher", "AMD usage reports", "Measures how you use your PC for AMD", Gain.Low, true),
        ("HpTouchpointAnalyticsService", "HP usage reports", "Measures how you use your PC for HP", Gain.Low, true),
        ("SupportAssistAgent", "Dell SupportAssist", "Scans your PC for Dell. Its automatic checks stop.", Gain.Low, true),
        ("NahimicService", "Nahimic sound effects", "Comes with some MSI and ASUS boards and causes stutter in some games. Its sound effects stop.", Gain.Medium, true),
        ("SteelSeriesUpdateService", "SteelSeries updates", "SteelSeries GG still updates when you open it", Gain.Low, true),
        ("dbupdate", "Dropbox updates", "Dropbox still updates now and then", Gain.Low, true),
        ("GigabyteUpdateService", "Gigabyte updates", "Looks for Gigabyte apps. You can still get them from its website.", Gain.Low, true),
        ("WSAIFabricSvc", "Windows AI helper", "Prepares AI features in Windows. They start more slowly without it.", Gain.Low, true),
        ("DusmSvc", "Data use counter", "Counts how much internet each app uses", Gain.None, true),
        ("DPS", "Problem finder", "Finds network and drive problems for the Windows troubleshooters", Gain.Low, false),
        ("LanmanServer", "File sharing", "Other PCs can't open your shared folders while it's off", Gain.Low, false),
        ("ShellHWDetection", "AutoPlay", "Notices when you plug in a drive or phone", Gain.None, false),
        ("WlanSvc", "Wi-Fi", "Only for PCs on a cable. Wi-Fi stops working.", Gain.Low, false),
        ("LGHUBUpdaterService", "Logitech G HUB updates", "G HUB still updates when you open it", Gain.Low, true),
        ("CorsairService", "Corsair iCUE", "Lights and macros may not load until you open iCUE", Gain.Low, false),
        ("ArmouryCrateService", "ASUS Armoury Crate", "ASUS lights and fan profiles may not load until you open it", Gain.Low, false),
        ("AsusUpdateCheck", "ASUS updates", "Looks for ASUS apps. You can still get them from its website.", Gain.Low, true),
        ("MSI_Central_Service", "MSI Center", "MSI lights and fan profiles may not load until you open it", Gain.Low, false),
        ("LenovoVantageService", "Lenovo Vantage", "Vantage still works when you open it", Gain.Low, true),
        ("MozillaMaintenance", "Firefox updates", "Firefox still updates when you open it", Gain.None, true),
        ("gupdate", "Google updates", "Chrome still updates when you open it", Gain.Low, true),
        ("TeamViewer", "TeamViewer", "Nobody can connect to your PC until you open TeamViewer", Gain.Low, true),
        ("AnyDesk", "AnyDesk", "Nobody can connect to your PC until you open AnyDesk", Gain.Low, true),
        ("Bonjour Service", "Apple Bonjour", "Finds Apple devices and printers on your network", Gain.Low, true),
        ("Apple Mobile Device Service", "Apple phone connection", "iTunes can't see your phone while it's off", Gain.Low, false),
        ("HPDiagsCap", "HP diagnostics", "Checks HP parts in the background", Gain.Low, true),
        ("HPSysInfoCap", "HP system information", "Collects facts about your PC for HP", Gain.Low, true)
    ];

    private static readonly (string Name, int Wanted, string Title, string Detail, Gain Gain)[] Network =
    [
        ("*InterruptModeration", 0, "Network card answers at once", "Handles each packet right away instead of in groups. A little less delay for a little more processor use.", Gain.Medium),
        ("*EEE", 0, "No Energy Efficient Ethernet", "Stops the card from napping between packets", Gain.Low),
        ("AdvancedEEE", 0, "No advanced energy saving on Ethernet", "A second power saver on Realtek cards", Gain.Low),
        ("EnableGreenEthernet", 0, "No Green Ethernet", "Keeps the signal at full strength", Gain.Low),
        ("GigaLite", 0, "No Giga Lite", "Stops the card from using a slower, power saving mode", Gain.Low),
        ("PowerSavingMode", 0, "No power saving on the network card", "Keeps the card fully awake", Gain.Low),
        ("ULPMode", 0, "No ultra low power mode", "Keeps Intel network cards fully awake", Gain.Low),
        ("ReduceSpeedOnPowerDown", 0, "No slower link when idle", "Keeps the full link speed all the time", Gain.None),
        ("*FlowControl", 0, "No flow control", "Your router can no longer pause your PC when it is busy", Gain.Low),
        ("*LsoV2IPv4", 0, "No packet bundling", "Sends packets as they come instead of in bundles. Uploads need more processor.", Gain.Low),
        ("*LsoV2IPv6", 0, "No packet bundling on IPv6", "The same for newer internet connections", Gain.Low),
        ("*RscIPv4", 0, "No packet merging", "Received packets are passed on one by one", Gain.Low),
        ("*RSS", 1, "Network work on several cores", "Spreads incoming packets over your processor", Gain.Low),
        ("*WakeOnMagicPacket", 0, "Network can't wake your PC", "Turns off waking your PC from another device", Gain.None),
        ("*WakeOnPattern", 0, "Network noise can't wake your PC", "Stops random traffic from waking your PC", Gain.None),
        ("RoamAggressiveness", 0, "Wi-Fi stays on one access point", "Stops Intel Wi-Fi from looking for a better signal while you play", Gain.Medium)
    ];

    public static IEnumerable<Fix> Create(RegistryArea machine) => All(machine).Select(item => new Fix("machine-" + item.Key, item.Title, item.Detail,
        () => item.Values.All(value => Read(machine, value) is { } now ? item.Good?.Invoke(now) ?? now == value.Wanted : item.DoneWhenMissing),
        () => string.Join(',', item.Values.Select(value => Read(machine, value)?.ToString() ?? RegistryArea.Missing)),
        () => Task.FromResult<string?>(null),
        _ => Task.FromResult<string?>(null))
    {
        Extra = true,
        Applies = item.Applies,
        Group = item.Group,
        Gain = item.Gain,
        Safe = item.Safe,
        After = item.After,
        Order = $"{Order}:{item.Key}:on",
        UndoOrder = old => $"{Order}:{item.Key}:{old}"
    });

    public static bool Matches(string key, string choice, RegistryArea machine)
    {
        if (All(machine).FirstOrDefault(item => item.Key == key) is not { } wanted)
            return false;
        return choice == "on"
            ? wanted.Values.All(value => Read(machine, value) == value.Wanted)
            : wanted.Values.Zip(choice.Split(',')).All(pair => (Read(machine, pair.First)?.ToString() ?? RegistryArea.Missing) == pair.Second);
    }

    public static bool Choose(string key, string choice, RegistryArea machine)
    {
        if (All(machine).FirstOrDefault(item => item.Key == key) is not { } wanted)
            return false;
        if (choice == "on")
        {
            foreach (var value in wanted.Values)
                Write(machine, value, value.Wanted);
            return true;
        }
        var old = choice.Split(',');
        if (old.Length != wanted.Values.Count || old.Any(before => before != RegistryArea.Missing && !int.TryParse(before, out _)))
            return false;
        foreach (var (value, before) in wanted.Values.Zip(old))
        {
            if (Read(machine, value) != value.Wanted)
                continue;
            if (int.TryParse(before, out var number))
                Write(machine, value, number);
            else
                machine.Delete(value.Path, value.Name);
        }
        return true;
    }

    private static IEnumerable<MachineSwitch> All(RegistryArea machine)
    {
        foreach (var item in Settings)
            yield return item;
        foreach (var (name, title, detail, gain, safe) in Programs.Where(program => machine.Has(Services + program.Name)))
            yield return new MachineSwitch("service-" + name.Replace(' ', '_'), title + " only when needed", detail.TrimEnd('.') + ". Windows can still start it.", false, [new MachineValue(Services + name, "Start", StartWhenNeeded)])
            {
                Gain = gain,
                Safe = safe,
                After = After.Restart,
                Good = now => now >= StartWhenNeeded
            };
        foreach (var card in machine.Folders(NetworkCards).Where(name => name.All(char.IsDigit)))
        {
            var path = NetworkCards + "\\" + card;
            if (machine.Get(path, "Characteristics") is not int kind || (kind & PhysicalDevice) == 0 || machine.Get(path, "NetCfgInstanceId") is not string id)
                continue;
            foreach (var (name, wanted, title, detail, gain) in Network.Where(option => machine.Get(path, option.Name) is string))
                yield return new MachineSwitch($"card-{card}-{name.TrimStart('*')}", title, detail, false, [new MachineValue(path, name, wanted, true)])
                {
                    Group = Groups.Ping,
                    Gain = gain,
                    After = After.Restart,
                    Applies = () => PartCheck.IsInUse(id)
                };
            var connection = $@"{Services}Tcpip\Parameters\Interfaces\{id}";
            yield return new MachineSwitch($"card-{card}-nagle", "No waiting for small packets", "Only helps games that use TCP, like some MMOs and Minecraft. Fortnite uses UDP, so it changes nothing there.", false,
                [new MachineValue(connection, "TcpAckFrequency", 1), new MachineValue(connection, "TCPNoDelay", 1)])
            {
                Group = Groups.Ping,
                Gain = Gain.Low,
                After = After.Restart,
                Applies = () => PartCheck.IsInUse(id)
            };
        }
    }

    private static int? Read(RegistryArea machine, MachineValue value) => machine.Get(value.Path, value.Name) switch
    {
        int number => number,
        string text when int.TryParse(text, out var number) => number,
        _ => null
    };

    private static void Write(RegistryArea machine, MachineValue value, int number)
    {
        if (value.Text)
            machine.Set(value.Path, value.Name, number.ToString(), RegistryValueKind.String);
        else
            machine.Set(value.Path, value.Name, number, RegistryValueKind.DWord);
    }
}
