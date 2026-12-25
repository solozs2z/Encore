using System.ComponentModel;
using System.Diagnostics;
using System.Security;
using Encore.Native;
using Microsoft.Win32;

namespace Encore.Services;

public static class SystemOrders
{
    public const string Command = "--apply";

    private const int LongestCommand = 30000;

    private static string _account = ListedFixes.Me;

    public static DriverResult Run(string order)
    {
        try
        {
            return order.Split(':') switch
            {
                ["nvidia", var key, "on" or "off"] parts => NvidiaProfile.Set(key, parts[2] == "on"),
                [MachineFixes.Order, var key, var value] => MachineFixes.Choose(key, value, new RegistryArea(hive: Registry.LocalMachine)) ? DriverResult.Done : DriverResult.Failed,
                [ListedFixes.Order, var key, var value] => ListedFixes.Choose(key, value, ListedFixes.UserArea(_account), new RegistryArea(hive: Registry.LocalMachine)) ? DriverResult.Done : DriverResult.Failed,
                [TaskFixes.Order, var key, var state] => TaskFixes.Choose(key, state) ? DriverResult.Done : DriverResult.Failed,
                ["scheduling", var value] => CardScheduling.Choose(value) ? DriverResult.Done : DriverResult.Failed,
                _ => DriverResult.Failed
            };
        }
        catch (Exception error) when (error is UnauthorizedAccessException or SecurityException)
        {
            return DriverResult.NeedsAdministrator;
        }
    }

    public static int RunAll(IReadOnlyList<string> orders)
    {
        if (orders.Count == 0 || !ListedFixes.IsAccount(orders[0]))
            return orders.Count + 1;
        _account = orders[0];
        return orders.Skip(1).Count(order => Run(order) != DriverResult.Done);
    }

    private static bool Worked(string order) => order.Split(':') switch
    {
        ["nvidia", var key, var state] => NvidiaProfile.Read() is { } states && states.GetValueOrDefault(key) == (state == "on"),
        [MachineFixes.Order, var key, var value] => MachineFixes.Matches(key, value, new RegistryArea(hive: Registry.LocalMachine)),
        [ListedFixes.Order, var key, var value] => ListedFixes.Matches(key, value, ListedFixes.UserArea(_account), new RegistryArea(hive: Registry.LocalMachine)),
        [TaskFixes.Order, var key, var state] => TaskFixes.Matches(key, state),
        ["scheduling", var value] => (CardScheduling.Chosen?.ToString() ?? RegistryArea.Missing) == value,
        _ => false
    };

    public static async Task<IReadOnlyList<DriverResult>> RunAsAdministratorAsync(IReadOnlyList<string> orders)
    {
        var results = new List<DriverResult>();
        while (results.Count < orders.Count)
        {
            var length = 0;
            var part = orders.Skip(results.Count).TakeWhile(order => (length += order.Length + 1) < LongestCommand).ToList();
            results.AddRange(part.Count == 0 ? [DriverResult.Failed] : await RunPartAsync(part));
        }
        return results;
    }

    private static async Task<IReadOnlyList<DriverResult>> RunPartAsync(IReadOnlyList<string> orders)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo(Environment.ProcessPath!, $"{Command} {ListedFixes.Me} {string.Join(' ', orders)}") { UseShellExecute = true, Verb = "runas" });
            if (process is null)
                return orders.Select(_ => DriverResult.Failed).ToList();
            await process.WaitForExitAsync();
            NvidiaProfile.Forget();
            TaskFixes.Forget();
            var worked = process.ExitCode == 0;
            return await Task.Run(() => orders.Select(order => worked || Worked(order) ? DriverResult.Done : DriverResult.Failed).ToList());
        }
        catch (Win32Exception)
        {
            return orders.Select(_ => DriverResult.NeedsAdministrator).ToList();
        }
    }
}
