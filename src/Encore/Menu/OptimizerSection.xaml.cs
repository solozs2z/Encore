using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using Encore.Controls;
using Encore.Core;
using Encore.Services;
using Encore.Theming;

namespace Encore.Menu;

public partial class OptimizerSection
{
    private const int ShownResults = 4;

    private readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly HashSet<string> _kept = [];
    private IReadOnlyList<(Fix Fix, FixState State)> _checks = [];
    private bool _busy;
    private bool _showDone;
    private bool _shown;

    public OptimizerSection()
    {
        InitializeComponent();
        _clock.Tick += (_, _) => ShowTest();
        Loaded += async (_, _) =>
        {
            Optimizer.Changed += OnChanged;
            Runtime.FrameTest.Finished += OnTested;
            _clock.Start();
            ShowTest();
            ShowResults();
            await CheckAsync();
        };
        Unloaded += (_, _) =>
        {
            Optimizer.Changed -= OnChanged;
            Runtime.FrameTest.Finished -= OnTested;
            _clock.Stop();
        };
    }

    private static Runtime Runtime => Runtime.Current;
    private static Optimizer Optimizer => Runtime.Optimizer;

    private async void OnChanged()
    {
        if (!_busy)
            await CheckAsync();
    }

    private async Task CheckAsync(string? problem = null)
    {
        if (_checks.Count == 0)
        {
            Headline.Text = "Checking your PC";
            Note.Text = "This takes a moment.";
            Run.Visibility = UndoAll.Visibility = Visibility.Collapsed;
        }
        var window = Runtime.Game.Open?.Window ?? IntPtr.Zero;
        var (checks, parts, findings, load) = await Task.Run(() => (Optimizer.Check(), Hardware.Current, PcCheck.Run(window), window == IntPtr.Zero ? null : CardLoad()));
        _checks = checks;
        ShowParts(parts, load);
        Findings.Children.Clear();
        foreach (var finding in findings)
            Findings.Children.Add(MenuPanel.Row(finding));
        if (findings.Count == 0)
            Findings.Children.Add(Muted("Nothing. The rest of your PC is set up well."));
        ShowFixes(problem);
    }

    private void ShowParts(Hardware parts, double? load)
    {
        ProcessorName.Text = parts.Processor;
        ProcessorAbout.Text = $"{parts.Cores} cores, {parts.Threads} threads, {parts.Memory:0} GB of memory{(parts.MemorySpeed > 0 ? $" at {parts.MemorySpeed} MT/s" : "")}";
        CardName.Text = parts.Card;
        CardAbout.Text = parts.CardMemory >= 1 ? $"{parts.CardMemory:0} GB of video memory" : "Shares your PC's memory";
        Fill(ProcessorTips, parts.ProcessorTips(load));
        Fill(CardTips, parts.CardTips(load));
        if (load is null)
            CardTips.Children.Add(Muted("Open a game and come back here to see which part limits your FPS."));
    }

    private static double? CardLoad()
    {
        var meter = new GpuMeter();
        Thread.Sleep(700);
        return meter.Usage();
    }

    private void Fill(StackPanel panel, IEnumerable<string> tips)
    {
        panel.Children.Clear();
        foreach (var tip in tips)
            panel.Children.Add(Muted(tip));
    }

    private TextBlock Muted(string text) => new() { Text = text, Style = (Style)FindResource("Text.Muted"), Margin = new Thickness(0, 6, 0, 0) };

