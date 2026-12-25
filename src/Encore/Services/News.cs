using System.IO;
using System.Windows;

namespace Encore.Services;

public sealed record Release(string Version, IReadOnlyList<string> Notes);

public static class News
{
    public static string Version { get; } = typeof(News).Assembly.GetName().Version!.ToString(3);

    public static IReadOnlyList<Release> Read()
    {
        using var reader = new StreamReader(Application.GetResourceStream(new Uri("pack://application:,,,/Encore;component/CHANGELOG.md")).Stream);
        var releases = new List<Release>();
        var notes = new List<string>();
        while (reader.ReadLine() is { } line)
        {
            if (line.StartsWith("## "))
                releases.Add(new Release(line[3..].Trim(), notes = []));
            else if (line.StartsWith("- "))
                notes.Add(line[2..].Trim());
        }
        return releases;
    }
}
