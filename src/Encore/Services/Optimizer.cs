using System.IO;
using System.Text.Json;
using Encore.Core;

namespace Encore.Services;

public sealed class Optimizer
{
    private readonly string _path;
    private readonly Lazy<IReadOnlyList<Fix>> _fixes;
    private readonly Dictionary<string, string> _journal;
    private readonly Func<string, DriverResult> _run;
    private readonly Func<IReadOnlyList<string>, Task<IReadOnlyList<DriverResult>>> _runAsAdministrator;

    public Optimizer(IEnumerable<Fix> fixes, string? path = null,
        Func<string, DriverResult>? run = null, Func<IReadOnlyList<string>, Task<IReadOnlyList<DriverResult>>>? runAsAdministrator = null)
    {
        _path = path ?? Path.Combine(SettingsStore.Folder, "optimizer.json");
        _run = run ?? SystemOrders.Run;
        _runAsAdministrator = runAsAdministrator ?? SystemOrders.RunAsAdministratorAsync;
        _journal = Load();
        if (_journal.Remove("driver", out var old))
            _journal.TryAdd("nvidia-power", old);
        _fixes = new Lazy<IReadOnlyList<Fix>>(() => fixes.ToList());
    }

    public event Action? Changed;

    public IReadOnlyList<Fix> Fixes => _fixes.Value;

    public IReadOnlyCollection<string> Turned => _journal.Keys;

    public bool CanUndo => _journal.Count > 0;

    public bool CanUndoFix(string key) => _journal.ContainsKey(key);

    public IReadOnlyList<(Fix Fix, FixState State)> Check(bool everything = false) => Fixes
        .Where(fix => (everything || !fix.Extra || _journal.ContainsKey(fix.Key)) && fix.Applies())
        .Select(fix => (fix, fix.Done() ? FixState.Done : FixState.Ready))
        .ToList();

    public async Task<IReadOnlyList<string>> ApplyAsync(IEnumerable<string> keys)
    {
        var problems = new List<string>();
        var orders = new List<(Fix Fix, bool Fresh)>();
        foreach (var fix in Fixes.Where(fix => keys.Contains(fix.Key)).ToList())
        {
            if (!fix.Applies() || fix.Done())
                continue;
            var fresh = _journal.TryAdd(fix.Key, fix.Remember());
            if (!Save())
            {
                if (fresh)
                    _journal.Remove(fix.Key);
                problems.Add($"{fix.Title}: couldn't write the undo file, so nothing was changed.");
                continue;
            }
            if (fix.Order is not null)
            {
                orders.Add((fix, fresh));
                continue;
            }
            Settle(fix, await fix.Apply(), fresh, problems);
        }
        var results = await RunAsync(orders.Select(entry => entry.Fix.Order!).ToList());
        foreach (var ((fix, fresh), problem) in orders.Zip(results))
            Settle(fix, problem, fresh, problems);
        Changed?.Invoke();
        return problems;
    }

    public async Task<IReadOnlyList<string>> UndoAsync(IEnumerable<string>? keys = null)
    {
        var problems = new List<string>();
        var orders = new List<Fix>();
        foreach (var fix in Fixes.Reverse().Where(fix => _journal.ContainsKey(fix.Key) && (keys is null || keys.Contains(fix.Key))).ToList())
        {
            if (fix.UndoOrder is not null)
            {
                orders.Add(fix);
                continue;
            }
            Forget(fix, await fix.Undo(_journal[fix.Key]), problems);
        }
        var results = await RunAsync(orders.Select(fix => fix.UndoOrder!(_journal[fix.Key])).ToList());
        foreach (var (fix, problem) in orders.Zip(results))
            Forget(fix, problem, problems);
        Save();
        Changed?.Invoke();
        return problems;
    }

    private async Task<IReadOnlyList<string?>> RunAsync(IReadOnlyList<string> orders)
    {
        var results = await Task.Run(() => orders.Select(_run).ToArray());
        var refused = Enumerable.Range(0, orders.Count).Where(index => results[index] == DriverResult.NeedsAdministrator).ToList();
        if (refused.Count > 0)
        {
            var again = await _runAsAdministrator(refused.Select(index => orders[index]).ToList());
            for (var i = 0; i < refused.Count; i++)
                results[refused[i]] = again[i];
        }
        return results.Select(result => result switch
        {
            DriverResult.Done => null,
            DriverResult.NeedsAdministrator => "Windows needs your permission for this one.",
            _ => "it wasn't accepted, so nothing changed."
        }).ToList();
    }

    private void Settle(Fix fix, string? problem, bool fresh, List<string> problems)
    {
        if (problem is null)
            return;
        if (fresh)
            _journal.Remove(fix.Key);
        Save();
        problems.Add($"{fix.Title}: {problem}");
    }

    private void Forget(Fix fix, string? problem, List<string> problems)
    {
        if (problem is null)
            _journal.Remove(fix.Key);
        else
            problems.Add($"{fix.Title}: {problem}");
    }

    private Dictionary<string, string> Load()
    {
        try
        {
            return File.Exists(_path) ? JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(_path)) ?? [] : [];
        }
        catch (Exception error) when (error is IOException or JsonException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private bool Save()
    {
        try
        {
            File.WriteAllText(_path + ".tmp", JsonSerializer.Serialize(_journal));
            File.Move(_path + ".tmp", _path, true);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
