using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace Encore.Services;

public static class AppFixes
{
    private const string Now = @"Software\Microsoft\Windows\CurrentVersion\";
    private const string Notices = Now + @"Notifications\Settings";
    private const string Background = Now + "BackgroundAccessApplications";

    private static readonly string[] NotOffered = ["NotifyIconGenerated", "Windows.SystemToast.Suggested", "Windows.Defender", "Windows.SystemToast.SecurityAndMaintenance"];
    private static readonly string[] Needed = ["Microsoft.WindowsStore", "Microsoft.SecHealthUI", "Microsoft.DesktopAppInstaller", "NVIDIACorp", "Realtek", "AdvancedMicro", "AppUp.Intel"];

    public static IEnumerable<Fix> Create(RegistryArea registry)
    {
        var names = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);
        foreach (var id in registry.Folders(Notices).Where(id => !NotOffered.Any(id.StartsWith)))
        {
            if (NameOf(id) is not { } name || !names.Add(name))
                continue;
            yield return registry.Values("notice-" + Short(id), $"No notifications from {name}", "Its messages no longer pop up or make a sound", false, null, ($@"{Notices}\{id}", "Enabled", 0)) with
            {
                Extra = true,
                Group = Groups.Alerts
            };
        }
        names.Clear();
        foreach (var (family, name) in StoreApps.Families().Where(app => !Needed.Any(app.Family.Contains)))
        {
            if (!names.Add(name))
                continue;
            var place = $@"{Background}\{family}";
            yield return registry.Values("closed-" + Short(family), $"{name} stays closed", "It can't run or load anything until you open it", false, null, (place, "Disabled", 1), (place, "DisabledByUser", 1)) with
            {
                Extra = true,
                Group = Groups.Background,
                Gain = Gain.Low
            };
        }
    }

    public static string? NameOf(string id)
    {
        if (SHCreateItemFromParsingName(@"shell:AppsFolder\" + id, IntPtr.Zero, typeof(IShellItem).GUID, out var item) != 0)
            return null;
        try
        {
            return item.GetDisplayName(0, out var place) == 0 && Take(place) is { Length: > 1 } name && !name.Contains('!') ? name.Trim() : null;
        }
        finally
        {
            Marshal.ReleaseComObject(item);
        }
    }

    private static string? Take(IntPtr place)
    {
        var text = Marshal.PtrToStringUni(place);
        Marshal.FreeCoTaskMem(place);
        return text;
    }

    private static string Short(string id) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(id.ToLowerInvariant())))[..10];

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHCreateItemFromParsingName(string path, IntPtr context, [MarshalAs(UnmanagedType.LPStruct)] Guid type, out IShellItem item);

    [ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItem
    {
        [PreserveSig]
        int BindToHandler(IntPtr context, in Guid handler, in Guid type, out IntPtr result);

        [PreserveSig]
        int GetParent(out IntPtr parent);

        [PreserveSig]
        int GetDisplayName(uint kind, out IntPtr name);
    }
}
