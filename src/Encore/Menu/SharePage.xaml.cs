using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Encore.Core;
using Encore.Services;
using Encore.Theming;

namespace Encore.Menu;

public partial class SharePage
{
    private const string Hint = "You'll see every switch before anything changes, and you can undo them all.";

    private readonly DispatcherTimer _copied = new() { Interval = TimeSpan.FromSeconds(2) };
    private IReadOnlyList<ToolItem> _tools = [];
    private IReadOnlyList<ToolItem> _items = [];
    private int _missing;
    private bool _busy;

    public SharePage()
    {
        InitializeComponent();
        Note.Text = Hint;
        TurnOn.Visibility = Visibility.Collapsed;
        _copied.Tick += (_, _) => ShowCopied(false);
        Loaded += async (_, _) =>
        {
            Optimizer.Changed += OnChanged;
            ShowOwn();
            await CheckAsync();
        };
        Unloaded += (_, _) => Optimizer.Changed -= OnChanged;
    }

    private static Optimizer Optimizer => Runtime.Current.Optimizer;

    private void ShowOwn()
    {
        var shared = Optimizer.Turned.Count(ShareCode.CanShare);
        var left = Optimizer.Turned.Count - shared;
        Own.Visibility = shared > 0 ? Visibility.Visible : Visibility.Collapsed;
        Code.Text = ShareCode.Create(Optimizer.Turned);
        OwnNote.Text = shared == 0
            ? "Turn something on in Encore first. Then you get a code that you can send to anyone."
            : $"Send this to a friend. It holds the {(shared == 1 ? "switch" : $"{shared} switches")} you turned on.{(left > 0 ? $" {left} for your own games and apps {(left == 1 ? "is" : "are")} left out." : "")}";
    }

    private async void OnGiven(object sender, TextChangedEventArgs args)
    {
        var text = Given.Text;
        if (ShareCode.Read(text) is not { } ids)
        {
            _items = [];
            Rows.ItemsSource = null;
            TurnOn.Visibility = Visibility.Collapsed;
            Note.Text = string.IsNullOrWhiteSpace(text) ? Hint : "This isn't a full Encore code. Copy all of it and try again.";
            return;
        }
        Note.Text = "Looking inside";
        if (_tools.Count == 0)
            _tools = (await Task.Run(() => Toolbox.Find(Optimizer))).Where(tool => tool.Fix is not null && ShareCode.CanShare(tool.Key)).Select(tool => new ToolItem(tool, OnToggle, _ => { })).ToList();
        if (Given.Text != text)
            return;
        var wanted = ids.ToHashSet();
        _items = _tools.Where(item => wanted.Contains(ShareCode.IdOf(item.Tool.Key))).ToList();
        _missing = wanted.Count - _items.Select(item => ShareCode.IdOf(item.Tool.Key)).Distinct().Count();
        await CheckAsync();
        Rows.ItemsSource = _items = _items.OrderBy(item => item.State == FixState.Done).ThenBy(item => !item.Tool.Safe).ThenByDescending(item => item.Tool.Gain).ToList();
        _ = Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => Motion.Cascade(Rows, 0, 14, 22));
    }

    private async Task CheckAsync()
    {
        if (_items.Count > 0)
        {
            var states = await Task.Run(() => Optimizer.Check(true).ToDictionary(check => check.Fix.Key, check => check.State));
            foreach (var item in _items)
                item.Update(states.GetValueOrDefault(item.Tool.Key), Optimizer.CanUndoFix(item.Tool.Key));
        }
        ShowNote();
    }

    private List<string> Ready() => _items.Where(item => item.Tool.Safe && item.State == FixState.Ready).Select(item => item.Tool.Key).ToList();

    private void ShowNote(string? problem = null)
    {
        if (_items.Count == 0 && ShareCode.Read(Given.Text) is null)
            return;
        var ready = Ready().Count;
        var on = _items.Count(item => item.State == FixState.Done);
        var risky = _items.Count - on - ready;
        var parts = new List<string> { _items.Count == 1 ? "1 switch fits this PC." : $"{_items.Count} switches fit this PC." };
        if (on > 0)
            parts.Add(on == 1 ? "1 is already on." : $"{on} are already on.");
        if (risky > 0)
            parts.Add(risky == 1 ? "1 isn't safe, so it stays off unless you turn it on." : $"{risky} aren't safe, so they stay off unless you turn them on.");
        if (_missing > 0)
            parts.Add(_missing == 1 ? "1 doesn't fit this PC or this version." : $"{_missing} don't fit this PC or this version.");
        Note.Text = problem ?? string.Join(' ', parts);
        TurnOn.Visibility = ready > 0 ? Visibility.Visible : Visibility.Collapsed;
        TurnOn.IsEnabled = !_busy;
        TurnOn.Content = _busy ? "Working" : ready == 1 ? "Turn on 1 safe switch" : $"Turn on {ready} safe switches";
    }

    private async void OnChanged()
    {
        if (_busy)
            return;
        ShowOwn();
        await CheckAsync();
    }

    private void OnToggle(ToolItem item) => _ = ChangeAsync([item], () => item.State == FixState.Done ? Optimizer.UndoAsync([item.Tool.Key]) : Optimizer.ApplyAsync([item.Tool.Key]));

    private void OnTurnOn(object sender, RoutedEventArgs args)
    {
        var keys = Ready();
        _ = ChangeAsync(_items.Where(item => keys.Contains(item.Tool.Key)).ToList(), () => Optimizer.ApplyAsync(keys));
    }

    private async Task ChangeAsync(IReadOnlyList<ToolItem> items, Func<Task<IReadOnlyList<string>>> change)
    {
        if (_busy)
        {
            foreach (var item in items)
                item.Work(false);
            return;
        }
        _busy = true;
        foreach (var item in items)
            item.Work(true);
        ShowNote();
        IReadOnlyList<string> problems = [];
        try
        {
            problems = await change();
            if (problems.Count > 0 || items.Count > 1)
                Runtime.Current.Sounds.Play(problems.Count > 0 ? Sound.Problem : Sound.Done);
        }
        finally
        {
            _busy = false;
            ShowOwn();
            await CheckAsync();
            foreach (var item in items)
                item.Work(false);
            if (problems.Count > 0)
                ShowNote(string.Join(' ', problems.Take(3)) + (problems.Count > 3 ? $" And {problems.Count - 3} more." : ""));
        }
    }

    private void OnCopy(object sender, RoutedEventArgs args)
    {
        try
        {
            Clipboard.SetText(Code.Text);
            ShowCopied(true);
        }
        catch (COMException)
        {
        }
    }

    private void ShowCopied(bool copied)
    {
        _copied.Stop();
        Copy.Content = copied ? "Copied" : "Copy code";
        if (copied)
            _copied.Start();
    }
}
