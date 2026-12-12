using Bomber.Client.Telemetry;

internal static class TemperatureChecks
{
    public static int Run()
    {
        int checks = 0;
        void Check(bool passed, string message)
        {
            if (!passed) throw new InvalidOperationException(message);
            checks++;
        }

        var root = Directory.CreateTempSubdirectory();
        try
        {
            void Device(int index, string driver, string label, string value)
            {
                var path = root.CreateSubdirectory($"hwmon{index}").FullName;
                File.WriteAllText(Path.Combine(path, "name"), driver);
                File.WriteAllText(Path.Combine(path, "temp1_label"), label);
                File.WriteAllText(Path.Combine(path, "temp1_input"), value);
            }
            Temperatures Read() => LinuxTemperatures.Read(root.FullName, () => null);
            Device(0, "nvme", "Composite", "97000");
            Device(1, "acpitz", "CPU", "55000");
            Check(Read() == default, "unrelated thermal zones and storage are unavailable");
            Device(2, "coretemp", "Package id 0", "64500\n");
            Device(3, "amdgpu", "edge", "51000");
            Check(Read() == new Temperatures(64.5, 51), "package and GPU millidegrees");
            Device(3, "amdgpu", "junction", "81000");
            Check(Read() == new Temperatures(64.5, null), "hotspot is not GPU edge");
            Device(2, "coretemp", "Package id 0", "offline");
            Device(3, "amdgpu", "edge", "0");
            Check(Read() == default, "lost and invalid readings do not stick");
            Device(2, "k10temp", "Tctl", "85000");
            Device(4, "k10temp", "Tdie", "65000");
            Check(LinuxTemperatures.Read(root.FullName, () => 47) == new Temperatures(65, 47), "die before fan offset, NVML fallback");
        }
        finally { root.Delete(true); }

        var windows = WindowsTemperatures.Include(default, "/intelcpu/0", "CPU Package", 55);
        windows = WindowsTemperatures.Include(windows, "/intelcpu/0", "Distance to TjMax", 85);
        windows = WindowsTemperatures.Include(windows, "/gpu-nvidia/0", "GPU Core", 49);
        Check(windows == new Temperatures(55, 49), "Windows uses only live component temperatures");
        Check(MacTemperatures.Decode(0x73703738, 0x8032) == 50.5, "SMC signed big-endian sp78");
        Check(MacTemperatures.Decode(0x666c7420, 0x42480000) == 50, "SMC native float");
        Check(MacTemperatures.Decode(0x666c7420, 0x7fc00000) == null, "reject NaN");

        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        int calls = 0;
        var sampler = new TemperatureSampler(() =>
        {
            if (Interlocked.Increment(ref calls) == 1)
            {
                entered.Set();
                release.Wait(TimeSpan.FromSeconds(5));
                return new(95, 87);
            }
            return calls == 2 ? new(63, 42) : throw new UnauthorizedAccessException();
        });
        sampler.Poll(100);
        Check(entered.Wait(TimeSpan.FromSeconds(2)), "sensor started off thread");
        sampler.Hide();
        sampler.Poll(3000);
        Check(sampler.Current == default && calls == 1, "no overlapping read on re-enable");
        release.Set();
        bool Until(long now, Temperatures expected) => SpinWait.SpinUntil(() =>
        {
            sampler.Poll(now);
            if (sampler.Current.Cpu == 95) throw new InvalidOperationException("hidden result resurfaced");
            return sampler.Current == expected;
        }, TimeSpan.FromSeconds(2));
        Check(Until(3000, new(63, 42)), "re-enable obtains a new reading");
        sampler.Poll(4999);
        Check(calls == 2, "rate limited");
        Check(Until(5000, default), "revoked permission clears readings");
        return checks;
    }
}
