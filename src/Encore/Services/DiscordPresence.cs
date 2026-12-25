using System.Buffers.Binary;
using System.IO;
using System.IO.Pipes;
using System.Text.Json;
using Encore.Core;

namespace Encore.Services;

public sealed record Presence(string Details, string State, DateTimeOffset Since);

public sealed class DiscordPresence(DiscordOptions options, Func<Presence?> describe, string application = DiscordPresence.Application, string pipe = "discord-ipc-")
{
    public const string Application = "1585825232973860936";

    private const string Button = "Download Encore";
    private const int Hello = 0;
    private const int Message = 1;
    private const int Goodbye = 2;
    private const int Ping = 3;
    private const int Pong = 4;
    private const int Pipes = 10;
    private const int LongestMessage = 65536;
    private const int LongestText = 128;

    private static readonly TimeSpan BetweenTries = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan BetweenChanges = TimeSpan.FromSeconds(4);

    private readonly SemaphoreSlim _changed = new(0, 1);
    private readonly SemaphoreSlim _writing = new(1, 1);
    private readonly CancellationTokenSource _stop = new();
    private volatile Presence? _wanted;

    public static bool Ready => Application.Length > 0;

    public void Start()
    {
        if (application.Length == 0)
            return;
        options.PropertyChanged += (_, _) => Refresh();
        Refresh();
        _ = Task.Run(RunAsync);
    }

    public void Stop() => _stop.Cancel();

    public void Refresh()
    {
        var now = options.Enabled ? describe() : null;
        if (_wanted == now)
            return;
        _wanted = now;
        if (_changed.CurrentCount == 0)
            _changed.Release();
    }

    private async Task RunAsync()
    {
        while (!_stop.IsCancellationRequested)
        {
            try
            {
                if (_wanted is not null)
                    await ServeAsync();
                await _changed.WaitAsync(BetweenTries, _stop.Token);
            }
            catch (Exception error) when (error is IOException or TimeoutException or UnauthorizedAccessException or JsonException or ObjectDisposedException or InvalidOperationException)
            {
                await Task.Delay(BetweenTries, CancellationToken.None);
            }
            catch (OperationCanceledException)
            {
            }
        }
    }

    private async Task ServeAsync()
    {
        await using var stream = await ConnectAsync();
        if (stream is null)
            return;
        await SendAsync(stream, Hello, new { v = 1, client_id = application });
        if (await ReceiveAsync(stream, _stop.Token) is not { Kind: Message })
            return;
        using var closing = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token);
        var listening = ListenAsync(stream, closing.Token);
        Presence? shown = null;
        try
        {
            while (!listening.IsCompleted)
            {
                var wanted = _wanted;
                if (wanted != shown)
                {
                    await SendAsync(stream, Message, Describe(wanted));
                    shown = wanted;
                    if (wanted is null)
                        break;
                    await Task.Delay(BetweenChanges, closing.Token);
                    continue;
                }
                await Task.WhenAny(listening, _changed.WaitAsync(closing.Token));
            }
        }
        finally
        {
            await closing.CancelAsync();
        }
    }

    private async Task<NamedPipeClientStream?> ConnectAsync()
    {
        foreach (var name in Directory.EnumerateFiles(@"\\.\pipe\").Select(Path.GetFileName).OfType<string>().Where(name => name.StartsWith(pipe, StringComparison.Ordinal)).Order().Take(Pipes).ToList())
        {
            var stream = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.Asynchronous);
            try
            {
                await stream.ConnectAsync(1000, _stop.Token);
                return stream;
            }
            catch (Exception error) when (error is IOException or TimeoutException or UnauthorizedAccessException)
            {
                await stream.DisposeAsync();
            }
        }
        return null;
    }

    private async Task ListenAsync(Stream stream, CancellationToken stop)
    {
        try
        {
            while (await ReceiveAsync(stream, stop) is { } received && received.Kind != Goodbye)
                if (received.Kind == Ping)
                    await SendAsync(stream, Pong, received.Body);
        }
        catch (Exception error) when (error is IOException or OperationCanceledException or ObjectDisposedException or JsonException)
        {
        }
    }

    private static object Describe(Presence? presence) => new
    {
        cmd = "SET_ACTIVITY",
        nonce = Guid.NewGuid().ToString(),
        args = new
        {
            pid = Environment.ProcessId,
            activity = presence is null ? null : new
            {
                details = Fit(presence.Details),
                state = Fit(presence.State),
                timestamps = new { start = presence.Since.ToUnixTimeMilliseconds() },
                buttons = new[] { new { label = Button, url = Links.Home } },
                instance = false
            }
        }
    };

    private static string Fit(string text) => text.Length <= LongestText ? text : text[..(LongestText - 1)] + "…";

    private async Task SendAsync(Stream stream, int kind, object body)
    {
        var text = JsonSerializer.SerializeToUtf8Bytes(body);
        var message = new byte[text.Length + 8];
        BinaryPrimitives.WriteInt32LittleEndian(message, kind);
        BinaryPrimitives.WriteInt32LittleEndian(message.AsSpan(4), text.Length);
        text.CopyTo(message, 8);
        await _writing.WaitAsync(_stop.Token);
        try
        {
            await stream.WriteAsync(message, _stop.Token);
            await stream.FlushAsync(_stop.Token);
        }
        finally
        {
            _writing.Release();
        }
    }

    private static async Task<(int Kind, JsonElement Body)?> ReceiveAsync(Stream stream, CancellationToken stop)
    {
        var start = new byte[8];
        if (await stream.ReadAtLeastAsync(start, start.Length, false, stop) < start.Length)
            return null;
        var length = BinaryPrimitives.ReadInt32LittleEndian(start.AsSpan(4));
        if (length is < 0 or > LongestMessage)
            return null;
        var body = new byte[length];
        if (await stream.ReadAtLeastAsync(body, length, false, stop) < length)
            return null;
        return (BinaryPrimitives.ReadInt32LittleEndian(start), length == 0 ? default : JsonSerializer.Deserialize<JsonElement>(body));
    }
}
