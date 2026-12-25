using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Encore.Services;

public static class Autostart
{
    public const string Quiet = "--tray";

    private const string Name = "Encore";

    private static string Shortcut => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Encore.lnk");

    public static bool IsOn(RegistryArea user) => user.Get(StartupApps.Run, Name) is string && StartupApps.IsOn(user.Get(StartupApps.Approved + "Run", Name));

    public static bool Set(RegistryArea user, bool on, string program)
    {
        try
        {
            if (on)
                user.Set(StartupApps.Run, Name, Command(program), RegistryValueKind.String);
            else
                user.Delete(StartupApps.Run, Name);
            user.Delete(StartupApps.Approved + "Run", Name);
            return true;
        }
        catch (Exception error) when (error is UnauthorizedAccessException or IOException)
        {
            return false;
        }
    }

    public static void Follow(RegistryArea user, string program)
    {
        if (user.Get(StartupApps.Run, Name) is not string command || StartupApps.PathOf(command) is not null)
            return;
        try
        {
            user.Set(StartupApps.Run, Name, Command(program), RegistryValueKind.String);
        }
        catch (Exception error) when (error is UnauthorizedAccessException or IOException)
        {
        }
    }

    public static bool InStart(string? shortcut = null) => File.Exists(shortcut ?? Shortcut);

    public static bool SetStart(bool on, string program, string? shortcut = null)
    {
        shortcut ??= Shortcut;
        try
        {
            if (!on)
            {
                File.Delete(shortcut);
                return true;
            }
            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
            var link = shell.CreateShortcut(shortcut);
            link.TargetPath = program;
            link.WorkingDirectory = Path.GetDirectoryName(program);
            link.Save();
            Marshal.FinalReleaseComObject(link);
            Marshal.FinalReleaseComObject(shell);
            return true;
        }
        catch (Exception error) when (error is COMException or UnauthorizedAccessException or IOException)
        {
            return false;
        }
    }

    private static string Command(string program) => $"\"{program}\" {Quiet}";
}
