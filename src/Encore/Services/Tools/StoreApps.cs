using System.IO;
using System.Runtime.InteropServices;
using Windows.ApplicationModel;
using Windows.Management.Deployment;

namespace Encore.Services;

public static class StoreApps
{
    private static readonly (string Name, string Title, string Detail)[] Known =
    [
        ("Clipchamp.Clipchamp", "Clipchamp", "A video editor from Microsoft"),
        ("Microsoft.BingNews", "News", "Microsoft's news app"),
        ("Microsoft.BingWeather", "Weather", "Microsoft's weather app"),
        ("Microsoft.BingSearch", "Bing search", "Adds Bing to Windows search"),
        ("Microsoft.GetHelp", "Get Help", "Microsoft's support chat"),
        ("Microsoft.Getstarted", "Tips", "Explains Windows"),
        ("Microsoft.MicrosoftOfficeHub", "Microsoft 365 Copilot", "Opens Office on the web. Word and Excel stay."),
        ("Microsoft.MicrosoftSolitaireCollection", "Solitaire", "Card games with ads"),
        ("Microsoft.MicrosoftStickyNotes", "Sticky Notes", "Notes on your desktop. Notes that aren't synced are lost."),
        ("Microsoft.OutlookForWindows", "New Outlook", "Microsoft's mail app"),
        ("Microsoft.windowscommunicationsapps", "Old Mail and Calendar", "No longer works"),
        ("Microsoft.People", "People", "An old address book"),
        ("Microsoft.PowerAutomateDesktop", "Power Automate", "Automates office work"),
        ("Microsoft.Todos", "Microsoft To Do", "A to-do list"),
        ("Microsoft.WindowsAlarms", "Clock", "Alarms and timers"),
        ("Microsoft.WindowsCamera", "Camera", "Takes pictures with your webcam"),
        ("Microsoft.WindowsFeedbackHub", "Feedback Hub", "Sends feedback to Microsoft"),
        ("Microsoft.WindowsMaps", "Maps", "Microsoft's old maps app"),
        ("Microsoft.WindowsSoundRecorder", "Sound Recorder", "Records your microphone"),
        ("Microsoft.YourPhone", "Phone Link", "Shows your phone on your PC"),
        ("MicrosoftWindows.CrossDevice", "Mobile devices", "Connects phones to Windows"),
        ("Microsoft.ZuneMusic", "Media Player", "Plays music and videos"),
        ("Microsoft.ZuneVideo", "Movies and TV", "Microsoft's old video store"),
        ("Microsoft.Windows.DevHome", "Dev Home", "For programmers. Microsoft stopped making it."),
        ("MicrosoftCorporationII.QuickAssist", "Quick Assist", "Lets someone help you from far away"),
        ("MicrosoftCorporationII.MicrosoftFamily", "Family Safety", "Rules for child accounts"),
        ("MSTeams", "Microsoft Teams", "Calls and chats for work and school"),
        ("Microsoft.Copilot", "Copilot", "Microsoft's assistant"),
        ("Microsoft.SkypeApp", "Skype", "No longer works"),
        ("Microsoft.Microsoft3DViewer", "3D Viewer", "Shows 3D files"),
        ("Microsoft.MixedReality.Portal", "Mixed Reality Portal", "For old Windows VR headsets"),
        ("Microsoft.Office.OneNote", "Old OneNote", "Replaced by the normal OneNote"),
        ("Microsoft.XboxSpeechToTextOverlay", "Xbox speech to text", "Turns Xbox party chat into text"),
        ("Microsoft.549981C3F5F10", "Cortana", "No longer works"),
        ("7EE7776C.LinkedInforWindows", "LinkedIn", "Opens the LinkedIn website"),
        ("BytedancePte.Ltd.TikTok", "TikTok", "You can still watch it in your browser"),
        ("Microsoft.Wallet", "Wallet", "An old payment app"),
        ("Microsoft.Print3D", "Print 3D", "Sends models to a 3D printer"),
        ("king.com.CandyCrushSaga", "Candy Crush", "A game that some PCs come with"),
        ("Disney.37853FC22B2CE", "Disney+", "You can still watch it in your browser"),
        ("MicrosoftWindows.Client.WebExperience", "Widgets", "News and weather in a side panel"),
        ("Microsoft.WidgetsPlatformRuntime", "Widgets helper", "Only needed for widgets"),
        ("Microsoft.StartExperiencesApp", "Microsoft Start", "The news feed behind widgets"),
        ("Microsoft.GamingApp", "Xbox app", "You need it for Game Pass games"),
        ("Microsoft.XboxGamingOverlay", "Game Bar", "Windows+G and its recorder stop working. Some games may show a message about a missing link."),
        ("Microsoft.WindowsCalculator", "Calculator", "Windows has no other calculator"),
        ("Microsoft.Windows.Photos", "Photos", "Pictures open in another app"),
        ("Microsoft.Paint", "Paint", "Microsoft's drawing app"),
        ("Microsoft.MicrosoftPCManager", "Microsoft PC Manager", "Microsoft's own cleaning app"),
        ("Microsoft.RawImageExtension", "Raw pictures", "Shows pictures from cameras in File Explorer"),
        ("Microsoft.MPEG2VideoExtension", "MPEG-2 video", "Only for DVDs and very old videos"),
        ("SpotifyAB.SpotifyMusic", "Spotify", "The version from the Microsoft Store"),
        ("4DF9E0F8.Netflix", "Netflix", "You can still watch it in your browser"),
        ("AmazonVideo.PrimeVideo", "Prime Video", "You can still watch it in your browser"),
        ("Facebook.Facebook", "Facebook", "Opens the Facebook website"),
        ("Facebook.InstagramBeta", "Instagram", "Opens the Instagram website"),
        ("5319275A.WhatsAppDesktop", "WhatsApp", "Your chats stay on your phone"),
        ("McAfeeWPSSparsePackage", "McAfee offers", "A helper for the McAfee trial"),
        ("DolbyLaboratories.DolbyAccess", "Dolby Access", "Settings for Dolby Atmos. Its sound stops."),
        ("Microsoft.RemoteDesktop", "Remote Desktop", "The old Store version")
    ];

