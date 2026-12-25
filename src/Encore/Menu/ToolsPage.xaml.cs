using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Encore.Core;
using Encore.Services;
using Encore.Theming;

namespace Encore.Menu;

public sealed record ToolGroup(string Name, int Count, string Icon, bool Gap = false);

public partial class ToolsPage
{
    private const string Everything = "All tools";

    private static readonly (string Name, Func<ToolItem, bool> Shows)[] Choices =
    [
        ("All", _ => true),
        ("Safe", item => item.Tool.Safe),
        ("Boosts", item => item.Tool.Gain >= Gain.Medium),
        ("Changed", item => item.CanUndo)
    ];

    private static readonly Dictionary<string, string> Icons = new()
    {
        [Picks.Playing.Name] = "CrosshairSimple", [Picks.Everyday.Name] = "House", [Groups.Fps] = "Gauge", [Groups.Card] = "GraphicsCard", [Groups.Games] = "GameController", [Groups.Input] = "Keyboard",
        [Groups.Ping] = "WifiHigh", [Groups.Power] = "Lightning", [Groups.Background] = "Stack", [Groups.Services] = "GearSix", [Groups.Tasks] = "Clock", [Groups.Updates] = "ArrowClockwise",
        [Groups.Look] = "WindowsLogo", [Groups.Taskbar] = "SquaresFour", [Groups.Files] = "FolderOpen", [Groups.Menus] = "Copy", [Groups.Alerts] = "ChatCircleDots", [Groups.Browsers] = "MagnifyingGlass",
        [Groups.Privacy] = "LockSimple", [Groups.Permissions] = "EyeSlash", [Groups.Clean] = "Broom", [Groups.Tests] = "Flask", [Groups.Repair] = "Wrench", [Groups.Apps] = "AppWindow", [Groups.Shortcuts] = "ArrowSquareOut"
    };

    private static readonly HashSet<string> Personal =
    [
        "quality", "capture", "mouse", "vrr", "transparency", "power-minimum", "nvidia-textures", "nvidia-sync",
        "nvidia-all-power", "nvidia-gl-sync", "nvidia-gl-threads", "nvidia-gl-textures", "windows-toasts", "windows-autohdr", "windows-shadows", "windows-startupdelay", "machine-faststart", "machine-powerlimit",
        "machine-storeapps", "machine-storeupdates", "machine-chromesaver", "machine-bravesaver", "machine-braveback", "machine-edgesleep", "machine-edgestart", "machine-edgeback", "machine-chromeback", "machine-service-edgeupdate", "machine-service-brave", "machine-service-AdobeARMservice", "machine-service-AdobeUpdateService",
        "listed-edge-cast", "listed-chrome-cast", "listed-brave-cast", "listed-edge-autoplay", "listed-chrome-autoplay", "listed-brave-autoplay", "listed-brave-wallet", "listed-brave-rewards"
    ];

    private readonly DispatcherTimer _asking = new() { Interval = TimeSpan.FromSeconds(4) };
    private IReadOnlyList<ToolItem> _items = [];
    private IReadOnlyList<ToolItem> _shown = [];
    private bool _busy;
    private string? _wanted;

    public ToolsPage()
    {
        InitializeComponent();
        Filters.ItemsSource = Choices.Select(choice => choice.Name).ToArray();
        Filters.SelectedIndex = 0;
        Note.Text = "Looking at your PC";
        TurnOn.Visibility = UndoAll.Visibility = Visibility.Collapsed;
        _asking.Tick += (_, _) => StopAsking();
        Loaded += async (_, _) =>
        {
            Optimizer.Changed += OnChanged;
            await LoadAsync();
        };
        Unloaded += (_, _) => Optimizer.Changed -= OnChanged;
    }

    private static Optimizer Optimizer => Runtime.Current.Optimizer;

    private string Group => (GroupList.SelectedItem as ToolGroup)?.Name ?? Everything;