    private void ShowFixes(string? problem)
    {
        var open = _checks.Where(check => check.State == FixState.Ready).ToList();
        var suggested = open.Count(check => check.Fix.Suggested);
        Headline.Text = suggested switch
        {
            0 => "Your PC is ready",
            1 => "1 thing to improve",
            _ => $"{suggested} things to improve"
        };
        Note.Text = problem ?? "The most useful changes for this PC. Each one can be undone.";
        Rows.Children.Clear();
        bool Open((Fix Fix, FixState State) check) => check.State == FixState.Ready || _kept.Contains(check.Fix.Key);
        AddRows("Worth doing", _checks.Where(check => Open(check) && check.Fix.Suggested));
        AddRows("Up to you", _checks.Where(check => Open(check) && !check.Fix.Suggested));
        var done = _checks.Where(check => !Open(check)).OrderByDescending(check => Optimizer.CanUndoFix(check.Fix.Key)).ToList();
        if (done.Count > 0)
        {
            var more = new Button { Style = (Style)FindResource("Button.Quiet"), Padding = new Thickness(0), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 18, 0, 0), Content = _showDone ? "Hide what's already good" : $"Show {done.Count} already good" };
            more.Click += (_, _) =>
            {
                _showDone = !_showDone;
                ShowFixes(problem);
            };
            Rows.Children.Add(more);
            if (_showDone)
                AddRows(null, done);
        }
        UndoAll.Visibility = Optimizer.CanUndo ? Visibility.Visible : Visibility.Collapsed;
        ShowButton();
        if (!_shown)
            Motion.Cascade(Rows);
        _shown = true;
    }

    private void AddRows(string? title, IEnumerable<(Fix Fix, FixState State)> checks)
    {
        var rows = checks.ToList();
        if (rows.Count == 0)
            return;
        if (title is not null)
            Rows.Children.Add(new TextBlock { Text = title, Style = (Style)FindResource("Text.Section"), Margin = new Thickness(0, Rows.Children.Count == 0 ? 6 : 24, 0, 4) });
        foreach (var (fix, state) in rows)
            Rows.Children.Add(Row(fix, state));
    }

    private void ShowButton()
    {
        var count = Suggested().Count;
        Run.Visibility = count > 0 || _busy ? Visibility.Visible : Visibility.Collapsed;
        Run.IsEnabled = UndoAll.IsEnabled = !_busy;
        Run.Content = _busy ? "Working" : count == 1 ? "Improve it" : $"Improve all {count}";
    }

    private List<string> Suggested() => _checks.Where(check => check.State == FixState.Ready && check.Fix.Suggested).Select(check => check.Fix.Key).ToList();

    private SettingRow Row(Fix fix, FixState state)
    {
        var row = new SettingRow { Header = fix.Title, Hint = fix.Detail };
        if (state == FixState.Done && !Optimizer.CanUndoFix(fix.Key))
        {
            row.Content = new TextBlock { Text = "Already set", Style = (Style)FindResource("Text.Small"), VerticalAlignment = VerticalAlignment.Center };
            return row;
        }
        var toggle = new ToggleButton { IsChecked = state == FixState.Done };
        toggle.Click += async (_, _) =>
        {
            _kept.Add(fix.Key);
            var on = toggle.IsChecked == true;
            await WorkAsync(() => on ? Optimizer.ApplyAsync([fix.Key]) : Optimizer.UndoAsync([fix.Key]), false);
        };
        row.Content = toggle;
        return row;
    }

    private async void OnRun(object sender, RoutedEventArgs args)
    {
        var keys = Suggested();
        _kept.UnionWith(keys);
        await WorkAsync(() => Optimizer.ApplyAsync(keys));
    }

    private async void OnUndoAll(object sender, RoutedEventArgs args) => await WorkAsync(() => Optimizer.UndoAsync());

    private async Task WorkAsync(Func<Task<IReadOnlyList<string>>> work, bool aloud = true)
    {
        if (_busy)
            return;
        _busy = true;
        Rows.IsEnabled = false;
        ShowButton();
        try
        {
            var problems = await work();
            _busy = false;
            if (problems.Count > 0 || aloud)
                Runtime.Sounds.Play(problems.Count > 0 ? Sound.Problem : Sound.Done);
            await CheckAsync(problems.Count > 0 ? string.Join(" ", problems) : null);
        }
        finally
        {
            _busy = false;
            Rows.IsEnabled = true;
            ShowButton();
        }
    }

    private void OnTest(object sender, RoutedEventArgs args)
    {
        if (Runtime.FrameTest.Running)
        {
            Runtime.FrameTest.Cancel();
        }
        else
        {
            Runtime.FrameTest.Start($"{Runtime.Game.Open?.Name}{(Runtime.Focus.Boosted is null ? "" : ", boost")}");
        }
        ShowTest();
    }

    private void OnTested(FrameResult result)
    {
        ShowTest();
        ShowResults();
    }

    private void ShowTest()
    {
        var test = Runtime.FrameTest;
        Test.IsEnabled = Runtime.Game.Open is not null || test.Running;
        Test.Content = test.Running ? "Cancel" : "Start test";
        TestNote.Text = test.Running
            ? test.Progress > 0 ? $"{test.Progress:P0} done. It only counts while the game is in front." : "Go back to your game and play. It counts 60 seconds."
            : Runtime.Game.Open is null ? "Open a game first. Test once before a change and once after, in the same kind of match."
            : "Test once before a change and once after, in the same kind of match.";
    }

    private void ShowResults()
    {
        var results = Runtime.FrameTest.Results;
        Results.Children.Clear();
        for (var i = 0; i < Math.Min(ShownResults, results.Count); i++)
        {
            var result = results[i];
            var change = i + 1 < results.Count ? result.Average - results[i + 1].Average : 0;
            Results.Children.Add(new SettingRow
            {
                Header = $"{result.Average:0} FPS on average{(Math.Abs(change) >= 1 ? $" ({change:+0;-0})" : "")}",
                Hint = $"{result.Low:0} FPS in the slowest moments{(result.Capped ? ". Your screen can't show more" : "")}. {result.Label}.",
                Content = new TextBlock { Text = result.Time.ToString(result.Time.Date == DateTime.Today ? "t" : "d MMM"), Style = (Style)FindResource("Text.Small"), VerticalAlignment = VerticalAlignment.Center }
            });
        }
    }
}
