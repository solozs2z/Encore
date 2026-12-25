using System.Runtime.InteropServices;

namespace Encore.Native;

public interface IInputSettings
{
    int StickyKeys { get; set; }
    int FilterKeys { get; set; }
    int ToggleKeys { get; set; }
    int MouseKeys { get; set; }
    int[] Mouse { get; set; }
    bool Minimizing { get; set; }
    int this[uint get, uint set] { get; set; }
}

public sealed class InputSettings : IInputSettings
{
    private const uint SaveAndTell = 3;

    public int StickyKeys
    {
        get
        {
            var keys = new Sticky { Size = 8 };
            SystemParametersInfo(0x3A, 8, ref keys, 0);
            return keys.Flags;
        }
        set
        {
            var keys = new Sticky { Size = 8, Flags = value };
            SystemParametersInfo(0x3B, 8, ref keys, SaveAndTell);
        }
    }

    public int FilterKeys
    {
        get => ReadFilter().Flags;
        set
        {
            var keys = ReadFilter() with { Flags = value };
            SystemParametersInfo(0x33, 24, ref keys, SaveAndTell);
        }
    }

    public int ToggleKeys
    {
        get
        {
            var keys = new Sticky { Size = 8 };
            SystemParametersInfo(0x34, 8, ref keys, 0);
            return keys.Flags;
        }
        set
        {
            var keys = new Sticky { Size = 8, Flags = value };
            SystemParametersInfo(0x35, 8, ref keys, SaveAndTell);
        }
    }

    public int MouseKeys
    {
        get => ReadMouseKeys()[1];
        set
        {
            var keys = ReadMouseKeys();
            keys[1] = value;
            SystemParametersInfo(0x37, 28, keys, SaveAndTell);
        }
    }

    public bool Minimizing
    {
        get
        {
            var values = new[] { 8, 0 };
            SystemParametersInfo(0x48, 8, values, 0);
            return values[1] != 0;
        }
        set => SystemParametersInfo(0x49, 8, [8, value ? 1 : 0], SaveAndTell);
    }

    public int this[uint get, uint set]
    {
        get
        {
            var values = new int[1];
            SystemParametersInfo(get, 0, values, 0);
            return values[0];
        }
        set
        {
            if (set >= 0x1000)
                SystemParametersInfo(set, 0, value, SaveAndTell);
            else
                SystemParametersInfo(set, (uint)value, 0, SaveAndTell);
        }
    }

    public int[] Mouse
    {
        get
        {
            var values = new int[3];
            SystemParametersInfo(3, 0, values, 0);
            return values;
        }
        set => SystemParametersInfo(4, 0, value, SaveAndTell);
    }

    private static int[] ReadMouseKeys()
    {
        var keys = new int[7];
        keys[0] = 28;
        SystemParametersInfo(0x36, 28, keys, 0);
        return keys;
    }

    private static Filter ReadFilter()
    {
        var keys = new Filter { Size = 24 };
        SystemParametersInfo(0x32, 24, ref keys, 0);
        return keys;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Sticky
    {
        public int Size;
        public int Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Filter
    {
        public int Size;
        public int Flags;
        public int Wait;
        public int Delay;
        public int Repeat;
        public int Bounce;
    }

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(uint action, uint size, ref Sticky data, uint options);

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(uint action, uint size, ref Filter data, uint options);

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(uint action, uint size, [In, Out] int[] data, uint options);

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(uint action, uint size, nint data, uint options);
}
