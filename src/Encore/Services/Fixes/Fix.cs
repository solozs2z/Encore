namespace Encore.Services;

public enum FixState
{
    Ready,
    Done
}

public enum Gain
{
    None,
    Low,
    Medium,
    High
}

public enum After
{
    Nothing,
    Explorer,
    SignOut,
    Restart
}

public static class Groups
{
    public const string Fps = "FPS";
    public const string Games = "Your games";
    public const string Card = "Graphics card";
    public const string Input = "Input";
    public const string Ping = "Ping";
    public const string Power = "Power";
    public const string Background = "Background";
    public const string Look = "Windows";
    public const string Taskbar = "Taskbar and Start";
    public const string Files = "File Explorer";
    public const string Menus = "Right-click menu";
    public const string Alerts = "Notifications";
    public const string Updates = "Updates";
    public const string Browsers = "Browsers";
    public const string Services = "Services";
    public const string Tasks = "Scheduled tasks";
    public const string Permissions = "App permissions";
    public const string Privacy = "Privacy";
    public const string Clean = "Clean up";
    public const string Tests = "Tests";
    public const string Repair = "Repair";
    public const string Apps = "Apps";
    public const string Shortcuts = "Shortcuts";

    public static IReadOnlyList<string> All { get; } = [Fps, Card, Games, Input, Ping, Power, Background, Services, Tasks, Updates, Look, Taskbar, Files, Menus, Alerts, Browsers, Privacy, Permissions, Clean, Tests, Repair, Apps, Shortcuts];
}

public sealed record Fix(
    string Key,
    string Title,
    string Detail,
    Func<bool> Done,
    Func<string> Remember,
    Func<Task<string?>> Apply,
    Func<string, Task<string?>> Undo)
{
    public Func<bool> Applies { get; init; } = () => true;
    public bool Suggested { get => field && !Extra; init; } = true;
    public bool Extra { get; init; }
    public bool Safe { get; init; } = true;
    public Gain Gain { get; init; }
    public After After { get; init; }
    public string Group { get; init; } = Groups.Fps;
    public string? Order { get; init; }
    public Func<string, string>? UndoOrder { get; init; }
}
