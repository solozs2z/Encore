using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace Encore.Services;

public static class Shell
{
    public static async Task<string> ReadAsync(string program, string arguments, int seconds = 40)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo(program, arguments)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = program == "powershell.exe" ? Encoding.UTF8 : null
            })!;
            var output = process.StandardOutput.ReadToEndAsync();
            var problems = process.StandardError.ReadToEndAsync();
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(seconds));
            try
            {
                await process.WaitForExitAsync(limit.Token);
            }
            catch (OperationCanceledException)
            {
                process.Kill(true);
                return "This took too long, so it was stopped.";
            }
            var text = (await output).Trim();
            return text.Length > 0 ? text : (await problems).Trim();
        }
        catch (Win32Exception)
        {
            return "Windows couldn't start this.";
        }
    }

    public static async Task<string> ScriptAsync(string script, int seconds = 40)
    {
        var code = Convert.ToBase64String(Encoding.Unicode.GetBytes("$ProgressPreference='SilentlyContinue';$ErrorActionPreference='SilentlyContinue';[Console]::OutputEncoding=[Text.Encoding]::UTF8;" + script));
        var text = await ReadAsync("powershell.exe", "-NoProfile -NonInteractive -EncodedCommand " + code, seconds);
        return text.Length > 0 ? text : "Nothing found.";
    }

    public static string Open(string target, string arguments = "")
    {
        try
        {
            Process.Start(new ProcessStartInfo(target, arguments) { UseShellExecute = true })?.Dispose();
            return "";
        }
        catch (Win32Exception)
        {
            return "Windows couldn't open this.";
        }
    }

    public static string OpenAsAdministrator(string command)
    {
        try
        {
            Process.Start(new ProcessStartInfo("cmd.exe", "/k " + command) { UseShellExecute = true, Verb = "runas" })?.Dispose();
            return "It's running in the black window. Close that window when it's done.";
        }
        catch (Win32Exception)
        {
            return "Windows needs your permission for this one.";
        }
    }
}
