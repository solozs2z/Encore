using System.Buffers.Binary;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace Encore.Services;

public static class PingTools
{
    private static readonly (string Name, string Host)[] Regions =
    [
        ("Europe", "ping-eu.ds.on.epicgames.com"), ("NA East", "ping-nae.ds.on.epicgames.com"), ("NA Central", "ping-nac.ds.on.epicgames.com"), ("NA West", "ping-naw.ds.on.epicgames.com"),
        ("Oceania", "ping-oce.ds.on.epicgames.com"), ("Brazil", "ping-br.ds.on.epicgames.com"), ("Asia", "ping-asia.ds.on.epicgames.com")
    ];

    private static readonly (string Name, string Address)[] Resolvers = [("Cloudflare", "1.1.1.1"), ("Google", "8.8.8.8"), ("Quad9", "9.9.9.9"), ("OpenDNS", "208.67.222.222")];

    private static readonly string[] Names = ["epicgames.com", "discord.com", "twitch.tv", "youtube.com", "steampowered.com"];

    public static IEnumerable<Tool> Create()
    {
        yield return Make("quick", "Ping test", "Checks your ping, how steady it is and lost packets", "Test", () => MeasureAsync([("Your router", Router()), ("Cloudflare", "1.1.1.1"), ("Google", "8.8.8.8")], 20));
        yield return Make("regions", "Fortnite region pings", "How far away Epic's servers are", "Test", () => MeasureAsync(Regions.Select(region => (region.Name, (string?)region.Host)), 5));
        yield return Make("epic", "Fortnite server status", "Asks Epic if its servers have problems", "Check", StatusAsync);
        yield return Make("loss", "Packet loss test", "Sends 200 small packets in 20 seconds. Even 1% lost feels like lag.", "Test", () => MeasureAsync([("Your router", Router()), ("Internet", "1.1.1.1")], 200));
        yield return Make("router", "Is it my Wi-Fi or my provider?", "Compares your home network with the internet", "Test", BlameAsync);
        yield return Make("busy", "Ping while downloading", "Shows if your ping jumps when someone uses the internet. Downloads up to 250 MB.", "Test", BusyAsync);
        yield return Make("dns", "Fastest DNS", "Finds which address book of the internet answers you first. It speeds up logins and websites, not your ping.", "Test", NamesAsync);
        yield return Make("route", "Route to the internet", "Shows each stop on the way and where it gets slow", "Test", RouteAsync);
        yield return Make("users", "Apps using the internet", "Lists the programs that are connected right now", "Show", () => Shell.ScriptAsync("Get-NetTCPConnection -State Established | Where-Object { $_.RemoteAddress -notmatch '^(127\\.|::1)' } | Group-Object OwningProcess | Sort-Object Count -Descending | ForEach-Object { $p = Get-Process -Id $_.Name; if ($p) { '{0}: {1} connections' -f $p.ProcessName, $_.Count } } | Select-Object -Unique"));
        yield return Make("details", "Connection details", "Your network card, link speed and DNS", "Show", () => Task.Run(Details));
        yield return Make("mtu", "Packet size test", "Finds the largest packet that gets through. 1500 is normal on cable and 1492 on some DSL lines.", "Test", () => Task.Run(PacketSize));
        yield return Make("wifi", "Wi-Fi signal", "Signal strength, channel and speed", "Show", () => Shell.ReadAsync("netsh.exe", "wlan show interfaces")) with { Applies = () => PartCheck.OnWifi };
        yield return Make("flush", "Clear the DNS cache", "Fixes websites and logins that stopped loading after a change", "Clear", async () => await Shell.ReadAsync("ipconfig.exe", "/flushdns"));
    }

    private static Tool Make(string key, string title, string detail, string button, Func<Task<string>> run) => new("ping-" + key, title, detail, Groups.Ping) { Button = button, Run = run };

    private static async Task<string> StatusAsync()
    {
        try
        {
            using var web = Web.Create("https://status.epicgames.com/");
            using var answer = JsonDocument.Parse(await web.GetStringAsync("api/v2/summary.json"));
            var parts = answer.RootElement.GetProperty("components").EnumerateArray()
                .Select(part => (Id: part.GetProperty("id").GetString(), Group: part.GetProperty("group_id").GetString(), Name: part.GetProperty("name").GetString(), State: part.GetProperty("status").GetString()))
                .ToList();
            var game = parts.FirstOrDefault(part => part is { Name: "Fortnite", Group: null }).Id;
            var lines = parts.Where(part => game is not null && part.Group == game).Select(part => $"{part.Name}: {(part.State == "operational" ? "works" : part.State?.Replace('_', ' '))}").ToList();
            return lines.Count > 0 ? string.Join('\n', lines) : "Epic didn't say how Fortnite is doing.";
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return "Epic's status page didn't answer. Check your internet.";
        }
    }

