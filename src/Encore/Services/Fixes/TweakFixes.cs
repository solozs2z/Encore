using System.Runtime.InteropServices;

namespace Encore.Services;

public static class TweakFixes
{
    private const string Current = @"Software\Microsoft\Windows\CurrentVersion";
    private const string Explorer = Current + @"\Explorer";
    private const string Themes = Current + @"\Themes\Personalize";
    private const string Consent = Current + @"\CapabilityAccessManager\ConsentStore\";

    private static int _telling;

    public static IEnumerable<Fix> Create(RegistryArea registry)
    {
        yield return registry.Graphics("windows-autohdr", "Auto HDR off", "Older games no longer get fake HDR, which costs a little FPS", "DirectXUserGlobalSettings", "AutoHDREnable", "0") with { Extra = true, Gain = Gain.Low };
        yield return registry.Values("windows-taskview", "No Task View button", "One button less on the taskbar", false, Tell, (Explorer + @"\Advanced", "ShowTaskViewButton", 0)) with { Extra = true, Group = Groups.Look, After = After.Explorer };
        yield return registry.Values("windows-left", "Start button on the left", "Moves the taskbar icons to the left, like older Windows", false, Tell, (Explorer + @"\Advanced", "TaskbarAl", 0)) with { Extra = true, Group = Groups.Look, After = After.Explorer };
        yield return registry.Values("windows-extensions", "Show file endings", "See .exe and .zip after file names, which also helps you spot fake files", false, Tell, (Explorer + @"\Advanced", "HideFileExt", 0)) with { Extra = true, Group = Groups.Look, After = After.Explorer };
        yield return registry.Values("windows-hidden", "Show hidden files", "Shows hidden files and folders, like AppData", false, Tell, (Explorer + @"\Advanced", "Hidden", 1)) with { Extra = true, Group = Groups.Look, After = After.Explorer };
        yield return registry.Values("windows-thispc", "File Explorer opens This PC", "Opens your drives instead of Home, which loads faster", false, Tell, (Explorer + @"\Advanced", "LaunchTo", 1)) with { Extra = true, Group = Groups.Look, After = After.Explorer };
        yield return registry.Values("windows-explorerads", "No ads in File Explorer", "Hides OneDrive and Microsoft 365 offers", false, Tell, (Explorer + @"\Advanced", "ShowSyncProviderNotifications", 0)) with { Extra = true, Group = Groups.Look, After = After.Explorer };
        yield return registry.Values("windows-taskbaranimation", "No taskbar animations", "Taskbar buttons change at once", false, Tell, (Explorer + @"\Advanced", "TaskbarAnimations", 0)) with { Extra = true, Group = Groups.Look, Gain = Gain.Low, After = After.Explorer };
        yield return registry.Values("windows-thumbnails", "Icons instead of previews", "Folders full of clips and pictures open much faster", false, Tell, (Explorer + @"\Advanced", "IconsOnly", 1)) with { Extra = true, Group = Groups.Look, After = After.Explorer };
        yield return registry.Values("windows-previews", "No file previews", "The preview pane no longer loads files by itself", false, Tell, (Explorer + @"\Advanced", "ShowPreviewHandlers", 0)) with { Extra = true, Group = Groups.Look, After = After.Explorer };
        yield return registry.Values("windows-infotips", "No pop-up file info", "Nothing pops up when you hold the mouse over a file", false, Tell, (Explorer + @"\Advanced", "ShowInfoTip", 0)) with { Extra = true, Group = Groups.Look, After = After.Explorer };
        yield return registry.Values("windows-foldersize", "No folder size check", "File Explorer no longer reads a whole folder when you point at it", false, Tell, (Explorer + @"\Advanced", "FolderContentsInfoTip", 0)) with { Extra = true, Group = Groups.Look, After = After.Explorer };
        yield return registry.Values("windows-compact", "Compact file list", "Fits more files on your screen", false, Tell, (Explorer + @"\Advanced", "UseCompactMode", 1)) with { Extra = true, Group = Groups.Look, After = After.Explorer };
        yield return registry.Values("windows-separate", "File Explorer in its own process", "A crash in one window no longer takes the taskbar with it", false, Tell, (Explorer + @"\Advanced", "SeparateProcess", 1)) with { Extra = true, Group = Groups.Look, After = After.Explorer };
        yield return registry.Values("windows-checkboxes", "No check boxes on files", "Removes the boxes next to files", false, Tell, (Explorer + @"\Advanced", "AutoCheckSelect", 0)) with { Extra = true, Group = Groups.Look, After = After.Explorer };
        yield return registry.Values("windows-followfolder", "Folder list follows along", "The left side opens the folder you are in", false, Tell, (Explorer + @"\Advanced", "NavPaneExpandToCurrentFolder", 1)) with { Extra = true, Group = Groups.Look, After = After.Explorer };
        yield return registry.Values("windows-seconds", "Seconds in the clock", "Shows seconds on the taskbar", false, Tell, (Explorer + @"\Advanced", "ShowSecondsInSystemClock", 1)) with { Extra = true, Group = Groups.Look, After = After.Explorer };
        yield return registry.Values("windows-mainscreen", "Taskbar on one screen only", "Your second screen stays free", false, Tell, (Explorer + @"\Advanced", "MMTaskbarEnabled", 0)) with { Extra = true, Group = Groups.Look, After = After.Explorer };
        yield return registry.Values("windows-flashing", "No flashing taskbar buttons", "Apps can no longer flash for attention", false, Tell, (Explorer + @"\Advanced", "TaskbarFlashing", 0)) with { Extra = true, Group = Groups.Look, After = After.Explorer };
        yield return registry.Values("windows-badges", "No taskbar counters", "Hides the small numbers on taskbar icons", false, Tell, (Explorer + @"\Advanced", "TaskbarBadges", 0)) with { Extra = true, Group = Groups.Look, After = After.Explorer };
        yield return registry.Values("windows-copilot", "No Copilot button", "Hides Copilot on the taskbar", false, Tell, (Explorer + @"\Advanced", "ShowCopilotButton", 0)) with { Extra = true, Group = Groups.Look, After = After.Explorer };
        yield return registry.Values("windows-snapassist", "No window suggestions when snapping", "Windows no longer offers what to put next to a window", false, Tell, (Explorer + @"\Advanced", "SnapAssist", 0)) with { Extra = true, Group = Groups.Look, After = After.Explorer };
        yield return registry.Values("windows-snapbar", "No snap bar at the top", "Dragging a window no longer opens the layout bar", false, Tell, (Explorer + @"\Advanced", "EnableSnapBar", 0)) with { Extra = true, Group = Groups.Look, After = After.Explorer };
        yield return registry.Values("windows-snaphover", "No snap menu on the maximize button", "Pointing at maximize no longer opens a menu", false, Tell, (Explorer + @"\Advanced", "EnableSnapAssistFlyout", 0)) with { Extra = true, Group = Groups.Look, After = After.Explorer };
        yield return registry.Values("windows-shake", "No shake to minimize", "Shaking a window no longer hides the others", false, Tell, (Explorer + @"\Advanced", "DisallowShaking", 1)) with { Extra = true, Group = Groups.Look, After = After.Explorer };
        yield return registry.Values("windows-alttab", "Alt+Tab shows windows only", "Browser tabs no longer fill up Alt+Tab", false, Tell, (Explorer + @"\Advanced", "MultiTaskingAltTabFilter", 3)) with { Extra = true, Group = Groups.Look, After = After.Explorer };
        yield return registry.Values("windows-starttips", "No tips in Start", "Hides suggested apps and websites", false, Tell, (Explorer + @"\Advanced", "Start_IrisRecommendations", 0)) with { Extra = true, Group = Groups.Look, After = After.Explorer };
        yield return registry.Values("windows-startaccount", "No account messages in Start", "Hides reminders to back up or sign in", false, Tell, (Explorer + @"\Advanced", "Start_AccountNotifications", 0)) with { Extra = true, Group = Groups.Look, After = After.Explorer };
        yield return registry.Values("windows-startfiles", "No recent files in Start", "Stops listing the files you opened", false, Tell, (Explorer + @"\Advanced", "Start_TrackDocs", 0)) with { Extra = true, Group = Groups.Privacy, After = After.Explorer };
        yield return registry.Values("windows-startapps", "No app tracking for Start", "Windows no longer counts which apps you open", false, Tell, (Explorer + @"\Advanced", "Start_TrackProgs", 0)) with { Extra = true, Group = Groups.Privacy, After = After.Explorer };
        yield return registry.Values("windows-morepins", "More pins in Start", "Shows more of your apps and fewer suggestions", false, Tell, (Explorer + @"\Advanced", "Start_Layout", 1)) with { Extra = true, Group = Groups.Look, After = After.Explorer };
        yield return registry.Values("windows-endtask", "End task on the taskbar", "Right-click a frozen game on the taskbar to close it at once", false, null, (Explorer + @"\Advanced\TaskbarDeveloperSettings", "TaskbarEndTask", 1)) with { Extra = true, Group = Groups.Look };
        yield return registry.Values("windows-recent", "No recent files in File Explorer", "Keeps the files you open out of Home", false, null, (Explorer, "ShowRecent", 0), (Explorer, "ShowFrequent", 0)) with { Extra = true, Group = Groups.Privacy };
        yield return registry.Values("windows-cloudfiles", "No cloud files in File Explorer", "Home no longer waits for files from the internet", false, null, (Explorer, "ShowCloudFilesInQuickAccess", 0)) with { Extra = true, Group = Groups.Look };
        yield return registry.Values("windows-fullpath", "Full path in the title", "Shows the whole folder path in File Explorer", false, null, (Explorer + @"\CabinetState", "FullPath", 1)) with { Extra = true, Group = Groups.Look };
        yield return registry.Values("windows-copydetails", "Always show copy details", "Shows speed and time left when you copy files", false, null, (Explorer + @"\OperationStatusManager", "EnthusiastMode", 1)) with { Extra = true, Group = Groups.Look };
        yield return registry.Values("windows-startupdelay", "No wait for startup apps", "Your apps open right after you sign in", false, null, (Explorer + @"\Serialize", "StartupDelayInMSec", 0)) with { Extra = true, Group = Groups.Background, After = After.Restart };
        yield return registry.Values("windows-peek", "No desktop peek", "Pointing at the corner no longer hides your windows", false, null, (@"Software\Microsoft\Windows\DWM", "EnableAeroPeek", 0)) with { Extra = true, Group = Groups.Look };
        yield return registry.Values("windows-darkapps", "Dark apps", "Easier on the eyes at night", false, Tell, (Themes, "AppsUseLightTheme", 0)) with { Extra = true, Group = Groups.Look };
        yield return registry.Values("windows-darkwindows", "Dark taskbar and Start", "Matches dark apps", false, Tell, (Themes, "SystemUsesLightTheme", 0)) with { Extra = true, Group = Groups.Look };
        yield return registry.Values("windows-searchbox", "No search box on the taskbar", "You can still search by opening Start and typing", false, null, (Current + @"\Search", "SearchboxTaskbarMode", 0)) with { Extra = true, Group = Groups.Look, After = After.Explorer };
        yield return registry.Values("windows-websearch", "No web results in search", "Start only searches your PC, so results show up faster", false, null, (Current + @"\Search", "BingSearchEnabled", 0)) with { Extra = true, Group = Groups.Privacy, After = After.Explorer };
        yield return registry.Values("windows-searchpictures", "No pictures in search", "Hides the daily picture and news in the search box", false, null, (Current + @"\SearchSettings", "IsDynamicSearchBoxEnabled", 0)) with { Extra = true, Group = Groups.Look };
        yield return registry.Values("windows-searchhistory", "No search history", "Windows stops saving what you search for on this PC", false, null, (Current + @"\SearchSettings", "IsDeviceSearchHistoryEnabled", 0)) with { Extra = true, Group = Groups.Privacy };
        yield return registry.Values("windows-searchcloud", "No account results in search", "Search no longer looks through your Microsoft account", false, null, (Current + @"\SearchSettings", "IsMSACloudSearchEnabled", 0), (Current + @"\SearchSettings", "IsAADCloudSearchEnabled", 0)) with { Extra = true, Group = Groups.Privacy };
        yield return registry.Values("windows-locktips", "No tips on the lock screen", "Hides facts and ads on the lock screen", false, null, (Current + @"\ContentDeliveryManager", "SubscribedContent-338387Enabled", 0), (Current + @"\ContentDeliveryManager", "RotatingLockScreenOverlayEnabled", 0)) with { Extra = true, Group = Groups.Look };
        yield return registry.Values("windows-startads", "No suggested apps in Start", "Stops ads for apps you never installed", false, null, (Current + @"\ContentDeliveryManager", "SubscribedContent-338388Enabled", 0), (Current + @"\ContentDeliveryManager", "SystemPaneSuggestionsEnabled", 0)) with { Extra = true, Group = Groups.Look };
        yield return registry.Values("windows-tips", "No Windows tips", "Stops the pop-ups that explain Windows", false, null, (Current + @"\ContentDeliveryManager", "SubscribedContent-338389Enabled", 0), (Current + @"\ContentDeliveryManager", "SoftLandingEnabled", 0)) with { Extra = true, Group = Groups.Look };
        yield return registry.Values("windows-welcome", "No welcome page after updates", "Windows no longer opens a page about what changed", false, null, (Current + @"\ContentDeliveryManager", "SubscribedContent-310093Enabled", 0)) with { Extra = true, Group = Groups.Look };
        yield return registry.Values("windows-settingsads", "No suggestions in Settings", "Hides offers inside the Settings app", false, null, (Current + @"\ContentDeliveryManager", "SubscribedContent-338393Enabled", 0), (Current + @"\ContentDeliveryManager", "SubscribedContent-353694Enabled", 0), (Current + @"\ContentDeliveryManager", "SubscribedContent-353696Enabled", 0)) with { Extra = true, Group = Groups.Look };
        yield return registry.Values("windows-preinstalled", "No apps from PC makers", "Stops Windows from adding sponsored apps", false, null, (Current + @"\ContentDeliveryManager", "PreInstalledAppsEnabled", 0), (Current + @"\ContentDeliveryManager", "OemPreInstalledAppsEnabled", 0)) with { Extra = true, Group = Groups.Background };
        yield return registry.Values("windows-finishsetup", "No reminders to finish setup", "Stops the full screen page after an update", false, null, (Current + @"\UserProfileEngagement", "ScoobeSystemSettingEnabled", 0)) with { Extra = true, Group = Groups.Look };
        yield return registry.Values("windows-toasts", "No notifications at all", "Nothing can pop up over a game. You also miss messages.", false, null, (Current + @"\PushNotifications", "ToastEnabled", 0)) with { Extra = true, Group = Groups.Fps, Gain = Gain.Low };
        yield return registry.Values("windows-notifysound", "Silent notifications", "Notifications no longer make a sound", false, null, (Current + @"\Notifications\Settings", "NOC_GLOBAL_SETTING_ALLOW_NOTIFICATION_SOUND", 0)) with { Extra = true, Group = Groups.Look };
        yield return registry.Values("windows-notifylock", "No notifications on the lock screen", "Nobody can read your messages while you are away", false, null, (Current + @"\Notifications\Settings", "NOC_GLOBAL_SETTING_ALLOW_TOASTS_ABOVE_LOCK", 0)) with { Extra = true, Group = Groups.Privacy };
        yield return registry.Values("windows-notifysuggested", "No suggested notifications", "Windows stops offering things to try", false, null, (Current + @"\Notifications\Settings\Windows.SystemToast.Suggested", "Enabled", 0)) with { Extra = true, Group = Groups.Look };
        yield return registry.Values("windows-ducking", "Calls don't lower game sound", "Windows keeps your game as loud as it was when someone calls", false, null, (@"Software\Microsoft\Multimedia\Audio", "UserDuckingPreference", 3)) with { Extra = true, Group = Groups.Look };
        yield return registry.Values("windows-barbutton", "Controller button doesn't open Game Bar", "Pressing the Xbox button by accident no longer covers your game", false, null, (@"Software\Microsoft\GameBar", "UseNexusForGameBarEnabled", 0)) with { Extra = true, Group = Groups.Input, Gain = Gain.Low };
        yield return registry.Values("windows-bartips", "No Game Bar tips", "Hides the tip when a game starts", false, null, (@"Software\Microsoft\GameBar", "ShowStartupPanel", 0)) with { Extra = true, Group = Groups.Fps };
        yield return registry.Values("windows-oldrecorder", "Older game recorder off", "Turns off the part of the Windows recorder that older games load", false, null, (@"System\GameConfigStore", "GameDVR_Enabled", 0)) with { Extra = true, Group = Groups.Fps, Gain = Gain.Low };
        yield return registry.Values("windows-language", "No keyboard language shortcut", "Alt+Shift and Ctrl+Shift no longer switch your keyboard while you play", false, null, (@"Keyboard Layout\Toggle", "Language Hotkey", "3"), (@"Keyboard Layout\Toggle", "Hotkey", "3"), (@"Keyboard Layout\Toggle", "Layout Hotkey", "3")) with { Extra = true, Group = Groups.Input, Gain = Gain.Medium, After = After.SignOut };
        yield return registry.Values("windows-printscreen", "Print Screen doesn't open Snipping Tool", "Games and recorders can use the key again", false, null, (@"Control Panel\Keyboard", "PrintScreenKeyForSnippingEnabled", 0)) with { Extra = true, Group = Groups.Input, After = After.SignOut };
        yield return registry.Values("windows-narrator", "No Narrator shortcut", "Ctrl+Windows+Enter no longer starts the screen reader", false, null, (@"Software\Microsoft\Narrator\NoRoam", "WinEnterLaunchEnabled", 0)) with { Extra = true, Group = Groups.Input, Gain = Gain.Low };
        yield return registry.Values("windows-autocorrect", "No Windows autocorrect", "Windows stops changing the words you type", false, null, (@"Software\Microsoft\TabletTip\1.7", "EnableAutocorrection", 0)) with { Extra = true, Group = Groups.Input };
        yield return registry.Values("windows-spelling", "No Windows spell check", "Removes the red lines under words", false, null, (@"Software\Microsoft\TabletTip\1.7", "EnableSpellchecking", 0)) with { Extra = true, Group = Groups.Input };
        yield return registry.Values("windows-textsuggestions", "No text suggestions", "Windows no longer guesses your next word", false, null, (@"Software\Microsoft\TabletTip\1.7", "EnableTextPrediction", 0)) with { Extra = true, Group = Groups.Input };
        yield return registry.Values("windows-keysounds", "Silent touch keyboard", "The on-screen keyboard makes no sound", false, null, (@"Software\Microsoft\TabletTip\1.7", "EnableKeyAudioFeedback", 0)) with { Extra = true, Group = Groups.Input };
        yield return registry.Values("windows-foldertype", "Folders open without a second look", "Windows stops guessing if a folder holds music or pictures, so full folders like Downloads open faster", false, null, (@"Software\Classes\Local Settings\Software\Microsoft\Windows\Shell\Bags\AllFolders\Shell", "FolderType", "NotSpecified")) with { Extra = true, Group = Groups.Look, After = After.Explorer, Gain = Gain.Low };
        yield return ClassicMenu(registry);
        yield return registry.Values("windows-clipboard", "Clipboard history", "Windows+V shows the last things you copied", false, null, (@"Software\Microsoft\Clipboard", "EnableClipboardHistory", 1)) with { Extra = true, Group = Groups.Look };
        yield return registry.Values("windows-printer", "Windows keeps your printer", "The default printer no longer changes to the last one you used", false, null, (@"Software\Microsoft\Windows NT\CurrentVersion\Windows", "LegacyDefaultPrinterMode", 1)) with { Extra = true, Group = Groups.Look };
        yield return registry.Values("windows-wallpaper", "Sharper wallpaper", "Windows stops squeezing your picture. Set your wallpaper again after.", false, null, (@"Control Panel\Desktop", "JPEGImportQuality", 100)) with { Extra = true, Group = Groups.Look };
        yield return registry.Values("windows-numlock", "Num Lock on when you sign in", "The number pad types numbers right away", false, null, (@"Control Panel\Keyboard", "InitialKeyboardIndicators", "2")) with { Extra = true, Group = Groups.Input, After = After.SignOut };
        yield return registry.Values("windows-adid", "No advertising ID", "Apps can no longer follow you to show ads", false, null, (Current + @"\AdvertisingInfo", "Enabled", 0)) with { Extra = true, Group = Groups.Privacy };
        yield return registry.Values("windows-languagelist", "Websites can't read your languages", "Stops sites from seeing your language list", false, null, (@"Control Panel\International\User Profile", "HttpAcceptLanguageOptOut", 1)) with { Extra = true, Group = Groups.Privacy };
        yield return registry.Values("windows-tailored", "No tailored ads and tips", "Microsoft no longer uses your diagnostic data for offers", false, null, (Current + @"\Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", 0)) with { Extra = true, Group = Groups.Privacy };
        yield return registry.Values("windows-feedback", "No feedback questions", "Windows stops asking what you think of it", false, null, (@"Software\Microsoft\Siuf\Rules", "NumberOfSIUFInPeriod", 0)) with { Extra = true, Group = Groups.Privacy };
        yield return registry.Values("windows-typingdata", "No typing data to Microsoft", "Stops sending samples of what you type", false, null, (@"Software\Microsoft\Input\TIPC", "Enabled", 0)) with { Extra = true, Group = Groups.Privacy };
        yield return registry.Values("windows-dictionary", "No personal typing dictionary", "Windows stops learning your words and contacts", false, null, (@"Software\Microsoft\InputPersonalization", "RestrictImplicitInkCollection", 1), (@"Software\Microsoft\InputPersonalization", "RestrictImplicitTextCollection", 1), (@"Software\Microsoft\InputPersonalization\TrainedDataStore", "HarvestContacts", 0)) with { Extra = true, Group = Groups.Privacy };
        yield return registry.Values("windows-speech", "No online speech recognition", "Your voice is no longer sent to Microsoft. Voice typing stops working.", false, null, (@"Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy", "HasAccepted", 0)) with { Extra = true, Group = Groups.Privacy };
        yield return registry.Values("windows-storagesense", "Windows cleans up by itself", "Deletes temporary files when your drive gets full", false, null, (Current + @"\StorageSense\Parameters\StoragePolicy", "01", 1)) with { Extra = true, Group = Groups.Clean };
        yield return registry.Values("windows-deny-location", "Apps can't use your location", "For apps from the Microsoft Store. Turn it back on if one of them needs it.", false, null, (Consent + "location", "Value", "Deny")) with { Extra = true, Group = Groups.Privacy };
        yield return registry.Values("windows-deny-contacts", "Apps can't use your contacts", "For apps from the Microsoft Store. Turn it back on if one of them needs it.", false, null, (Consent + "contacts", "Value", "Deny")) with { Extra = true, Group = Groups.Privacy };
        yield return registry.Values("windows-deny-calendar", "Apps can't use your calendar", "For apps from the Microsoft Store. Turn it back on if one of them needs it.", false, null, (Consent + "appointments", "Value", "Deny")) with { Extra = true, Group = Groups.Privacy };
        yield return registry.Values("windows-deny-calls", "Apps can't use phone calls", "For apps from the Microsoft Store. Turn it back on if one of them needs it.", false, null, (Consent + "phoneCall", "Value", "Deny")) with { Extra = true, Group = Groups.Privacy };
        yield return registry.Values("windows-deny-callhistory", "Apps can't use your call history", "For apps from the Microsoft Store. Turn it back on if one of them needs it.", false, null, (Consent + "phoneCallHistory", "Value", "Deny")) with { Extra = true, Group = Groups.Privacy };
        yield return registry.Values("windows-deny-email", "Apps can't use your email", "For apps from the Microsoft Store. Turn it back on if one of them needs it.", false, null, (Consent + "email", "Value", "Deny")) with { Extra = true, Group = Groups.Privacy };
        yield return registry.Values("windows-deny-messages", "Apps can't use your text messages", "For apps from the Microsoft Store. Turn it back on if one of them needs it.", false, null, (Consent + "chat", "Value", "Deny")) with { Extra = true, Group = Groups.Privacy };
        yield return registry.Values("windows-deny-tasks", "Apps can't use your tasks", "For apps from the Microsoft Store. Turn it back on if one of them needs it.", false, null, (Consent + "userDataTasks", "Value", "Deny")) with { Extra = true, Group = Groups.Privacy };
        yield return registry.Values("windows-deny-account", "Apps can't use your name and picture", "For apps from the Microsoft Store. Turn it back on if one of them needs it.", false, null, (Consent + "userAccountInformation", "Value", "Deny")) with { Extra = true, Group = Groups.Privacy };
        yield return registry.Values("windows-deny-appinfo", "Apps can't use other apps on your PC", "For apps from the Microsoft Store. Turn it back on if one of them needs it.", false, null, (Consent + "appDiagnostics", "Value", "Deny")) with { Extra = true, Group = Groups.Privacy };
        yield return registry.Values("windows-deny-notifications", "Apps can't use your notifications", "For apps from the Microsoft Store. Turn it back on if one of them needs it.", false, null, (Consent + "userNotificationListener", "Value", "Deny")) with { Extra = true, Group = Groups.Privacy };
        yield return registry.Values("windows-deny-radios", "Apps can't use Bluetooth and Wi-Fi switches", "For apps from the Microsoft Store. Turn it back on if one of them needs it.", false, null, (Consent + "radios", "Value", "Deny")) with { Extra = true, Group = Groups.Privacy };
    }

