using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Bomber.Client.Telemetry;

internal static class WindowsTemperatures
{
    [SupportedOSPlatform("windows")]
    internal static Temperatures Read()
    {
        double? gpu = null;
        try { gpu = AdapterTemperature(); }
        catch (Exception e) when (e is EntryPointNotFoundException or DllNotFoundException) { }

        // Only consume sensors already published locally. ACPI thermal zones may be unrelated to the CPU.
        foreach (string provider in new[] { "LibreHardwareMonitor", "OpenHardwareMonitor" })
        {
            try
            {
                var sensors = PublishedTemperatures(provider);
                gpu ??= sensors.Gpu;
                if (sensors.Cpu != null) return new(sensors.Cpu, gpu);
            }
            catch (Exception e) when (e is COMException or UnauthorizedAccessException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException) { }
        }
        return new(null, gpu);
    }

    internal static Temperatures Include(Temperatures readings, string parent, string name, double value)
    {
        if (Temperatures.Valid(value) is not double degrees) return readings;
        if (parent.StartsWith("/gpu-", StringComparison.Ordinal) && name == "GPU Core")
            return readings with { Gpu = Math.Max(readings.Gpu ?? 0, degrees) };
        if ((parent.StartsWith("/intelcpu/", StringComparison.Ordinal) ||
             parent.StartsWith("/amdcpu/", StringComparison.Ordinal)) &&
            name is "CPU Package" or "Core (Tctl/Tdie)" or "Core (Tdie)" or "CPU Core")
            return readings with { Cpu = Math.Max(readings.Cpu ?? 0, degrees) };
        return readings;
    }

    [SupportedOSPlatform("windows")]
    private static Temperatures PublishedTemperatures(string provider)
    {
        var type = Type.GetTypeFromProgID("WbemScripting.SWbemLocator");
        if (type == null) return default;
        dynamic locator = Activator.CreateInstance(type)!;
        dynamic? service = null, rows = null;
        Temperatures readings = default;
        try
        {
            service = locator.ConnectServer(".", @"root\" + provider);
            rows = service.ExecQuery("SELECT Name,Value,Parent FROM Sensor WHERE SensorType='Temperature'");
            foreach (dynamic row in rows)
            {
                try
                {
                    if (row.Value is float value && row.Parent is string parent && row.Name is string name)
                        readings = Include(readings, parent, name, value);
                }
                finally { Marshal.ReleaseComObject(row); }
            }
            return readings;
        }
        finally
        {
            if (rows != null) Marshal.ReleaseComObject(rows);
            if (service != null) Marshal.ReleaseComObject(service);
            Marshal.ReleaseComObject(locator);
        }
    }

    // d3dkmthk.h: D3DKMTEnumAdapters opens every returned handle, including software adapters.
    private static double? AdapterTemperature()
    {
        if (D3DKMTEnumAdapters(out var list) != 0) return null;
        double? hottest = null;
        try
        {
            for (int i = 0; i < list.Count; i++)
            {
                var data = new PerformanceData();
                var query = new Query { Handle = list.Adapters[i].Handle, Type = 62, Size = Marshal.SizeOf<PerformanceData>() };
                query.Data = Marshal.AllocHGlobal(query.Size);
                try
                {
                    Marshal.StructureToPtr(data, query.Data, false);
                    if (D3DKMTQueryAdapterInfo(ref query) == 0 &&
                        Temperatures.Valid(Marshal.PtrToStructure<PerformanceData>(query.Data).DeciCelsius / 10d) is double degrees)
                        hottest = Math.Max(hottest ?? 0, degrees);
                }
                finally { Marshal.FreeHGlobal(query.Data); }
            }
            return hottest;
        }
        finally
        {
            for (int i = 0; i < list.Count; i++) D3DKMTCloseAdapter(ref list.Adapters[i].Handle);
        }
    }

    [StructLayout(LayoutKind.Sequential, Size = 20)]
    private struct Adapter { public uint Handle; }
    [StructLayout(LayoutKind.Sequential)]
    private struct AdapterList
    {
        public uint Count;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)] public Adapter[] Adapters;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct Query { public uint Handle, Type; public nint Data; public int Size; }
    [StructLayout(LayoutKind.Explicit, Size = 64)]
    private struct PerformanceData { [FieldOffset(56)] public uint DeciCelsius; }

    [DllImport("gdi32.dll")] private static extern int D3DKMTEnumAdapters(out AdapterList list);
    [DllImport("gdi32.dll")] private static extern int D3DKMTQueryAdapterInfo(ref Query query);
    [DllImport("gdi32.dll")] private static extern int D3DKMTCloseAdapter(ref uint handle);
}
