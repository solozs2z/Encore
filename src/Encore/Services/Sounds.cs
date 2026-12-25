using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Encore.Controls;
using Encore.Core;

namespace Encore.Services;

public enum Sound
{
    Click,
    Tab,
    On,
    Off,
    Done,
    Problem
}

public sealed class Sounds
{
    private const int Rate = 44100;
    private const uint FromMemory = 0x4;
    private const uint Later = 0x1;
    private const uint NoDefault = 0x2;

    private readonly SoundOptions _options;
    private readonly Lock _gate = new();
    private Dictionary<Sound, IntPtr> _ready = [];
    private double _volume = -1;

    public Sounds(SoundOptions options)
    {
        _options = options;
    }

    public event Action<Sound>? Played;

    public void Listen()
    {
        EventManager.RegisterClassHandler(typeof(ButtonBase), ButtonBase.ClickEvent, new RoutedEventHandler(OnClick), true);
        EventManager.RegisterClassHandler(typeof(SlideList), Selector.SelectionChangedEvent, new SelectionChangedEventHandler(OnSelected), true);
    }

    public void Play(Sound sound)
    {
        if (!_options.Enabled || _options.Volume <= 0)
            return;
        var volume = _options.Volume;
        Played?.Invoke(sound);
        Task.Run(() =>
        {
            lock (_gate)
            {
                if (volume != _volume)
                    Prepare(volume);
                PlaySound(_ready[sound], IntPtr.Zero, FromMemory | Later | NoDefault);
            }
        });
    }

    public static byte[] Make(Sound sound, double volume)
    {
        var notes = sound switch
        {
            Sound.Click => new Note[] { new(0, 1480, 0.020, 0.34, 0.5), new(0, 620, 0.030, 0.26, 0.1) },
            Sound.Tab => [new(0, 392, 0.055, 0.42, 0.25), new(0, 1174, 0.018, 0.14, 0)],
            Sound.On => [new(0, 587.33, 0.075, 0.42, 0.35), new(0.055, 880, 0.12, 0.42, 0.3)],
            Sound.Off => [new(0, 659.25, 0.07, 0.38, 0.3), new(0.055, 440, 0.11, 0.38, 0.25)],
            Sound.Done => [new(0, 523.25, 0.16, 0.34, 0.35), new(0.085, 659.25, 0.18, 0.34, 0.35), new(0.17, 783.99, 0.2, 0.34, 0.35), new(0.255, 1046.5, 0.42, 0.36, 0.3)],
            _ => [new(0, 233.08, 0.14, 0.46, 0.3), new(0.12, 196, 0.22, 0.46, 0.3)]
        };
        var length = notes.Max(note => note.Start + note.Decay * 5) + 0.01;
        var samples = new double[(int)(length * Rate)];
        foreach (var note in notes)
        {
            for (var i = (int)(note.Start * Rate); i < samples.Length; i++)
            {
                var time = (double)i / Rate - note.Start;
                var rise = Math.Min(1, time / 0.002);
                var body = Math.Sin(Math.Tau * note.Pitch * time) * Math.Exp(-time / note.Decay);
                var strike = Math.Sin(Math.Tau * note.Pitch * 3.94 * time) * Math.Exp(-time / (note.Decay * 0.16)) * note.Strike;
                samples[i] += (body + strike) * rise * note.Level;
            }
        }
        var tail = Math.Min(samples.Length, Rate / 200);
        for (var i = 0; i < tail; i++)
            samples[^(i + 1)] *= (double)i / tail;
        return Pack(samples, volume * volume);
    }

    private static byte[] Pack(double[] samples, double volume)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write("RIFF"u8);
        writer.Write(36 + samples.Length * 2);
        writer.Write("WAVEfmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(Rate);
        writer.Write(Rate * 2);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write("data"u8);
        writer.Write(samples.Length * 2);
        foreach (var sample in samples)
            writer.Write((short)(Math.Clamp(sample * volume, -1, 1) * short.MaxValue));
        writer.Flush();
        return stream.ToArray();
    }

    private void Prepare(double volume)
    {
        PlaySound(IntPtr.Zero, IntPtr.Zero, 0);
        foreach (var old in _ready.Values)
            Marshal.FreeHGlobal(old);
        _ready = Enum.GetValues<Sound>().ToDictionary(sound => sound, sound =>
        {
            var bytes = Make(sound, volume);
            var place = Marshal.AllocHGlobal(bytes.Length);
            Marshal.Copy(bytes, 0, place, bytes.Length);
            return place;
        });
        _volume = volume;
    }

    private void OnClick(object sender, RoutedEventArgs args)
    {
        if (args.OriginalSource != sender || sender is RepeatButton)
            return;
        Play(sender is ToggleButton toggle ? toggle.IsChecked == true ? Sound.On : Sound.Off : Sound.Click);
    }

    private void OnSelected(object sender, SelectionChangedEventArgs args)
    {
        if (args.OriginalSource == sender && sender is SlideList { IsLoaded: true } list && args.RemovedItems.Count > 0
            && (Mouse.LeftButton == MouseButtonState.Pressed && list.IsMouseOver || list.IsKeyboardFocusWithin && Keyboard.PrimaryDevice.IsKeyDown(Key.Down) | Keyboard.PrimaryDevice.IsKeyDown(Key.Up) | Keyboard.PrimaryDevice.IsKeyDown(Key.Left) | Keyboard.PrimaryDevice.IsKeyDown(Key.Right)))
            Play(Sound.Tab);
    }

    [DllImport("winmm.dll", EntryPoint = "PlaySoundW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PlaySound(IntPtr sound, IntPtr module, uint flags);

    private readonly record struct Note(double Start, double Pitch, double Decay, double Level, double Strike);
}
