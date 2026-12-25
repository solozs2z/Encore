using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Encore.Controls;
using Encore.Services;

namespace Encore.Menu;

public partial class CleanSection
{
    private readonly Dictionary<CleanArea, long> _sizes = [];
    private readonly HashSet<CleanArea> _chosen = [.. Areas.Where(area => area.Suggested)];
    private CancellationTokenSource? _stop;
    private bool _sure;

    public CleanSection()
    {
        InitializeComponent();
        Loaded += async (_, _) => await MeasureAsync();
        Unloaded += (_, _) => _stop?.Cancel();
    }

    public static IReadOnlyList<CleanArea> Areas { get; set; } = Cleaner.Areas;

    private long Total => _chosen.Sum(area => _sizes.GetValueOrDefault(area));

    private static string Text(long bytes) => bytes switch
    {
        >= 1L << 30 => $"{bytes / (double)(1L << 30):0.0} GB",
        >= 1L << 20 => $"{bytes / (double)(1L << 20):0} MB",
        > 0 => "Under 1 MB",
        _ => "Nothing"
    };

    private async Task MeasureAsync(string? message = null)
    {
        _stop?.Cancel();
        var stop = _stop = new CancellationTokenSource();
        _sizes.Clear();
        _sure = false;
        Show(message);
        foreach (var area in Areas)
        {
            try
            {
                var size = await Task.Run(() => Cleaner.Measure(area, stop.Token));
                if (stop.IsCancellationRequested)
                    return;
                _sizes[area] = size;
            }
            catch (OperationCanceledException)
            {
                return;
            }
            Show(message);
        }
    }

    private void Show(string? message = null)
    {
        var ready = _sizes.Count == Areas.Count;
        var drive = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)!);
        Headline.Text = message ?? (ready ? Total > 0 ? $"{Text(Total)} to clean" : "Nothing to clean" : "Measuring");
        Note.Text = _sure
            ? "This deletes the files for good. They don't go to the Recycle Bin."
            : $"{Text(drive.AvailableFreeSpace)} is free on drive {drive.Name[0]}. Cleaning frees space, but it only helps your FPS if the drive is nearly full. Files in use are skipped.";
        Rows.Children.Clear();
        foreach (var area in Areas)
            Rows.Children.Add(Row(area));
        Rows.IsEnabled = !_sure;
        Run.Content = _sure ? $"Delete {Text(Total)}" : "Clean up";
        Run.IsEnabled = ready && Total > 0;
        Back.Visibility = _sure ? Visibility.Visible : Visibility.Collapsed;
    }

    private SettingRow Row(CleanArea area)
    {
        var toggle = new ToggleButton { IsChecked = _chosen.Contains(area), VerticalAlignment = VerticalAlignment.Center };
        toggle.Click += (_, _) =>
        {
            if (toggle.IsChecked == true)
                _chosen.Add(area);
            else
                _chosen.Remove(area);
            Show();
        };
        var size = new TextBlock { Text = _sizes.TryGetValue(area, out var bytes) ? Text(bytes) : "Measuring", Style = (Style)FindResource("Text.Muted"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
        return new SettingRow { Header = area.Title, Hint = area.Hint, Content = new StackPanel { Orientation = Orientation.Horizontal, Children = { size, toggle } } };
    }

    private void OnBack(object sender, RoutedEventArgs args)
    {
        _sure = false;
        Show();
    }

    private async void OnRun(object sender, RoutedEventArgs args)
    {
        if (!_sure)
        {
            _sure = true;
            Show();
            return;
        }
        var chosen = _chosen.ToList();
        _sure = false;
        Rows.IsEnabled = Run.IsEnabled = false;
        Back.Visibility = Visibility.Collapsed;
        Run.Content = "Cleaning";
        var results = await Task.Run(() => chosen.Select(Cleaner.Clean).ToList());
        var skipped = results.Sum(result => result.Skipped);
        await MeasureAsync($"{Text(results.Sum(result => result.Bytes))} cleaned{(skipped > 0 ? $", {skipped} in use" : "")}");
    }
}
