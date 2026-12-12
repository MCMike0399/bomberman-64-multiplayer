using System.Globalization;
using System.Runtime.InteropServices;

namespace Bomber.Client.Telemetry;

internal static class LinuxTemperatures
{
    internal static Temperatures Read(string root, Func<double?> nvidia)
    {
        double? cpu = null, control = null, gpu = null;
        foreach (var device in Files(() => Directory.GetDirectories(root, "hwmon*")))
        {
            var driver = Text(Path.Combine(device, "name"));
            if (driver is not ("coretemp" or "k10temp" or "zenpower" or "x86_pkg_temp" or
                "amdgpu" or "nouveau" or "i915" or "xe")) continue;

            foreach (var input in Files(() => Directory.GetFiles(device, "temp*_input")))
            {
                var label = Text(input[..^5] + "label");
                bool processor = driver switch
                {
                    "coretemp" => label?.StartsWith("Package id ", StringComparison.Ordinal) == true,
                    "k10temp" or "zenpower" => label is "Tdie" or "Tctl",
                    "x86_pkg_temp" => true,
                    _ => false
                };
                bool graphics = driver is "amdgpu" or "nouveau" or "i915" or "xe" &&
                    (label is "edge" or "GPU" or "gt" || label == null && Path.GetFileName(input) == "temp1_input");
                if (!processor && !graphics) continue;
                if (!int.TryParse(Text(input), NumberStyles.Integer, CultureInfo.InvariantCulture, out var milli) ||
                    Temperatures.Valid(milli / 1000d) is not double degrees) continue;
                if (label == "Tctl") control = Math.Max(control ?? 0, degrees);
                else if (processor) cpu = Math.Max(cpu ?? 0, degrees);
                else gpu = Math.Max(gpu ?? 0, degrees);
            }
        }
        // Tctl can include a fan-control offset. Prefer the actual die reading.
        return new(cpu ?? control, gpu ?? nvidia());
    }

    private static string[] Files(Func<string[]> list)
    {
        try { return list(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return []; }
    }

    private static string? Text(string path)
    {
        try { return File.ReadAllText(path).Trim(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    internal static double? Nvidia()
    {
        try
        {
            if (nvmlInit_v2() != 0) return null;
            try
            {
                if (nvmlDeviceGetCount_v2(out var count) != 0) return null;
                double? hottest = null;
                for (uint i = 0; i < count; ++i)
                    if (nvmlDeviceGetHandleByIndex_v2(i, out var device) == 0 &&
                        nvmlDeviceGetTemperature(device, 0, out var temperature) == 0 &&
                        Temperatures.Valid(temperature) is double degrees)
                        hottest = Math.Max(hottest ?? 0, degrees);
                return hottest;
            }
            finally { nvmlShutdown(); }
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        { return null; }
    }

    private const string Nvml = "libnvidia-ml.so.1";
    [DllImport(Nvml)] private static extern int nvmlInit_v2();
    [DllImport(Nvml)] private static extern int nvmlShutdown();
    [DllImport(Nvml)] private static extern int nvmlDeviceGetCount_v2(out uint count);
    [DllImport(Nvml)] private static extern int nvmlDeviceGetHandleByIndex_v2(uint index, out nint device);
    [DllImport(Nvml)] private static extern int nvmlDeviceGetTemperature(nint device, uint sensor, out uint temperature);
}
