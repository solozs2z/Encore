using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text;

namespace Encore.Native;

public readonly record struct DriverValue(uint Value, bool InProfile, bool ChosenByUser);

public sealed unsafe class NvidiaSession : IDisposable
{
    public const int NeedsAdministrator = -137;

    private const int SettingMissing = -160;
    private const int ProgramMissing = -166;
    private const int NameBytes = 4096;
    private const int SettingSize = 12320;
    private const int ProgramSize = 20492;
    private const int ProfileSize = 4116;
    private const int SettingIdAt = 4100;
    private const int LocationAt = 4108;
    private const int PredefinedAt = 4112;
    private const int CurrentAt = 8220;

    private static readonly delegate* unmanaged[Cdecl]<uint, IntPtr> Query = Load();

    private readonly IntPtr _session;
    private readonly string _program;
    private IntPtr _profile;

    private NvidiaSession(IntPtr session, string program)
    {
        _session = session;
        _program = program;
    }

    public static NvidiaSession? OpenGlobal() => Open("");

    public static NvidiaSession? Open(string program)
    {
        if (Query is null || Query(0x0150E828) == IntPtr.Zero || ((delegate* unmanaged[Cdecl]<int>)Query(0x0150E828))() != 0)
            return null;
        IntPtr handle;
        if (((delegate* unmanaged[Cdecl]<IntPtr*, int>)Query(0x0694D52E))(&handle) != 0)
            return null;
        var session = new NvidiaSession(handle, program);
        if (((delegate* unmanaged[Cdecl]<IntPtr, int>)Query(0x375DBD6B))(handle) == 0 && session.Find() is 0 or ProgramMissing)
            return session;
        session.Dispose();
        return null;
    }

    public DriverValue? Read(uint setting)
    {
        var profile = _profile;
        if (profile == IntPtr.Zero && ((delegate* unmanaged[Cdecl]<IntPtr, IntPtr*, int>)Query(0x617BFF9F))(_session, &profile) != 0)
            return null;
        var data = new byte[SettingSize];
        Stamp(data, SettingSize, 1);
        fixed (byte* pointer = data)
            if (((delegate* unmanaged[Cdecl]<IntPtr, IntPtr, uint, byte*, int>)Query(0x73BF8338))(_session, profile, setting, pointer) != 0)
                return null;
        var here = _profile != IntPtr.Zero && Number(data, LocationAt) == 0;
        return new DriverValue(Number(data, CurrentAt), here, here && Number(data, PredefinedAt) == 0);
    }

    public int Write(uint setting, uint value)
    {
        if (_profile == IntPtr.Zero && Create() is var created and not 0)
            return created;
        var data = new byte[SettingSize];
        Stamp(data, SettingSize, 1);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(SettingIdAt), setting);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(CurrentAt), value);
        fixed (byte* pointer = data)
            return ((delegate* unmanaged[Cdecl]<IntPtr, IntPtr, byte*, int>)Query(0x577DD202))(_session, _profile, pointer);
    }

    public int Clear(uint setting)
    {
        if (_profile == IntPtr.Zero)
            return 0;
        var result = ((delegate* unmanaged[Cdecl]<IntPtr, IntPtr, uint, int>)Query(0xE4A26362))(_session, _profile, setting);
        return result == SettingMissing ? 0 : result;
    }

    public int Save() => ((delegate* unmanaged[Cdecl]<IntPtr, int>)Query(0xFCBC7E14))(_session);

    public void Dispose() => ((delegate* unmanaged[Cdecl]<IntPtr, int>)Query(0xDAD9CFF8))(_session);

    private int Find()
    {
        if (_program.Length == 0)
        {
            IntPtr everything;
            var found = ((delegate* unmanaged[Cdecl]<IntPtr, IntPtr*, int>)Query(0x617BFF9F))(_session, &everything);
            _profile = everything;
            return found;
        }
        var name = Name(_program);
        var data = new byte[ProgramSize];
        Stamp(data, ProgramSize, 4);
        IntPtr profile;
        int result;
        fixed (byte* text = name, pointer = data)
            result = ((delegate* unmanaged[Cdecl]<IntPtr, byte*, IntPtr*, byte*, int>)Query(0xEEE566B2))(_session, text, &profile, pointer);
        if (result == 0)
            _profile = profile;
        return result;
    }

    private int Create()
    {
        var details = new byte[ProfileSize];
        Stamp(details, ProfileSize, 1);
        Name("Encore").CopyTo(details, 4);
        IntPtr profile;
        int result;
        fixed (byte* pointer = details)
            result = ((delegate* unmanaged[Cdecl]<IntPtr, byte*, IntPtr*, int>)Query(0xCC176068))(_session, pointer, &profile);
        if (result != 0)
            return result;
        var program = new byte[ProgramSize];
        Stamp(program, ProgramSize, 4);
        Name(_program).CopyTo(program, 8);
        fixed (byte* pointer = program)
            result = ((delegate* unmanaged[Cdecl]<IntPtr, IntPtr, byte*, int>)Query(0x4347A9DE))(_session, profile, pointer);
        if (result == 0)
            _profile = profile;
        return result;
    }

    private static byte[] Name(string text)
    {
        var bytes = new byte[NameBytes];
        Encoding.Unicode.GetBytes(text, bytes);
        return bytes;
    }

    private static void Stamp(byte[] data, int size, int version) => BinaryPrimitives.WriteInt32LittleEndian(data, size | version << 16);

    private static uint Number(byte[] data, int at) => BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(at));

    private static delegate* unmanaged[Cdecl]<uint, IntPtr> Load() =>
        NativeLibrary.TryLoad("nvapi64.dll", typeof(NvidiaSession).Assembly, DllImportSearchPath.System32, out var library)
        && NativeLibrary.TryGetExport(library, "nvapi_QueryInterface", out var query)
            ? (delegate* unmanaged[Cdecl]<uint, IntPtr>)query
            : null;
}
