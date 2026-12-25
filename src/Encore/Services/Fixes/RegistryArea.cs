using System.IO;
using System.Security;
using Microsoft.Win32;

namespace Encore.Services;

public sealed class RegistryArea(string root = "", RegistryKey? hive = null)
{
    private readonly RegistryKey _hive = hive ?? Registry.CurrentUser;

    public const string Missing = "-";

    private const string DirectX = @"Software\Microsoft\DirectX\UserGpuPreferences";

    public object? Get(string path, string name)
    {
        using var key = _hive.OpenSubKey(root + path);
        return key?.GetValue(name);
    }

    public IReadOnlyList<string> Names(string path)
    {
        using var key = _hive.OpenSubKey(root + path);
        return key?.GetValueNames() ?? [];
    }

    public void Set(string path, string name, object value, RegistryValueKind kind)
    {
        using var key = _hive.CreateSubKey(root + path);
        key.SetValue(name, value, kind);
    }

    public void Delete(string path, string name)
    {
        using var key = _hive.OpenSubKey(root + path, true);
        key?.DeleteValue(name, false);
    }

    public void DeleteFolder(string path) => _hive.DeleteSubKeyTree(root + path, false);

    public IReadOnlyList<string> Folders(string path)
    {
        using var key = _hive.OpenSubKey(root + path);
        return key?.GetSubKeyNames() ?? [];
    }

    public bool Has(string path)
    {
        using var key = _hive.OpenSubKey(root + path);
        return key is not null;
    }

    public Fix Values(string key, string title, string detail, bool doneWhenMissing, Action? after, params (string Path, string Name, object Wanted)[] values) => new(key, title, detail,
        () => values.All(value => Get(value.Path, value.Name) is { } now ? now.Equals(value.Wanted) : doneWhenMissing),
        () => string.Join('|', values.Select(value => Pack(Get(value.Path, value.Name)))),
        () => Try(() =>
        {
            foreach (var (path, name, wanted) in values)
                Set(path, name, wanted, wanted is int ? RegistryValueKind.DWord : RegistryValueKind.String);
            after?.Invoke();
        }),
        old => Try(() =>
        {
            foreach (var ((path, name, wanted), before) in values.Zip(old.Split('|')))
            {
                if (Get(path, name)?.Equals(wanted) != true)
                    continue;
                if (before == Missing)
                    Delete(path, name);
                else if (before[0] == 'i')
                    Set(path, name, int.Parse(before[1..]), RegistryValueKind.DWord);
                else
                    Set(path, name, Uri.UnescapeDataString(before[1..]), RegistryValueKind.String);
            }
            after?.Invoke();
        }));

    public Fix Word(string key, string title, string detail, string path, string name, string word)
    {
        List<string> Words() => (Get(path, name) as string ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
        void Save(List<string> words)
        {
            if (words.All(item => item == "~"))
                Delete(path, name);
            else
                Set(path, name, string.Join(' ', words), RegistryValueKind.String);
        }
        return new Fix(key, title, detail,
            () => Words().Contains(word),
            () => "",
            () => Try(() => Save(Words() is { Count: > 0 } words ? [.. words, word] : ["~", word])),
            _ => Try(() => Save(Words().Where(item => item != word).ToList())));
    }

    private static string Pack(object? value) => value switch
    {
        int number => "i" + number,
        string text => "s" + Uri.EscapeDataString(text),
        _ => Missing
    };

    public Fix Number(string key, string title, string detail, string path, string name, int wanted, bool doneWhenMissing, Action? after = null) => new(key, title, detail,
        () => Get(path, name) is int now ? now == wanted : doneWhenMissing,
        () => Get(path, name) is int now ? now.ToString() : Missing,
        () => Try(() =>
        {
            Set(path, name, wanted, RegistryValueKind.DWord);
            after?.Invoke();
        }),
        old => Try(() =>
        {
            if (Get(path, name) is not int now || now != wanted)
                return;
            if (int.TryParse(old, out var before))
                Set(path, name, before, RegistryValueKind.DWord);
            else
                Delete(path, name);
            after?.Invoke();
        }));

    public Fix Graphics(string key, string title, string detail, string name, string part, string wanted) => new(key, title, detail,
        () => Parts(name).Contains($"{part}={wanted}"),
        () => Parts(name).FirstOrDefault(entry => entry.StartsWith(part + "=")) ?? Missing,
        () => Try(() => SaveParts(name, [.. Parts(name).Where(entry => !entry.StartsWith(part + "=")), $"{part}={wanted}"])),
        old => Try(() =>
        {
            if (!Parts(name).Contains($"{part}={wanted}"))
                return;
            var rest = Parts(name).Where(entry => !entry.StartsWith(part + "=")).ToList();
            if (old != Missing)
                rest.Add(old);
            if (rest.Count > 0)
                SaveParts(name, rest);
            else
                Delete(DirectX, name);
        }));

    public static Task<string?> Try(Action action)
    {
        try
        {
            action();
            return Task.FromResult<string?>(null);
        }
        catch (Exception error) when (error is UnauthorizedAccessException or IOException or SecurityException)
        {
            return Task.FromResult<string?>("Windows didn't allow the change.");
        }
    }

    private List<string> Parts(string name) => (Get(DirectX, name) as string ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries).ToList();

    private void SaveParts(string name, IEnumerable<string> parts) => Set(DirectX, name, string.Concat(parts.Select(part => part + ";")), RegistryValueKind.String);
}