    private PickList? Picked => Query.Text.Length > 0 ? null : Picks.All.FirstOrDefault(picks => picks.Name == Group);

    public void Pick(string group)
    {
        _wanted = group;
        if (GroupList.Items.Count == 0)
            return;
        Query.Text = "";
        Filters.SelectedIndex = 0;
        GroupList.SelectedItem = GroupList.Items.Cast<ToolGroup>().FirstOrDefault(item => item.Name == group) ?? GroupList.Items[0];
    }

    private async Task LoadAsync()
    {
        if (_items.Count == 0)
        {
            var tools = await Task.Run(() => Toolbox.Find(Optimizer));
            _items = tools.Select(tool => new ToolItem(tool, OnToggle, OnStart)).ToList();
            GroupList.ItemsSource = Picks.All.Select(picks => new ToolGroup(picks.Name, _items.Count(item => picks.Place(item.Tool.Key) >= 0), Icons[picks.Name]))
                .Append(new ToolGroup(Everything, _items.Count, "SquaresFour", true))
                .Concat(Groups.All.Select(name => new ToolGroup(name, _items.Count(item => item.Tool.Group == name), Icons[name])).Where(group => group.Count > 0))
                .ToList();
            Pick(_wanted ?? Picks.Playing.Name);
            Query.Tag = $"Search {_items.Count} tools";
        }
        await CheckAsync();
        Filter();
    }

    private async Task CheckAsync()
    {
        var states = await Task.Run(() => Optimizer.Check(true).ToDictionary(check => check.Fix.Key, check => check.State));
        foreach (var item in _items.Where(item => item.Tool.Fix is not null))
            item.Update(states.GetValueOrDefault(item.Tool.Key), Optimizer.CanUndoFix(item.Tool.Key));
        ShowButtons();
        if (Filters.SelectedIndex == Choices.Length - 1)
            Filter();
    }

    private void Filter()
    {
        var words = Query.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var choice = Choices[Math.Max(0, Filters.SelectedIndex)];
        var picks = Picked;
        var group = words.Length > 0 || Picks.All.Any(list => list.Name == Group) ? Everything : Group;
        _shown = _items.Where(item => (picks is not null ? picks.Place(item.Tool.Key) >= 0 : group == Everything || item.Tool.Group == group) && choice.Shows(item)
            && words.All(word => $"{item.Tool.Title} {item.Tool.Detail} {item.Tool.Group}".Contains(word, StringComparison.CurrentCultureIgnoreCase)))
            .OrderBy(item => item.Tool.Fix is null ? 1 : item.State == FixState.Done && !item.CanUndo ? 2 : 0)
            .ThenBy(item => picks?.Place(item.Tool.Key) ?? 0)
            .ThenByDescending(item => item.Tool.Gain)
            .ThenBy(item => item.Tool.Group == Groups.Games ? 1 : 0)
            .ToList();
        Rows.ItemsSource = _shown;
        Empty.Text = _items.Count > 0 && _shown.Count == 0 ? choice.Name == "Changed" ? "You haven't changed anything here yet." : "No tool matches that." : "";
        ShowButtons();
    }

    private List<string> Ready() => _shown.Where(item => item.Tool is { Safe: true, Fix: not null } && item.State == FixState.Ready
        && (Picked is not null ? item.Tool.Key != "mouse" : item.Tool.Gain > Gain.None && !IsPersonal(item.Tool.Key))).Select(item => item.Tool.Key).ToList();

    private static bool IsPersonal(string key) => Personal.Contains(key) || key.StartsWith("game-") || key.StartsWith("closed-");

