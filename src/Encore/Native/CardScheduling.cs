using System.Runtime.InteropServices;
using Encore.Services;
using Microsoft.Win32;

namespace Encore.Native;

public static class CardScheduling
{
    private const string Path = @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers";
    private const string Name = "HwSchMode";
    private const int Capabilities = 70;

    private static readonly Lazy<uint> Flags = new(Ask);

    public static bool Supported => (Flags.Value & 1) != 0;

    public static int? Chosen
    {
        get
        {
            using var key = Registry.LocalMachine.OpenSubKey(Path);
            return key?.GetValue(Name) as int?;
        }
    }

    public static bool On => Chosen is { } chosen ? chosen == 2 : (Flags.Value & 2) != 0;

    public static bool Choose(string value)
    {
        using var key = Registry.LocalMachine.OpenSubKey(Path, true);
        if (key is null)
            return false;
        if (value == RegistryArea.Missing)
            key.DeleteValue(Name, false);
        else if (value is "1" or "2")
            key.SetValue(Name, int.Parse(value), RegistryValueKind.DWord);
        else
            return false;
        return true;
    }

    private static uint Ask()
    {
        var open = new OpenRequest { Card = Hardware.Current.CardId };
        if (D3DKMTOpenAdapterFromLuid(ref open) != 0)
            return 0;
        var answer = Marshal.AllocHGlobal(sizeof(uint));
        try
        {
            Marshal.WriteInt32(answer, 0);
            var query = new Query { Adapter = open.Adapter, Kind = Capabilities, Data = answer, Size = sizeof(uint) };
            return D3DKMTQueryAdapterInfo(ref query) == 0 ? (uint)Marshal.ReadInt32(answer) : 0;
        }
        finally
        {
            Marshal.FreeHGlobal(answer);
            var close = open.Adapter;
            _ = D3DKMTCloseAdapter(ref close);
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct OpenRequest
    {
        public long Card;
        public uint Adapter;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Query
    {
        public uint Adapter;
        public int Kind;
        public IntPtr Data;
        public uint Size;
    }

    [DllImport("gdi32.dll")]
    private static extern int D3DKMTOpenAdapterFromLuid(ref OpenRequest request);

    [DllImport("gdi32.dll")]
    private static extern int D3DKMTQueryAdapterInfo(ref Query query);

    [DllImport("gdi32.dll")]
    private static extern int D3DKMTCloseAdapter(ref uint adapter);
}
