using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Encore.Services;

public static partial class ShareCode
{
    private const string Start = "ENCORE-";
    private const string Letters = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
    private const int IdSize = 3;
    private const int CheckSize = 2;
    private const int MostSwitches = 2000;

    private static readonly string[] OwnPrograms = ["game-", "closed-", "notice-"];

    public static bool CanShare(string key) => !OwnPrograms.Any(start => key.StartsWith(start, StringComparison.Ordinal));

    public static string Create(IEnumerable<string> keys)
    {
        var ids = keys.Where(CanShare).Select(IdOf).Distinct().Order().Take(MostSwitches).ToList();
        if (ids.Count == 0)
            return "";
        var body = ids.SelectMany(id => new[] { (byte)(id >> 16), (byte)(id >> 8), (byte)id }).ToArray();
        return Start + Write([.. body, .. CheckOf(body)]);
    }

    public static IReadOnlyList<int>? Read(string text)
    {
        if (Pattern().Match(text) is not { Success: true } match || match.Groups[1].Length > MostSwitches * 5 + 10)
            return null;
        var bytes = Bytes(match.Groups[1].Value.ToUpperInvariant());
        if (bytes.Length <= CheckSize || (bytes.Length - CheckSize) % IdSize != 0)
            return null;
        var body = bytes[..^CheckSize];
        if (!CheckOf(body).AsSpan().SequenceEqual(bytes.AsSpan(body.Length)))
            return null;
        return body.Chunk(IdSize).Select(part => part[0] << 16 | part[1] << 8 | part[2]).Distinct().ToList();
    }

    public static int IdOf(string key)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(NetworkCard().Replace(key, "machine-card-*-")));
        return hash[0] << 16 | hash[1] << 8 | hash[2];
    }

    private static byte[] CheckOf(byte[] body) => SHA256.HashData(body)[..CheckSize];

    private static string Write(byte[] bytes)
    {
        var text = new StringBuilder();
        var (held, bits) = (0, 0);
        foreach (var part in bytes)
        {
            (held, bits) = ((held << 8 | part) & 0xFFFF, bits + 8);
            for (; bits >= 5; bits -= 5)
                text.Append(Letters[held >> (bits - 5) & 31]);
        }
        if (bits > 0)
            text.Append(Letters[held << (5 - bits) & 31]);
        return text.ToString();
    }

    private static byte[] Bytes(string text)
    {
        var bytes = new List<byte>();
        var (held, bits) = (0, 0);
        foreach (var letter in text)
        {
            var value = Letters.IndexOf(letter);
            if (value < 0)
                return [];
            (held, bits) = ((held << 5 | value) & 0xFFFF, bits + 5);
            if (bits < 8)
                continue;
            bits -= 8;
            bytes.Add((byte)(held >> bits));
        }
        return [.. bytes];
    }

    [GeneratedRegex(@"ENCORE-([0-9A-Z]+)", RegexOptions.IgnoreCase)]
    private static partial Regex Pattern();

    [GeneratedRegex(@"^machine-card-\d+-")]
    private static partial Regex NetworkCard();
}