    private static string? Router() => NetworkInterface.GetAllNetworkInterfaces()
        .Where(network => network.OperationalStatus == OperationalStatus.Up)
        .SelectMany(network => network.GetIPProperties().GatewayAddresses)
        .Select(gateway => gateway.Address)
        .FirstOrDefault(address => address.AddressFamily == AddressFamily.InterNetwork && !address.Equals(IPAddress.Any))?.ToString();

    private static async Task<string> MeasureAsync(IEnumerable<(string Name, string? Host)> places, int count)
    {
        var lines = await Task.WhenAll(places.Where(place => place.Host is not null).Select(async place => (place.Name, Result: await SendAsync(place.Host!, count))));
        return string.Join('\n', lines.Select(line => $"{line.Name}: {line.Result}"));
    }

    private static async Task<Reply> SendAsync(string host, int count, CancellationToken stop = default)
    {
        var times = new List<double>();
        var sent = 0;
        using var ping = new Ping();
        for (; sent < count && !stop.IsCancellationRequested; sent++)
        {
            try
            {
                var clock = Stopwatch.StartNew();
                var reply = await ping.SendPingAsync(host, 1000);
                if (reply.Status == IPStatus.Success)
                    times.Add(Math.Min(clock.Elapsed.TotalMilliseconds, reply.RoundtripTime + 1));
            }
            catch (PingException)
            {
                break;
            }
            await Task.Delay(100, CancellationToken.None);
        }
        return new Reply(times, sent);
    }

    private static async Task<string> BlameAsync()
    {
        if (Router() is not { } router)
            return "Encore couldn't find your router.";
        var results = await Task.WhenAll(SendAsync(router, 40), SendAsync("1.1.1.1", 40));
        var verdict = results[0].Times.Count == 0 ? "Your router doesn't answer pings, so only the internet result counts."
            : results[0].Average > 8 || results[0].Lost > 0 ? "The trouble starts at home. Use a cable, or move closer to your router."
            : results[1].Lost > 1 || results[1].Swing > 15 ? "Your home network is fine. The trouble is at your provider."
            : "Both look good.";
        return $"{verdict}\nYour router: {results[0]}\nInternet: {results[1]}";
    }

    private static async Task<string> BusyAsync()
    {
        var calm = await SendAsync("1.1.1.1", 20);
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        var load = LoadAsync(stop);
        await Task.Delay(300);
        var busy = await SendAsync("1.1.1.1", 60, stop.Token);
        await stop.CancelAsync();
        var bytes = await load;
        if (calm.Times.Count == 0 || busy.Times.Count == 0 || bytes < 1_000_000)
            return "The test couldn't reach the internet properly. Try again.";
        var rise = busy.Average - calm.Average;
        var verdict = rise > 30 ? "Your ping rises a lot. Turn on Smart Queue or QoS in your router, or stop downloads while you play."
            : rise > 10 ? "Your ping rises a little when the internet is busy."
            : "Your ping stays steady, even when the internet is busy.";
        return $"{verdict}\nQuiet: {calm}\nBusy: {busy}";
    }

    private static async Task<long> LoadAsync(CancellationTokenSource source)
    {
        var stop = source.Token;
        var total = 0L;
        try
        {
            using var client = Web.Create("https://speed.cloudflare.com/");
            var buffer = new byte[1 << 16];
            for (var part = 0; part < 5; part++)
            {
                using var response = await client.GetAsync("__down?bytes=50000000", HttpCompletionOption.ResponseHeadersRead, stop);
                await using var stream = await response.Content.ReadAsStreamAsync(stop);
                for (int read; (read = await stream.ReadAsync(buffer, stop)) > 0;)
                    total += read;
            }
            await source.CancelAsync();
        }
        catch (Exception error) when (error is OperationCanceledException or HttpRequestException or System.IO.IOException)
        {
        }
        return total;
    }

    private static async Task<string> NamesAsync()
    {
        var own = NetworkInterface.GetAllNetworkInterfaces()
            .Where(network => network.OperationalStatus == OperationalStatus.Up && network.GetIPProperties().GatewayAddresses.Count > 0)
            .SelectMany(network => network.GetIPProperties().DnsAddresses)
            .FirstOrDefault(address => address.AddressFamily == AddressFamily.InterNetwork)?.ToString();
        var list = Resolvers.Where(resolver => resolver.Address != own).Append(("Yours now", own ?? "")).Where(resolver => resolver.Item2.Length > 0);
        var results = await Task.WhenAll(list.Select(async resolver => (Name: resolver.Item1, Address: resolver.Item2, Time: await AskAsync(resolver.Item2))));
        return string.Join('\n', results.OrderBy(result => result.Time ?? double.MaxValue).Select(result => $"{result.Name} ({result.Address}): {(result.Time is { } time ? $"{time:0} ms" : "no answer")}"));
    }

