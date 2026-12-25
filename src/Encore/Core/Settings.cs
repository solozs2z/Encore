using CommunityToolkit.Mvvm.ComponentModel;

namespace Encore.Core;

public enum OwnUsage
{
    Full,
    Light,
    Lightest
}

public sealed partial class FocusOptions : ObservableObject
{
    [ObservableProperty] private bool _enabled;
    [ObservableProperty] private List<string> _apps = [];
    [ObservableProperty] private bool _strong;
    [ObservableProperty] private bool _highPerformance = true;
    [ObservableProperty] private OwnUsage _ownUsage;
    [ObservableProperty] private List<string> _addedGames = [];
    [ObservableProperty] private List<string> _skippedGames = [];
}

public sealed partial class LookOptions : ObservableObject
{
    [ObservableProperty] private string _theme = "";
    [ObservableProperty] private string _accent = "";
    [ObservableProperty] private double _ambience = 0.7;
    [ObservableProperty] private bool _reduceMotion;
    [ObservableProperty] private double _menuScale = 1;
}

public sealed partial class SoundOptions : ObservableObject
{
    [ObservableProperty] private bool _enabled = true;
    [ObservableProperty] private double _volume = 0.5;
}

public sealed partial class DiscordOptions : ObservableObject
{
    [ObservableProperty] private bool _enabled = true;
    [ObservableProperty] private bool _showGame = true;
}

public sealed class EncoreSettings
{
    public FocusOptions Focus { get; set; } = new();
    public LookOptions Look { get; set; } = new();
    public SoundOptions Sound { get; set; } = new();
    public DiscordOptions Discord { get; set; } = new();

    public IEnumerable<ObservableObject> Sections()
    {
        yield return Focus;
        yield return Look;
        yield return Sound;
        yield return Discord;
    }
}
