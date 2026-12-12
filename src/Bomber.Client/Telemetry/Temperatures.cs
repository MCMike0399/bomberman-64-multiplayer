namespace Bomber.Client.Telemetry;

public readonly record struct Temperatures(double? Cpu, double? Gpu)
{
    internal static double? Valid(double value) => value is > 0 and <= 130 ? value : null;

    internal static Temperatures Read()
    {
        if (OperatingSystem.IsLinux()) return LinuxTemperatures.Read("/sys/class/hwmon", LinuxTemperatures.Nvidia);
        if (OperatingSystem.IsWindows()) return WindowsTemperatures.Read();
        if (OperatingSystem.IsMacOS()) return MacTemperatures.Read();
        return default;
    }
}
