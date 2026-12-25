namespace Encore.Services;

public sealed record Tool(string Key, string Title, string Detail, string Group)
{
    public bool Safe { get; init; } = true;
    public Gain Gain { get; init; }
    public After After { get; init; }
    public Fix? Fix { get; init; }
    public Func<Task<string>>? Run { get; init; }
    public string Button { get; init; } = "Run";
    public string? Question { get; init; }
    public Func<bool> Applies { get; init; } = () => true;

    public static Tool From(Fix fix) => new(fix.Key, fix.Title, fix.Detail, fix.Group)
    {
        Safe = fix.Safe,
        Gain = fix.Gain,
        After = fix.After,
        Fix = fix,
        Applies = fix.Applies
    };
}
