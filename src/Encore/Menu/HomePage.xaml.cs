using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Encore.Controls;
using Encore.Core;
using Encore.Services;
using Encore.Theming;

namespace Encore.Menu;

public partial class HomePage
{
    private const int Remembered = 45;

    private readonly RegistryArea _registry = new();
    private readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromSeconds(1.5) };
    private readonly List<double> _processor = [];
    private readonly List<double> _card = [];
    private readonly List<double> _memory = [];
    private LoadMeter? _meter;
    private IReadOnlyList<string> _ready = [];
    private bool _measuring;
    private bool _busy;
    private bool _shown;

    public HomePage()
    {
        InitializeComponent();
        Verdict.Text = "Checking your PC";
        Advice.Text = "This takes a moment.";
        Improve.Visibility = Undo.Visibility = Visibility.Collapsed;
        _clock.Tick += async (_, _) => await MeasureAsync();
        IsVisibleChanged += (_, _) => Refresh();
    }

    private static Runtime Runtime => Runtime.Current;
    private static Optimizer Optimizer => Runtime.Optimizer;

    private void Refresh()
    {
        if (!IsVisible)
        {
            _clock.Stop();
            Optimizer.Changed -= OnChanged;
            return;
        }
        Optimizer.Changed += OnChanged;
        _clock.Start();
        _ = MeasureAsync();
        ShowSwitches();
        if (!_shown)
            Ring.Working = true;
        _ = CheckAsync();
    }

    private async void OnChanged()
    {
        if (!_busy)
            await CheckAsync();
    }

    private async Task MeasureAsync()
    {
        if (_measuring || Window.GetWindow(this) is not { WindowState: not WindowState.Minimized })
            return;
        _measuring = true;
        try
        {
            var load = await Task.Run(() => (_meter ??= new LoadMeter()).Read());
            ProcessorLoad.Text = $"{load.Processor:0}%";
            CardLabel.Text = load.Heat is { } heat ? $"Graphics card, {heat} °C" : "Graphics card";
            CardLoad.Text = load.Card is { } card ? $"{card:0}%" : "Not known";
            MemoryLabel.Text = $"Memory free of {Math.Round(load.Total):0} GB";
            MemoryLoad.Text = $"{load.Total - load.Used:0.0} GB";
            Draw(ProcessorLine, _processor, load.Processor);
            Draw(CardLine, _card, load.Card ?? 0);
            Draw(MemoryLine, _memory, load.Total > 0 ? 100 * load.Used / load.Total : 0);
        }
        finally
        {
            _measuring = false;
        }
    }

    private static void Draw(Sparkline line, List<double> values, double value)
    {
        if (values.Count == 0)
            values.Add(value);
        values.Add(value);
        if (values.Count > Remembered)
            values.RemoveAt(0);
        line.Values = values.ToArray();
    }

    private void ShowSwitches()
    {
        Startup.IsChecked = Autostart.IsOn(_registry);
        Boost.IsChecked = Runtime.Settings.Focus.Enabled;
    }

    private async Task CheckAsync(string? problem = null)
    {
        var (findings, checks) = await Task.Run(() => (PcCheck.Run(IntPtr.Zero), Optimizer.Check(true)));
        var advised = checks.Where(check => Picks.Advises(check.Fix)).ToList();
        var done = advised.Where(check => check.State == FixState.Done).ToList();
        _ready = advised.Where(check => check.State == FixState.Ready).Select(check => check.Fix.Key).ToList();
        var share = advised.Count == 0 ? 1 : (double)done.Sum(Weight) / advised.Sum(Weight);
        ShowScore(share);
        Verdict.Text = _ready.Count == 0 ? "Your PC is set up well" : share > 0.8 ? "Nearly there" : share > 0.5 ? "Good, with room to grow" : "There's a lot to gain";
        Advice.Text = problem ?? $"{done.Count} of the {advised.Count} changes Encore recommends for this PC are on." + (_ready.Count > 0 ? " All of them are safe, and you can undo them." : "");
        ShowButtons();
        PickRows.Children.Clear();
        foreach (var picks in Picks.All)
        {
            var ready = checks.Count(check => check.State == FixState.Ready && picks.Place(check.Fix.Key) >= 0);
            PickRows.Children.Add(MenuPanel.Row(new Finding(picks.Name, ready == 0 ? "Everything is on" : ready == 1 ? "1 thing to turn on" : $"{ready} things to turn on", "Open", "encore:Tools/" + picks.Name)));
        }
        Findings.Children.Clear();
        foreach (var finding in findings)
            Findings.Children.Add(MenuPanel.Row(finding));
        if (findings.Count == 0)
            Findings.Children.Add(new TextBlock { Text = "Nothing else stands out.", Style = (Style)FindResource("Text.Muted") });
        if (!_shown)
        {
            Motion.Cascade(PickRows, 18, 0);
            Motion.Cascade(Findings, 18, 0);
        }
        _shown = true;
    }

    private static int Weight((Fix Fix, FixState State) check) => 1 + (int)check.Fix.Gain;

    private void ShowScore(double share)
    {
        Ring.Working = _busy;
        Motion.To(Ring, ScoreRing.ValueProperty, share, 1300);
        Score.Value = Math.Floor(share * 100);
    }

    private void ShowButtons()
    {
        Improve.Visibility = _ready.Count > 0 || _busy ? Visibility.Visible : Visibility.Collapsed;
        Improve.Content = _busy ? "Working" : _ready.Count == 1 ? "Optimize 1 thing" : $"Optimize {_ready.Count} things";
        Undo.Visibility = Optimizer.CanUndo ? Visibility.Visible : Visibility.Collapsed;
        Improve.IsEnabled = Undo.IsEnabled = !_busy;
    }

    private async void OnImprove(object sender, RoutedEventArgs args) => await WorkAsync("Windows may ask for permission once.", () => Optimizer.ApplyAsync(_ready));

    private async void OnUndo(object sender, RoutedEventArgs args) => await WorkAsync("Putting everything back the way it was.", () => Optimizer.UndoAsync());

    private async Task WorkAsync(string note, Func<Task<IReadOnlyList<string>>> work)
    {
        if (_busy)
            return;
        _busy = true;
        Ring.Working = true;
        Verdict.Text = "Working on it";
        Advice.Text = note;
        ShowButtons();
        IReadOnlyList<string> problems = ["Something went wrong. Try again."];
        try
        {
            problems = await work();
        }
        finally
        {
            _busy = false;
            Runtime.Sounds.Play(problems.Count > 0 ? Sound.Problem : Sound.Done);
            ShowSwitches();
            await CheckAsync(problems.Count switch
            {
                0 => null,
                1 => problems[0],
                _ => $"{problems.Count} changes didn't work. The first one was {problems[0]}"
            });
        }
    }

    private void OnStartup(object sender, RoutedEventArgs args)
    {
        Autostart.Set(_registry, Startup.IsChecked == true, Environment.ProcessPath!);
        ShowSwitches();
    }

    private void OnBoost(object sender, RoutedEventArgs args) => Runtime.Settings.Focus.Enabled = Boost.IsChecked == true;
}