    private static async Task<double?> AskAsync(string server)
    {
        var times = new List<double>();
        using var socket = new UdpClient();
        socket.Connect(server, 53);
        foreach (var name in Names.Concat(Names))
        {
            var id = (ushort)Random.Shared.Next(ushort.MaxValue);
            var question = new List<byte>(new byte[12]);
            foreach (var part in name.Split('.'))
            {
                question.Add((byte)part.Length);
                question.AddRange(Encoding.ASCII.GetBytes(part));
            }
            question.AddRange([0, 0, 1, 0, 1]);
            var packet = question.ToArray();
            BinaryPrimitives.WriteUInt16BigEndian(packet, id);
            packet[2] = 1;
            packet[5] = 1;
            try
            {
                using var limit = new CancellationTokenSource(1000);
                var clock = Stopwatch.StartNew();
                await socket.SendAsync(packet, limit.Token);
                while (BinaryPrimitives.ReadUInt16BigEndian((await socket.ReceiveAsync(limit.Token)).Buffer) != id)
                {
                }
                times.Add(clock.Elapsed.TotalMilliseconds);
            }
            catch (Exception error) when (error is OperationCanceledException or SocketException)
            {
            }
        }
        return times.Count < Names.Length ? null : times.Order().ElementAt(times.Count / 2);
    }

    private static async Task<string> RouteAsync()
    {
        await SendAsync("1.1.1.1", 2);
        var hops = await Task.WhenAll(Enumerable.Range(1, 20).Select(distance => Task.Run(() =>
        {
            using var ping = new Ping();
            var options = new PingOptions(distance, true);
            var best = long.MaxValue;
            PingReply reply;
            var tries = 0;
            do
            {
                var clock = Stopwatch.StartNew();
                reply = ping.Send("1.1.1.1", 1500, new byte[32], options);
                best = Math.Min(best, clock.ElapsedMilliseconds);
            }
            while (++tries < 3 && reply.Status is (IPStatus.TtlExpired or IPStatus.Success));
            return (distance, reply.Status, reply.Address, ElapsedMilliseconds: best);
        })));
        var end = hops.FirstOrDefault(hop => hop.Status == IPStatus.Success).distance;
        return string.Join('\n', hops.Where(hop => end == 0 || hop.distance <= end).Select(hop => $"{hop.distance}. {(hop.Status is IPStatus.TtlExpired or IPStatus.Success ? $"{hop.Address}, {hop.ElapsedMilliseconds} ms" : "keeps itself hidden")}"));
    }

    private static string Details() => string.Join("\n\n", NetworkInterface.GetAllNetworkInterfaces()
        .Where(network => network.OperationalStatus == OperationalStatus.Up && network.GetIPProperties().GatewayAddresses.Count > 0)
        .Select(network => $"{network.Description}\nLink speed: {network.Speed / 1_000_000:N0} Mbps\nRouter: {string.Join(", ", network.GetIPProperties().GatewayAddresses.Select(gateway => gateway.Address))}\nDNS: {string.Join(", ", network.GetIPProperties().DnsAddresses)}"));

    private static string PacketSize()
    {
        using var ping = new Ping();
        var (low, high) = (1200, 1500);
        bool Fits(int size) => ping.Send("1.1.1.1", 1000, new byte[size - 28], new PingOptions(64, true)).Status == IPStatus.Success;
        if (!Fits(low))
            return "The test couldn't reach the internet. Try again.";
        while (low < high)
        {
            var middle = (low + high + 1) / 2;
            if (Fits(middle))
                low = middle;
            else
                high = middle - 1;
        }
        return $"The largest packet that gets through is {low} bytes. {(low >= 1492 ? "That's normal." : "That's smaller than usual. A VPN is the most common reason.")}";
    }

    private sealed record Reply(IReadOnlyList<double> Times, int Sent)
    {
        public double Average => Times.Count == 0 ? 0 : Times.Average();
        public double Swing => Times.Count < 2 ? 0 : Times.Zip(Times.Skip(1), (first, second) => Math.Abs(first - second)).Average();
        public int Lost => Sent - Times.Count;

        public override string ToString() => Times.Count == 0 ? "no answer" : $"{Average:0} ms on average, {Times.Max():0} ms at worst, changes by {Swing:0.0} ms, {Lost} of {Sent} lost";
    }
}