    private void ShowButtons(string? note = null)
    {
        var ready = Ready().Count;
        TurnOn.Visibility = ready > 0 ? Visibility.Visible : Visibility.Collapsed;
        TurnOn.Content = _busy ? "Working" : Picked is not null ? ready == 1 ? "Turn on 1 pick" : $"Turn on {ready} picks" : ready == 1 ? "Turn on 1 safe boost" : $"Turn on {ready} safe boosts";
        TurnOn.IsEnabled = UndoAll.IsEnabled = !_busy;
        UndoAll.Visibility = Optimizer.CanUndo ? Visibility.Visible : Visibility.Collapsed;
        if (_items.Count > 0)
            Note.Text = note ?? Picked?.Note ?? (_shown.Count == 1 ? "1 tool" : $"{_shown.Count} tools") + ". Every switch can be undone.";
    }

    private async void OnChanged()
    {
        if (!_busy)
            await CheckAsync();
    }

    private void OnToggle(ToolItem item) => _ = ChangeAsync([item], () => item.State == FixState.Done ? Optimizer.UndoAsync([item.Tool.Key]) : Optimizer.ApplyAsync([item.Tool.Key]));

    private void OnTurnOn(object sender, RoutedEventArgs args)
    {
        var keys = Ready();
        _ = ChangeAsync(_items.Where(item => keys.Contains(item.Tool.Key)), () => Optimizer.ApplyAsync(keys));
    }

    private void OnUndoAll(object sender, RoutedEventArgs args) => _ = ChangeAsync(_items.Where(item => item.CanUndo), () => Optimizer.UndoAsync());

    private async Task ChangeAsync(IEnumerable<ToolItem> items, Func<Task<IReadOnlyList<string>>> change)
    {
        var changing = items.ToList();
        if (_busy)
        {
            changing.ForEach(item => item.Work(false));
            return;
        }
        _busy = true;
        changing.ForEach(item => item.Work(true));
        ShowButtons();
        try
        {
            var problems = await change();
            if (problems.Count > 0 || changing.Count > 1)
                Runtime.Current.Sounds.Play(problems.Count > 0 ? Sound.Problem : Sound.Done);
            if (problems.Count > 0)
                ShowResult("Some changes didn't work", string.Join('\n', problems));
        }
        finally
        {
            _busy = false;
            await CheckAsync();
            changing.ForEach(item => item.Work(false));
        }
    }

    private async void OnStart(ToolItem item)
    {
        if (item.Tool.Question is { } question && !item.Asking)
        {
            StopAsking();
            item.Ask(true);
            ShowResult(item.Tool.Title, question);
            _asking.Start();
            return;
        }
        StopAsking();
        item.Work(true);
        try
        {
            var text = await item.Tool.Run!();
            if (text.Length > 0)
                ShowResult(item.Tool.Title, text);
            else
                OnCloseResult(this, new RoutedEventArgs());
        }
        catch (Exception error) when (error is System.IO.IOException or UnauthorizedAccessException or InvalidOperationException or COMException or System.Net.NetworkInformation.PingException or System.Net.Sockets.SocketException)
        {
            ShowResult(item.Tool.Title, "This didn't work. Try again.");
        }
        finally
        {
            item.Work(false);
        }
    }

    private void StopAsking()
    {
        _asking.Stop();
        foreach (var item in _items.Where(item => item.Asking))
            item.Ask(false);
    }

    private void ShowResult(string title, string text)
    {
        ResultTitle.Text = title;
        ResultText.Text = text;
        ResultBox.Visibility = Visibility.Visible;
    }

    private void OnCloseResult(object sender, RoutedEventArgs args) => ResultBox.Visibility = Visibility.Collapsed;

    private void OnCopyResult(object sender, RoutedEventArgs args)
    {
        try
        {
            Clipboard.SetText(ResultText.Text);
        }
        catch (COMException)
        {
        }
    }

    private void OnGroup(object sender, SelectionChangedEventArgs args)
    {
        Filter();
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => Motion.Cascade(Rows, 0, 14, 22));
    }

    private void OnFilter(object sender, SelectionChangedEventArgs args) => Filter();

    private void OnQuery(object sender, TextChangedEventArgs args) => Filter();
}
