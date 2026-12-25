using System.Windows.Threading;
using Encore.Services;
using Encore.Theming;
using Microsoft.Win32;

namespace Encore.Core;

public sealed class Runtime
{
    private (int? Game, DateTimeOffset Start) _since = (null, DateTimeOffset.Now);

    private Runtime(Dispatcher dispatcher)
    {
        Current = this;
        Store = new SettingsStore();
        Motion.Reduced = Settings.Look.ReduceMotion;
        Settings.Look.PropertyChanged += (_, _) => Motion.Reduced = Settings.Look.ReduceMotion;
        Theme = new ThemeManager(Settings.Look);
        Sounds = new Sounds(Settings.Sound);
        Footprint.Apply(Settings.Focus.OwnUsage);
        Settings.Focus.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(FocusOptions.OwnUsage))
                Footprint.Apply(Settings.Focus.OwnUsage);
        };
        Game = new GameTracker(Settings.Focus);
        Capture = new GameCapture(Game);
        Focus = new FocusService(Settings.Focus, Game);
        Optimizer = new Optimizer(Fixes(Settings.Focus));
        FrameTest = new FrameTest(dispatcher, Capture, Game);
        Home = new HomeWindow(this);
        Discord = new DiscordPresence(Settings.Discord, Presence);
        Game.Changed += Discord.Refresh;
        Focus.Changed += Discord.Refresh;
        Optimizer.Changed += Discord.Refresh;
        Home.IsVisibleChanged += (_, _) => Discord.Refresh();
    }

    public static Runtime Current { get; private set; } = null!;

    public SettingsStore Store { get; }
    public EncoreSettings Settings => Store.Current;
    public ThemeManager Theme { get; }
    public Sounds Sounds { get; }
    public GameTracker Game { get; }
    public GameCapture Capture { get; }
    public FocusService Focus { get; }
    public Optimizer Optimizer { get; }
    public FrameTest FrameTest { get; }
    public HomeWindow Home { get; }
    public DiscordPresence Discord { get; }

    public static Runtime Start(Dispatcher dispatcher, bool quiet = false)
    {
        var runtime = new Runtime(dispatcher);
        runtime.Sounds.Listen();
        runtime.Game.Start();
        runtime.Discord.Start();
        if (!quiet)
            runtime.Home.Open();
        return runtime;
    }

    public void OpenMenu() => Home.Open();

    public void Stop()
    {
        Discord.Stop();
        Focus.Restore();
        Store.Save();
    }

    private Presence? Presence()
    {
        if (Game.Open is null && !Home.IsVisible)
            return null;
        if (_since.Game != Game.Open?.ProcessId)
            _since = (Game.Open?.ProcessId, DateTimeOffset.Now);
        var count = Optimizer.Turned.Count;
        return new Presence(
            Game.Open is not { } game ? "Tuning a PC" : Settings.Discord.ShowGame ? $"Playing {GameLibrary.TitleOf(game)}" : "In a game",
            Focus.Boosted is not null ? "Boost is on" : count == 1 ? "1 optimization on" : $"{count} optimizations on",
            _since.Start);
    }

    private static IEnumerable<Fix> Fixes(FocusOptions focus)
    {
        var user = new RegistryArea();
        var machine = new RegistryArea(hive: Registry.LocalMachine);
        IEnumerable<Fix>[] kinds =
        [
            [BoostFix.Create(focus)],
            WindowsFixes.Create(user),
            PowerFixes.Create(PowerPlan.Used),
            InputFixes.Create(new Native.InputSettings()),
            DriverFixes.Create(),
            GameFixes.Create(user, focus.AddedGames),
            TweakFixes.Create(user),
            MachineFixes.Create(machine),
            ListedFixes.Create(user, machine),
            TaskFixes.Create(),
            AppFixes.Create(user)
        ];
        return kinds.SelectMany(kind => kind);
    }
}