    private static Fix ClassicMenu(RegistryArea registry)
    {
        const string menu = @"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}";
        const string server = menu + @"\InprocServer32";
        return new Fix("windows-classicmenu", "Full right-click menu", "Shows every option at once, without Show more options",
            () => registry.Get(server, "") is string,
            () => registry.Has(menu) ? "kept" : RegistryArea.Missing,
            () => RegistryArea.Try(() => registry.Set(server, "", "", Microsoft.Win32.RegistryValueKind.String)),
            old => RegistryArea.Try(() =>
            {
                if (old == RegistryArea.Missing)
                    registry.DeleteFolder(menu);
                else
                    registry.Delete(server, "");
            })) with { Extra = true, Group = Groups.Look, After = After.Explorer };
    }

    internal static void Tell()
    {
        if (Interlocked.Exchange(ref _telling, 1) == 1)
            return;
        Task.Run(async () =>
        {
            await Task.Delay(300);
            _telling = 0;
            SendMessageTimeout(0xFFFF, 0x1A, IntPtr.Zero, "TraySettings", 2, 200, out _);
            SendMessageTimeout(0xFFFF, 0x1A, IntPtr.Zero, "ImmersiveColorSet", 2, 200, out _);
            SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
        });
    }

    [DllImport("shell32.dll")]
    private static extern void SHChangeNotify(int kind, uint flags, IntPtr first, IntPtr second);

    [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW", CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessageTimeout(IntPtr window, uint message, IntPtr wide, string data, uint flags, uint time, out IntPtr result);
}
