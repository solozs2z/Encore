namespace Encore.Services;

public static class DriverFixes
{
    public static IEnumerable<Fix> Create() => NvidiaProfile.Switches.Select(item => new Fix("nvidia-" + item.Key, item.Title, item.Hint,
        () => NvidiaProfile.Read() is { } states && states[item.Key],
        () => "",
        () => Task.FromResult<string?>(null),
        _ => Task.FromResult<string?>(null))
    {
        Applies = () => NvidiaProfile.Read() is not null && (!item.Rtx || Hardware.Current.Card.Contains("RTX")),
        Extra = item.Extra,
        Gain = item.Gain,
        Group = item.OneGame ? Groups.Games : Groups.Card,
        Suggested = item.Suggested,
        Order = $"nvidia:{item.Key}:on",
        UndoOrder = _ => $"nvidia:{item.Key}:off"
    });
}
