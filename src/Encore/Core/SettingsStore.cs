using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Threading;

namespace Encore.Core;

public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly DispatcherTimer _debounce = new() { Interval = TimeSpan.FromMilliseconds(500) };

    public SettingsStore()
    {
        Directory.CreateDirectory(Folder);
        Current = Load();
        foreach (var section in Current.Sections())
            section.PropertyChanged += (_, _) => QueueSave();
        _debounce.Tick += (_, _) => Save();
    }

    public static string Folder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Encore");

    private static string FilePath => Path.Combine(Folder, "settings.json");

    private static string OldPath => Path.Combine(Folder, "settings-1.5.json");

    public EncoreSettings Current { get; }

    public void QueueSave()
    {
        _debounce.Stop();
        _debounce.Start();
    }

    public void Save()
    {
        _debounce.Stop();
        try
        {
            File.WriteAllText(FilePath + ".tmp", JsonSerializer.Serialize(Current, Json));
            File.Move(FilePath + ".tmp", FilePath, true);
        }
        catch (IOException)
        {
            QueueSave();
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private static EncoreSettings Load()
    {
        if (!File.Exists(FilePath))
            return new EncoreSettings();
        try
        {
            var text = File.ReadAllText(FilePath);
            if (!File.Exists(OldPath) && text.Contains("\"Lyrics\""))
                File.WriteAllText(OldPath, text);
            return JsonSerializer.Deserialize<EncoreSettings>(text, Json) ?? new EncoreSettings();
        }
        catch (Exception error) when (error is JsonException or IOException or NotSupportedException or UnauthorizedAccessException)
        {
            File.Copy(FilePath, FilePath + ".bad", true);
            return new EncoreSettings();
        }
    }
}
