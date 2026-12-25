using System.IO;
using System.Security;
using System.Security.Principal;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Encore.Services;

public sealed record ListedValue(bool Machine, string Path, string Name, object Wanted);

public sealed record ListedSwitch(string Key, string Title, string Detail, string Group, IReadOnlyList<ListedValue> Values, IReadOnlyList<string> Options)
{
    public bool Has(string option) => Options.Contains(option);

    public string? After(string option) => Options.FirstOrDefault(item => item.StartsWith(option + "="))?[(option.Length + 1)..];
}

public static partial class ListedFixes
{
    public const string Order = "listed";

    private const string On = "on";
    private const string List = "Encore.Assets.Switches.txt";

    private static readonly Dictionary<string, string> Places = new()
    {
        ["{now}"] = @"Software\Microsoft\Windows\CurrentVersion",
        ["{adv}"] = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced",
        ["{rules}"] = @"Software\Microsoft\Windows\CurrentVersion\Policies",
        ["{win}"] = @"SOFTWARE\Policies\Microsoft\Windows",
        ["{ms}"] = @"SOFTWARE\Policies\Microsoft",
        ["{edge}"] = @"SOFTWARE\Policies\Microsoft\Edge",
        ["{chrome}"] = @"SOFTWARE\Policies\Google\Chrome",
        ["{brave}"] = @"SOFTWARE\Policies\BraveSoftware\Brave",
        ["{consent}"] = @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore"
    };

    private static readonly Lazy<IReadOnlyList<ListedSwitch>> Read = new(() =>
    {
        using var stream = typeof(ListedFixes).Assembly.GetManifestResourceStream(List)!;
        using var reader = new StreamReader(stream);
        return Parse(reader.ReadToEnd());
    });

    private static readonly Lazy<Dictionary<string, ListedSwitch>> ByKey = new(() => Read.Value.ToDictionary(item => item.Key));

    public static IReadOnlyList<ListedSwitch> All => Read.Value;

    public static string Me { get; } = WindowsIdentity.GetCurrent().User!.Value;

    public static IEnumerable<Fix> Create(RegistryArea user, RegistryArea machine) => All.Select(item => new Fix("listed-" + item.Key, item.Title, item.Detail,
        () => item.Values.All(value => Now(value, user, machine) is { } now ? now.Equals(value.Wanted) : item.Has("default")),
        () => string.Join(',', item.Values.Select(value => Pack(Now(value, user, machine)))),
        () => Task.FromResult<string?>(null),
        _ => Task.FromResult<string?>(null))
    {
        Extra = true,
        Group = item.Group,
        Safe = !item.Has("unsafe"),
        Gain = item.Has("high") ? Gain.High : item.Has("medium") ? Gain.Medium : item.Has("low") ? Gain.Low : Gain.None,
        After = item.Has("explorer") ? After.Explorer : item.Has("signout") ? After.SignOut : item.Has("restart") ? After.Restart : After.Nothing,
        Applies = () => Applies(item, user, machine),
        Order = $"{Order}:{item.Key}:{On}",
        UndoOrder = old => $"{Order}:{item.Key}:{old}"
    });

    public static bool Choose(string key, string choice, RegistryArea user, RegistryArea machine)
    {
        if (!ByKey.Value.TryGetValue(key, out var item))
            return false;
        if (choice == On)
        {
            foreach (var value in item.Values)
                Write(value, value.Wanted, user, machine);
        }
        else
        {
            var old = choice.Split(',');
            if (old.Length != item.Values.Count || old.Any(text => text != RegistryArea.Missing && Unpack(text) is null))
                return false;
            foreach (var (value, before) in item.Values.Zip(old))
                if (Equals(Now(value, user, machine), value.Wanted))
                    Write(value, Unpack(before), user, machine);
        }
        if (item.Has("tell") || item.Has("explorer"))
            TweakFixes.Tell();
        return true;
    }