    public static IReadOnlyList<(string Family, string Name)> Families()
    {
        try
        {
            return new PackageManager().FindPackagesForUser("")
                .Where(package => package is { IsFramework: false, IsResourcePackage: false, SignatureKind: PackageSignatureKind.Store })
                .Select(package => (package.Id.FamilyName, NameOf(package)))
                .Where(app => app.Item2.Length > 1)
                .ToList();
        }
        catch (Exception error) when (error is COMException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private static string NameOf(Package package)
    {
        try
        {
            return package.DisplayName.Trim();
        }
        catch (Exception error) when (error is COMException or IOException or ArgumentException)
        {
            return "";
        }
    }

    public static IEnumerable<Tool> Create()
    {
        HashSet<string> installed;
        try
        {
            installed = new PackageManager().FindPackagesForUser("").Select(package => package.Id.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception error) when (error is COMException or UnauthorizedAccessException)
        {
            return [];
        }
        return Known.Where(app => installed.Contains(app.Name)).Select(app => new Tool("app-" + app.Name, $"Remove {app.Title}", app.Detail.TrimEnd('.') + ". You can get it back from the Microsoft Store.", Groups.Apps)
        {
            Button = "Remove",
            Question = $"This removes {app.Title}. Click again to go on.",
            Run = () => RemoveAsync(app.Name, app.Title)
        });
    }

    private static async Task<string> RemoveAsync(string name, string title)
    {
        try
        {
            var manager = new PackageManager();
            foreach (var package in manager.FindPackagesForUser("").Where(package => package.Id.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).ToList())
                await manager.RemovePackageAsync(package.Id.FullName);
            return $"{title} is gone.";
        }
        catch (Exception error) when (error is COMException or UnauthorizedAccessException)
        {
            return $"Windows didn't let Encore remove {title}.";
        }
    }
}
