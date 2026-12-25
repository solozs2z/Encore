using System.Runtime.InteropServices;
using System.Text;

namespace Encore.Native;

public readonly record struct ProcessEntry(int Id, string Name, long Created, long Busy, long Memory);

internal static class ProcessTable
{
    private const int AllProcesses = 5;
    private const int TooSmall = unchecked((int)0xC0000004);
    private const uint LimitedInformation = 0x1000;

    private static int _size = 1 << 20;

    public static Dictionary<int, ProcessEntry> Read()
    {
        while (true)
        {
            var buffer = Marshal.AllocHGlobal(_size);
            try
            {
                var status = NtQuerySystemInformation(AllProcesses, buffer, _size, out var needed);
                if (status == TooSmall)
                {
                    _size = needed + (1 << 17);
                    continue;
                }
                return status == 0 ? Parse(buffer) : [];
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }
    }

    public static string? PathOf(int id)
    {
        var process = OpenProcess(LimitedInformation, false, id);
        if (process == IntPtr.Zero)
            return null;
        try
        {
            var text = new StringBuilder(1024);
            var length = text.Capacity;
            return QueryFullProcessImageName(process, 0, text, ref length) ? text.ToString() : null;
        }
        finally
        {
            CloseHandle(process);
        }
    }

    private static Dictionary<int, ProcessEntry> Parse(IntPtr buffer)
    {
        var found = new Dictionary<int, ProcessEntry>();
        for (var at = buffer; ;)
        {
            var row = Marshal.PtrToStructure<Row>(at);
            var name = row.NameText == IntPtr.Zero ? "" : Marshal.PtrToStringUni(row.NameText, row.NameLength / 2);
            if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                name = name[..^4];
            found[(int)row.Id] = new ProcessEntry((int)row.Id, name, row.Created, row.User + row.Kernel, row.PrivateMemory);
            if (row.Next == 0)
                return found;
            at += (int)row.Next;
        }
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct Row
    {
        [FieldOffset(0)] public uint Next;
        [FieldOffset(8)] public long PrivateMemory;
        [FieldOffset(32)] public long Created;
        [FieldOffset(40)] public long User;
        [FieldOffset(48)] public long Kernel;
        [FieldOffset(56)] public ushort NameLength;
        [FieldOffset(64)] public IntPtr NameText;
        [FieldOffset(80)] public IntPtr Id;
    }

    [DllImport("ntdll.dll")]
    private static extern int NtQuerySystemInformation(int kind, IntPtr buffer, int size, out int needed);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, int id);

    [DllImport("kernel32.dll", EntryPoint = "QueryFullProcessImageNameW", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryFullProcessImageName(IntPtr process, uint flags, StringBuilder text, ref int length);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr handle);
}
