using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using Encore.Controls;
using Encore.Core;
using Encore.Services;

namespace Encore.Menu;

public partial class BoostSection
{
    private const int ShownGames = 6;

    private readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromSeconds(2) };
    private TimeSpan _spent;
    private long _since;
    private bool _showAll;

    public BoostSection()
    {
        InitializeComponent();
        DataContext = Options;
        Own.ItemsSource = Enum.GetNames<OwnUsage>();
        Own.SelectedIndex = (int)Options.OwnUsage;
        _clock.Tick += (_, _) =>
        {
            ShowOwn();
            ShowState();
        };
        Loaded += async (_, _) =>
        {
            _since = 0;
            ShowOwn();
            ShowState();
            _clock.Start();
            await ShowGamesAsync();
            await ShowNvidiaAsync();
        };
        Unloaded += (_, _) => _clock.Stop();
    }

    private static FocusOptions Options => Runtime.Current.Settings.Focus;

    private void OnOwn(object sender, SelectionChangedEventArgs args)
    {
        if (Own.SelectedIndex < 0)
            return;
        Options.OwnUsage = (OwnUsage)Own.SelectedIndex;
        OwnNote.Text = Options.OwnUsage switch
        {
            OwnUsage.Full => "Everything is as smooth as it can be.",
            OwnUsage.Light => "Your game's graphics always go first, and Encore's own animations run at about 30 FPS.",
            _ => "Your game goes first for everything, and Encore's own animations run at about 20 FPS."
        };
    }

    private void ShowOwn()
    {
        using var own = Process.GetCurrentProcess();
        var spent = own.TotalProcessorTime;
        var now = Stopwatch.GetTimestamp();
        OwnNow.Text = _since == 0 ? "Measuring Encore"
            : $"Encore uses {(spent - _spent) / Stopwatch.GetElapsedTime(_since, now) / Environment.ProcessorCount:P1} of your processor and {own.PrivateMemorySize64 / 1048576d:0} MB of memory with this window open. It uses less from the tray.";
        (_spent, _since) = (spent, now);
    }

    private async Task ShowGamesAsync()
    {
        var added = Options.AddedGames;
        var found = await Task.Run(() => GameLibrary.All(added));
        Games.Children.Clear();
        var names = found.Select(game => game.Name).Distinct().OrderBy(name => Options.SkippedGames.Contains(name) ? 0 : 1).ToList();
        More.Visibility = names.Count > ShownGames ? Visibility.Visible : Visibility.Collapsed;
        More.Content = _showAll ? "Show fewer" : $"Show all {names.Count} games";
        foreach (var name in _showAll ? names : names.Take(ShownGames))
        {
            var toggle = new ToggleButton { IsChecked = !Options.SkippedGames.Contains(name) };
            toggle.Click += (_, _) => Options.SkippedGames = toggle.IsChecked == true
                ? Options.SkippedGames.Where(skipped => skipped != name).ToList()
                : [.. Options.SkippedGames, name];
            Games.Children.Add(new SettingRow { Header = name, Content = toggle });
        }
        if (found.Count == 0)
            Games.Children.Add(new TextBlock { Text = "No games found yet. Windows adds them after you open them once.", Style = (Style)FindResource("Text.Muted") });
    }

    private async void OnMore(object sender, RoutedEventArgs args)
    {
        _showAll = !_showAll;
        await ShowGamesAsync();
    }

    private void ShowState()
    {
        var game = Runtime.Current.Game.Open;
        Now.Text = !Options.Enabled ? "Off right now"
            : Runtime.Current.Focus.Boosted is { } name ? $"On now for {name}"
            : game is not null ? $"Turned off for {game.Name}"
            : "Waiting for you to open a game";
    }

    private async void OnAdd(object sender, RoutedEventArgs args)
    {
        var picker = new Microsoft.Win32.OpenFileDialog { Title = "Pick the game's program", Filter = "Programs|*.exe" };
        if (picker.ShowDialog(Window.GetWindow(this)) != true || Options.AddedGames.Contains(picker.FileName, StringComparer.OrdinalIgnoreCase))
            return;
        Options.AddedGames = [.. Options.AddedGames, picker.FileName];
        await ShowGamesAsync();
    }

    private async Task ShowNvidiaAsync(string note = "These work in every game. Restart a game after a change.")
    {
        var states = await Task.Run(NvidiaProfile.Read);
        NvidiaNote.Text = states is null ? "These switches need an NVIDIA graphics card. See Guides for AMD and Intel." : note;
        NvidiaRows.Children.Clear();
        foreach (var item in states is null ? [] : NvidiaProfile.Switches.Where(item => !item.Extra))
        {
            var toggle = new ToggleButton { IsChecked = states![item.Key] };
            toggle.Click += async (_, _) => await SwitchAsync(item, toggle.IsChecked == true);
            NvidiaRows.Children.Add(new SettingRow { Header = item.Title, Hint = item.Hint, Content = toggle });
        }
    }

    private async Task SwitchAsync(DriverSwitch item, bool on)
    {
        NvidiaRows.IsEnabled = false;
        var result = await Task.Run(() => NvidiaProfile.Set(item.Key, on));
        if (result == DriverResult.NeedsAdministrator)
            result = (await SystemOrders.RunAsAdministratorAsync([$"nvidia:{item.Key}:{(on ? "on" : "off")}"]))[0];
        await ShowNvidiaAsync(result switch
        {
            DriverResult.Done => "Saved. Restart the game to use it.",
            DriverResult.NeedsAdministrator => "Nothing changed. Windows needs your permission for this one.",
            _ => "The NVIDIA driver didn't accept that change."
        });
        NvidiaRows.IsEnabled = true;
    }
}
