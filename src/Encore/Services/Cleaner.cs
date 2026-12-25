using System.IO;

namespace Encore.Services;

public sealed record CleanArea(string Title, string Hint, bool Suggested, IReadOnlyList<string> Folders, string Pattern, TimeSpan Age);

public sealed record CleanResult(long Bytes, int Files, int Skipped);

public static class Cleaner
{
    private static readonly EnumerationOptions Everything = new()
    {
        RecurseSubdirectories = true,
        IgnoreInaccessible = true,
        AttributesToSkip = FileAttributes.ReparsePoint
    };

    public static IReadOnlyList<CleanArea> Areas { get; } = Find(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Path.GetTempPath());

    public static IReadOnlyList<CleanArea> Find(string local, string temporary)
    {
        var temp = Path.TrimEndingDirectorySeparator(Path.GetFullPath(temporary));
        var low = Path.Combine(Path.GetDirectoryName(local)!, "LocalLow", "NVIDIA", "PerDriverVersion", "DXCache");
        var areas = new List<CleanArea>();
        if (Path.GetFileName(temp).Equals("Temp", StringComparison.OrdinalIgnoreCase))
            areas.Add(new CleanArea("Temporary files", "Left behind by apps and installers. Only files older than a week.", true, [temp], "*", TimeSpan.FromDays(7)));
        areas.Add(new CleanArea("Crash reports", "Saved when an app crashed", true, [Path.Combine(local, "CrashDumps")], "*", TimeSpan.FromDays(1)));
        areas.Add(new CleanArea("Shader cache", "Only clear this if games look broken after a driver update. Games stutter until it's rebuilt.", false, [Path.Combine(local, "NVIDIA", "DXCache"), Path.Combine(local, "D3DSCache"), low], "*", TimeSpan.Zero));
        return areas;
    }

    public static long Measure(CleanArea area, CancellationToken stop)
    {
        var total = 0L;
        foreach (var file in Files(area))
        {
            stop.ThrowIfCancellationRequested();
            total += Size(file);
        }
        return total;
    }

    public static CleanResult Clean(CleanArea area)
    {
        var (bytes, files, skipped) = (0L, 0, 0);
        foreach (var file in Files(area))
        {
            var size = Size(file);
            try
            {
                file.Delete();
                bytes += size;
                files++;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                skipped++;
            }
        }
        foreach (var folder in area.Folders)
            RemoveEmpty(folder, area.Age);
        return new CleanResult(bytes, files, skipped);
    }

    private static IEnumerable<FileInfo> Files(CleanArea area)
    {
        var limit = DateTime.UtcNow - area.Age;
        return area.Folders
            .Where(IsPlainFolder)
            .SelectMany(folder => new DirectoryInfo(folder).EnumerateFiles(area.Pattern, Everything))
            .Where(file => file.LastWriteTimeUtc <= limit && file.CreationTimeUtc <= limit);
    }

    private static void RemoveEmpty(string root, TimeSpan age)
    {
        if (age == TimeSpan.Zero || !IsPlainFolder(root))
            return;
        var limit = DateTime.UtcNow - age;
        foreach (var folder in new DirectoryInfo(root).EnumerateDirectories("*", Everything).Where(folder => folder.CreationTimeUtc <= limit).OrderByDescending(folder => folder.FullName.Length).ToList())
        {
            try
            {
                if (!folder.EnumerateFileSystemInfos().Any())
                    folder.Delete();
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
            }
        }
    }

    private static bool IsPlainFolder(string path)
    {
        var folder = new DirectoryInfo(path);
        return folder.Exists && !folder.Attributes.HasFlag(FileAttributes.ReparsePoint);
    }

    private static long Size(FileInfo file)
    {
        try
        {
            return file.Length;
        }
        catch (IOException)
        {
            return 0;
        }
    }
}
