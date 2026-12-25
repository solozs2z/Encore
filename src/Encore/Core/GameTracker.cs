using System.Windows.Threading;
using Encore.Native;
using Encore.Services;

namespace Encore.Core;

public sealed class GameTracker
{
    private static readonly TimeSpan ListedFor = TimeSpan.FromMinutes(1);

    private readonly FocusOptions _options;
    private readonly DispatcherTimer _timer = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(4) };
    private IReadOnlyList<InstalledGame> _games = [];
    private DateTime? _listedAt;
    private bool _looking;

    public GameTracker(FocusOptions options)
    {
        _options = options;
        options.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(FocusOptions.AddedGames))
                _listedAt = null;
        };
        _timer.Tick += async (_, _) => await LookAsync();
    }

    public event Action? Changed;

    public OpenGame? Open { get; private set; }

    public IReadOnlyList<InstalledGame> Games => _games;

    public bool Focused => Open is { } game && Win32.GetForegroundWindow() == game.Window;

    public void Start()
    {
        _timer.Start();
        _ = LookAsync();
    }

    public async Task LookAsync()
    {
        if (_looking)
            return;
        _looking = true;
        try
        {
            if (_listedAt is null || DateTime.UtcNow - _listedAt > ListedFor)
            {
                _listedAt = DateTime.UtcNow;
                var added = _options.AddedGames;
                _games = await Task.Run(() => GameLibrary.All(added));
            }
            var games = _games;
            Show(await Task.Run(() => GameLibrary.Open(games)));
        }
        finally
        {
            _looking = false;
        }
    }

    private void Show(OpenGame? open)
    {
        if (Open == open)
            return;
        Open = open;
        Changed?.Invoke();
    }
}