    public static bool Matches(string key, string choice, RegistryArea user, RegistryArea machine)
    {
        if (!ByKey.Value.TryGetValue(key, out var item))
            return false;
        return choice == On
            ? item.Values.All(value => Equals(Now(value, user, machine), value.Wanted))
            : item.Values.All(value => !Equals(Now(value, user, machine), value.Wanted)) || string.Join(',', item.Values.Select(value => Pack(Now(value, user, machine)))) == choice;
    }

    public static RegistryArea UserArea(string account) => account == Me ? new RegistryArea() : new RegistryArea(account + "\\", Registry.Users);

    public static bool IsAccount(string text) => Account().IsMatch(text);

    public static IReadOnlyList<ListedSwitch> Parse(string text)
    {
        var found = new List<ListedSwitch>();
        var group = "";
        string[] shared = [];
        var suffix = "";
        foreach (var line in text.Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0))
        {
            if (line[0] == '#')
            {
                var head = line[1..].Split('|').Select(part => part.Trim()).ToArray();
                group = head[0];
                shared = head.Length > 1 ? head[1].Split(' ', StringSplitOptions.RemoveEmptyEntries) : [];
                suffix = head.Length > 2 ? " " + head[2] : "";
                continue;
            }
            var parts = line.Split('|').Select(part => part.Trim()).ToArray();
            if (parts.Length is < 4 or > 5)
                throw new InvalidDataException(line);
            string[] options = [.. shared, .. parts.Length == 5 ? parts[4].Split(' ', StringSplitOptions.RemoveEmptyEntries) : []];
            var detail = suffix.Length > 0 ? parts[2].TrimEnd('.') + "." + suffix : parts[2];
            found.Add(new ListedSwitch(parts[0], parts[1], detail, group, parts[3].Split(';').Select(value => ParseValue(value.Trim())).ToList(), options));
        }
        return found;
    }

    private static ListedValue ParseValue(string text)
    {
        var equals = text.IndexOf('=');
        var place = text[2..equals];
        foreach (var (name, path) in Places)
            place = place.Replace(name, path);
        var wanted = text[(equals + 1)..];
        var cut = place.LastIndexOf('\\');
        return new ListedValue(text[0] == 'M', place[..cut], place[(cut + 1)..], wanted[0] is '"' or '\'' ? wanted[1..^1] : int.Parse(wanted));
    }

    private static bool Applies(ListedSwitch item, RegistryArea user, RegistryArea machine)
    {
        if (item.After("app") is { } app && !Browsers.Has(app))
            return false;
        if (item.After("class") is { } type)
        {
            using var key = Registry.ClassesRoot.OpenSubKey(type.Contains('\\') ? type : @"CLSID\" + type) ?? Registry.ClassesRoot.OpenSubKey(@"PackagedCom\ClassIndex\" + type);
            if (key is null)
                return false;
        }
        if (item.After("machine") is { } place && !machine.Has(place))
            return false;
        return item.After("user") is not { } own || user.Has(own);
    }

    private static object? Now(ListedValue value, RegistryArea user, RegistryArea machine)
    {
        try
        {
            var found = (value.Machine ? machine : user).Get(value.Path, value.Name);
            return found is int or string ? found : null;
        }
        catch (Exception error) when (error is SecurityException or UnauthorizedAccessException or IOException)
        {
            return null;
        }
    }

    private static void Write(ListedValue value, object? wanted, RegistryArea user, RegistryArea machine)
    {
        var area = value.Machine ? machine : user;
        if (wanted is null)
            area.Delete(value.Path, value.Name);
        else
            area.Set(value.Path, value.Name, wanted, wanted is int ? RegistryValueKind.DWord : RegistryValueKind.String);
    }

    private static string Pack(object? value) => value switch
    {
        int number => "i" + number,
        string text => "s" + Uri.EscapeDataString(text),
        _ => RegistryArea.Missing
    };

    private static object? Unpack(string text) => text.Length == 0 ? null : text[0] switch
    {
        'i' when int.TryParse(text[1..], out var number) => number,
        's' => Uri.UnescapeDataString(text[1..]),
        _ => null
    };

    [GeneratedRegex(@"^S-1-(5-21|12-1)-[0-9-]+$")]
    private static partial Regex Account();
}
