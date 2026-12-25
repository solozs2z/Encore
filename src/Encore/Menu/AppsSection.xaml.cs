using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Encore.Core;
using Encore.Services;
using Encore.Theming;

namespace Encore.Menu;

public partial class AppsSection
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(2) };
    private readonly UsageMonitor _monitor = new();
    private readonly Dictionary<string, AppRow> _rows = new(StringComparer.OrdinalIgnoreCase);
    private UsageSample? _latest;
    private bool _reading;
    private bool _started;
    private string? _message;

    public AppsSection()
    {
        InitializeComponent();
        Sort.ItemsSource = new[] { "Busiest", "Processor", "Graphics", "Memory" };
        Sort.SelectedIndex = 0;
        _timer.Tick += async (_, _) => await ReadAsync();
        Loaded += async (_, _) =>
        {
            Options.PropertyChanged += OnOptions;
            _timer.Start();
            await ReadAsync();
            if (_started)
                return;
            await Task.Delay(700);
            _started = true;
            await ReadAsync();
        };
        Unloaded += (_, _) =>
        {
            Options.PropertyChanged -= OnOptions;
            _timer.Stop();
        };
    }

    private static FocusOptions Options => Runtime.Current.Settings.Focus;

    private void OnOptions(object? sender, System.ComponentModel.PropertyChangedEventArgs args) => Summarize();

    private async Task ReadAsync()
    {
        if (_reading)
            return;
        _reading = true;
        var sample = await Task.Run(_monitor.Read);
        _reading = false;
        if (!_started)
            return;
        _latest = sample;
        Pick.IsEnabled = true;
        var first = _rows.Count == 0;
        Fill(Rows.IsMouseOver);
        if (first)
            Motion.Cascade(Rows);
    }

    private void Fill(bool keepOrder)
    {
        if (_latest is null)
            return;
        var apps = Order(_latest.Apps).ToList();
        foreach (var gone in _rows.Keys.Except(apps.Select(app => app.Name), StringComparer.OrdinalIgnoreCase).ToList())
        {
            Rows.Children.Remove(_rows[gone]);
            _rows.Remove(gone);
        }
        foreach (var app in apps)
        {
            if (!_rows.TryGetValue(app.Name, out var row))
            {
                _rows[app.Name] = row = new AppRow(app);
                row.Closing += OnClosing;
                Rows.Children.Add(row);
            }
            row.Show(app, Options.Apps.Contains(app.Name));
        }
        if (!keepOrder)
        {
            for (var i = 0; i < apps.Count; i++)
            {
                var row = _rows[apps[i].Name];
                if (Rows.Children.IndexOf(row) == i)
                    continue;
                Rows.Children.Remove(row);
                Rows.Children.Insert(i, row);
            }
        }
        Summarize();
    }

    private IEnumerable<AppUsage> Order(IEnumerable<AppUsage> apps) => Sort.SelectedIndex switch
    {
        1 => apps.OrderByDescending(app => app.Processor),
        2 => apps.OrderByDescending(app => app.Graphics),
        3 => apps.OrderByDescending(app => app.Megabytes),
        _ => apps
    };

    private void Summarize()
    {
        if (_latest is not { } now)
            return;
        Headline.Text = $"Processor {now.Processor:0}%, {(now.Graphics is { } card ? $"graphics {card:0}%, " : "")}memory {now.MemoryUsed:0.0} of {now.MemoryTotal:0} GB";
        if (_message is not null)
        {
            Summary.Text = _message;
            return;
        }
        var others = now.Apps.Where(app => app.Kind == AppKind.App).ToList();
        var picked = Options.Apps.Count;
        var hungry = others.MaxBy(app => app.Megabytes);
        var busy = others.MaxBy(app => app.Processor);
        Summary.Text = string.Join(" ", new[]
        {
            hungry is { Megabytes: >= 500 } ? $"{hungry.Title} uses the most memory, {hungry.Megabytes / 1024:0.0} GB." : "",
            busy is { Processor: >= 2 } ? $"{busy.Title} is the busiest, at {busy.Processor:0}%." : "",
            picked == 0 ? "" : Options.Enabled ? $"{picked} held back while you play." : $"{picked} picked. Turn on the boost in Games to use them."
        }.Where(part => part.Length > 0));
    }

    private void OnSort(object sender, SelectionChangedEventArgs args) => Fill(false);

    private void OnPick(object sender, RoutedEventArgs args)
    {
        Options.Apps = Options.Apps.Union(_latest!.Apps.Where(app => app is { Kind: AppKind.App, Delicate: false } && app.Processor >= 1).Select(app => app.Name)).ToList();
        Options.Enabled = true;
        Fill(false);
    }

    private async void OnClosing(AppUsage app)
    {
        _message = $"Closing {app.Title}";
        Summarize();
        var closed = await FocusService.CloseAsync(app.Name);
        _message = closed ? $"{app.Title} closed. That freed about {app.Megabytes / 1024:0.0} GB." : $"{app.Title} is still running. It may be in the tray or asking you something.";
        await ReadAsync();
        await Task.Delay(5000);
        _message = null;
    }
}
