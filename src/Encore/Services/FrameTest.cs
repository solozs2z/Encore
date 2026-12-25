using System.IO;
using System.Text.Json;
using System.Windows.Threading;
using Encore.Core;

namespace Encore.Services;

public sealed record FrameResult(DateTime Time, string Label, double Average, double Low, bool Capped);

public sealed class FrameTest
{
    private const int Kept = 30;

    private static readonly TimeSpan Warmup = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan LongestFrame = TimeSpan.FromSeconds(2);

    private readonly Dispatcher _dispatcher;
    private readonly GameCapture _capture;
    private readonly GameTracker _game;
    private readonly string _path;
    private readonly List<double> _frames = [];
    private readonly Lock _gate = new();
    private TimeSpan? _last;
    private TimeSpan _skipped;
    private double _milliseconds;
    private string _label = "";

    public FrameTest(Dispatcher dispatcher, GameCapture capture, GameTracker game, string? path = null)
    {
        _dispatcher = dispatcher;
        _capture = capture;
        _game = game;
        _path = path ?? Path.Combine(SettingsStore.Folder, "fps.json");
        Results = Load();
    }

    public event Action<FrameResult>? Finished;

    public static TimeSpan Length { get; } = TimeSpan.FromSeconds(60);

    public bool Running { get; private set; }
    public IReadOnlyList<FrameResult> Results { get; private set; }

    public double Progress
    {
        get
        {
            lock (_gate)
                return Math.Min(1, _milliseconds / Length.TotalMilliseconds);
        }
    }

    public void Start(string label)
    {
        lock (_gate)
        {
            _frames.Clear();
            _milliseconds = 0;
            _skipped = TimeSpan.Zero;
            _last = null;
            _label = label;
        }
        if (Running)
            return;
        Running = true;
        _capture.Frame += OnFrame;
        _capture.Wanted = true;
    }

    public void Cancel()
    {
        if (!Running)
            return;
        Running = false;
        _capture.Frame -= OnFrame;
        _capture.Wanted = false;
    }

    public static (double Average, double Low) Score(IReadOnlyCollection<double> frames)
    {
        var worst = frames.OrderDescending().Take(Math.Max(1, frames.Count / 100)).Average();
        return (1000 / frames.Average(), 1000 / worst);
    }

    private void OnFrame(TimeSpan time)
    {
        FrameResult result;
        lock (_gate)
        {
            var last = _last;
            _last = _game.Focused ? time : null;
            if (last is null || _last is null || time - last > LongestFrame || time <= last)
                return;
            var length = time - last.Value;
            if (_skipped < Warmup)
            {
                _skipped += length;
                return;
            }
            if (_milliseconds >= Length.TotalMilliseconds)
                return;
            _frames.Add(length.TotalMilliseconds);
            _milliseconds += length.TotalMilliseconds;
            if (_milliseconds < Length.TotalMilliseconds)
                return;
            var (average, low) = Score(_frames);
            result = new FrameResult(DateTime.Now, _label, average, low, PcCheck.Hertz(_game.Open?.Window ?? IntPtr.Zero) is { } hertz && average >= hertz * 0.97);
        }
        _dispatcher.BeginInvoke(() =>
        {
            if (!Running)
                return;
            Cancel();
            Results = Results.Prepend(result).Take(Kept).ToList();
            Save();
            Finished?.Invoke(result);
        });
    }

    private void Save()
    {
        try
        {
            File.WriteAllText(_path, JsonSerializer.Serialize(Results));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
        }
    }

    private List<FrameResult> Load()
    {
        try
        {
            return File.Exists(_path) ? JsonSerializer.Deserialize<List<FrameResult>>(File.ReadAllText(_path)) ?? [] : [];
        }
        catch (Exception error) when (error is IOException or JsonException or UnauthorizedAccessException)
        {
            return [];
        }
    }
}
