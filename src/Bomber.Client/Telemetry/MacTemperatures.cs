using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text;

namespace Bomber.Client.Telemetry;

internal static class MacTemperatures
{
    // AppleSMC keys vary by chip. Only request known CPU and GPU temperature keys.
    private static readonly string[] CpuKeys = ["Tp01", "Tp09", "Tp1h", "Te05", "Tf04", "Tp00", "Tp0O", "Tp0j", "Te07", "TC0D", "TC0P"];
    private static readonly string[] GpuKeys = ["Tg05", "Tg0f", "Tf14", "Tg0G", "Tg1U", "Tg0U", "Tg0d", "Tg1e", "TG0D", "TG0P"];

    internal static Temperatures Read()
    {
        var match = IOServiceMatching("AppleSMC");
        if (match == 0) return default;
        var service = IOServiceGetMatchingService(0, match);
        if (service == 0) return default;
        try
        {
            var task = NativeLibrary.GetExport(NativeLibrary.GetMainProgramHandle(), "mach_task_self_");
            if (IOServiceOpen(service, Marshal.ReadInt32(task), 0, out var connection) != 0) return default;
            try { return new(Hottest(connection, CpuKeys), Hottest(connection, GpuKeys)); }
            finally { IOServiceClose(connection); }
        }
        finally { IOObjectRelease(service); }
    }

    private static double? Hottest(uint connection, string[] keys)
    {
        double? hottest = null;
        foreach (var key in keys)
        {
            var request = new Message { Key = FourCC(key), Command = 9 }; // Read key metadata
            if (!Call(connection, request, out var info)) continue;
            bool floating = info.Type == FourCC("flt ") && info.Length == 4;
            if (!floating && !(info.Type == FourCC("sp78") && info.Length == 2)) continue;
            request.Command = 5; // Read bytes
            request.Length = info.Length;
            if (!Call(connection, request, out var result)) continue;
            if (Decode(info.Type, result.Bytes) is double degrees) hottest = Math.Max(hottest ?? 0, degrees);
        }
        return hottest;
    }

    internal static double? Decode(uint type, uint bytes)
    {
        if (type == FourCC("flt ")) return Temperatures.Valid(BitConverter.UInt32BitsToSingle(bytes));
        if (type == FourCC("sp78")) return Temperatures.Valid(BinaryPrimitives.ReverseEndianness((short)bytes) / 256d);
        return null;
    }

    private static uint FourCC(string key) => BinaryPrimitives.ReadUInt32BigEndian(Encoding.ASCII.GetBytes(key));

    private static bool Call(uint connection, Message input, out Message output)
    {
        nuint size = Message.Size;
        return IOConnectCallStructMethod(connection, 2, ref input, Message.Size, out output, ref size) == 0 &&
            size == Message.Size && output.Result == 0;
    }

    [StructLayout(LayoutKind.Explicit, Size = Size)]
    private struct Message
    {
        public const int Size = 80;
        [FieldOffset(0)] public uint Key;
        [FieldOffset(28)] public uint Length;
        [FieldOffset(32)] public uint Type;
        [FieldOffset(40)] public byte Result;
        [FieldOffset(42)] public byte Command;
        [FieldOffset(48)] public uint Bytes;
    }

    private const string IOKit = "/System/Library/Frameworks/IOKit.framework/IOKit";
    [DllImport(IOKit)] private static extern nint IOServiceMatching(string name);
    [DllImport(IOKit)] private static extern uint IOServiceGetMatchingService(uint port, nint match);
    [DllImport(IOKit)] private static extern int IOServiceOpen(uint service, int task, uint type, out uint connection);
    [DllImport(IOKit)] private static extern int IOServiceClose(uint connection);
    [DllImport(IOKit)] private static extern int IOObjectRelease(uint service);
    [DllImport(IOKit)] private static extern int IOConnectCallStructMethod(uint connection, uint selector,
        ref Message input, nuint length, out Message output, ref nuint size);
}
