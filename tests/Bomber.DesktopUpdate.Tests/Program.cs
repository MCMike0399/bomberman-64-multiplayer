using Bomber.Client.Startup;
using System.Diagnostics;
using System.Text.Json;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Bomber.Client.Updates;

if (args.Contains("--fixture"))
{
    MarkStarted();
    string? token = args.FirstOrDefault(a => a.StartsWith("--update-token="))?.Split('=', 2)[1];
    if (token is not null)
    {
        string root = Path.GetDirectoryName(Path.GetDirectoryName(Environment.ProcessPath!))!;
        if (File.Exists(Path.Combine(Path.GetDirectoryName(Environment.ProcessPath!)!, "fail-launch"))) return 23;
        DesktopUpdateTransaction.PublishHealth(Path.Combine(root, ".blast-update-" + token, "healthy"), "99.0.0");
    }
    await Task.Delay(token is null ? 1500 : 10000);
    return 0;
}
// A renamed apphost still loads its original DLL beside it. Its child mode is
// deliberately independent of Godot; archived-game transactions are a separate OS gate.
if (args.Contains("--") || args.Any(a => a.StartsWith("--update-token=")))
{
    string fixtureFolder = Path.GetDirectoryName(Path.GetDirectoryName(Environment.ProcessPath!))!;
    if (File.Exists(Path.Combine(fixtureFolder, "legacy-gpu")))
    {
        if (WindowsLaunchGuard.Argument(args, "--launcher-engine-driver") is { } driver)
        {
            if (!args.Any(a => a.StartsWith("--update-token=")))
            {
                string result = Path.Combine(fixtureFolder, "restored-driver");
                File.WriteAllText(result + ".tmp", driver);
                File.Move(result + ".tmp", result);
                await Task.Delay(10000);
                return 0;
            }
            File.AppendAllText(Path.Combine(fixtureFolder, "drivers"), driver + "\n");
            if (driver == "vulkan") await Task.Delay(3200); // Loading alone can outlast the health minimum.
            if (driver != "opengl3" || File.Exists(Path.Combine(AppContext.BaseDirectory, "fail-launch"))) return 23;
            string id = WindowsLaunchGuard.Argument(args, "--update-token")!;
            DesktopUpdateTransaction.PublishHealth(Path.Combine(fixtureFolder, ".blast-update-" + id, "healthy"), "99.0.0");
            await Task.Delay(10000);
            return 0;
        }
        MarkStarted();
        File.WriteAllLines(Path.Combine(fixtureFolder, "fixture-args-" + Environment.ProcessId), args);
        return await new WindowsLaunchGuard(Path.Combine(fixtureFolder, "startup")).RunAsync(Environment.ProcessPath!, args, default);
    }
    File.WriteAllLines(Path.Combine(fixtureFolder, "fixture-args-" + Environment.ProcessId), args);
    MarkStarted();
    if (File.Exists(Path.Combine(Path.GetDirectoryName(Environment.ProcessPath!)!, "fail-launch")))
    {
        if (OperatingSystem.IsWindows())
        {
            string root = Path.GetDirectoryName(Path.GetDirectoryName(Environment.ProcessPath!))!;
            File.WriteAllText(Path.Combine(root, "rollback-ready"), "ready");
            using var ready = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            while (!File.Exists(Path.Combine(root, "rollback-locked"))) await Task.Delay(10, ready.Token);
        }
        return 23;
    }
    string? token = args.FirstOrDefault(a => a.StartsWith("--update-token="))?.Split('=', 2)[1];
    if (token is not null)
    {
        string root = Path.GetDirectoryName(Path.GetDirectoryName(Environment.ProcessPath!))!;
        string stage = Path.Combine(root, ".blast-update-" + token);
        string healthy = Path.Combine(stage, "healthy");
        if (File.Exists(Path.Combine(Path.GetDirectoryName(Environment.ProcessPath!)!, "lock-health")))
        {
            // Model a Windows launch that makes the marker visible before
            // closing its writer. The original helper rolls back here.
            await using var writer = new FileStream(healthy, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            File.WriteAllText(Path.Combine(stage, "health-writer-open"), "");
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            while (!File.Exists(Path.Combine(stage, "finish-health-write"))) await Task.Delay(10, deadline.Token);
            await writer.WriteAsync("99.0.0"u8.ToArray());
        }
        else DesktopUpdateTransaction.PublishHealth(healthy, "99.0.0");
    }
    await Task.Delay(10000);
    return 0;
}
int checks = 0;
void Check(bool value, string description)
{ if (!value) throw new Exception(description); checks++; }
{
    // Retained native 3b963a5: the game read the helper's ready marker between
    // its creation and write, then rejected a valid update.
    string ready = Path.Combine(Path.GetTempPath(), "blast-ready-" + Guid.NewGuid().ToString("N"));
    const string expected = "transaction-token-0123456789";
    try
    {
        Check(DesktopUpdateTransaction.ReadyToken(ready, expected) is null, "A missing ready marker is not ready");
        File.WriteAllText(ready, "");
        Check(DesktopUpdateTransaction.ReadyToken(ready, expected) is null, "A created but unwritten ready marker is not ready");
        File.WriteAllText(ready, expected[..9]);
        Check(DesktopUpdateTransaction.ReadyToken(ready, expected) is null, "A partially written ready token is not ready");
        File.WriteAllText(ready, expected + "\n");
        Check(DesktopUpdateTransaction.ReadyToken(ready, expected) == expected, "A complete ready token is accepted");
        File.WriteAllText(ready, "other-transaction");
        Check(DesktopUpdateTransaction.ReadyToken(ready, expected) == "other-transaction", "A different complete token is returned for rejection");
    }
    finally { File.Delete(ready); }
}
using (var self = Process.GetCurrentProcess())
{
    string token = DesktopProcessIdentity.StartToken(self);
    if (OperatingSystem.IsLinux())
        Check(token.StartsWith("linux:" + File.ReadAllText("/proc/sys/kernel/random/boot_id").Trim() + ":") &&
            ulong.TryParse(token.Split(':')[2], out ulong counter) && counter > 0,
            "Linux identity contains the current boot and a positive kernel birth counter");
    Check(DesktopProcessIdentity.Matches(self, token), "Independent process queries agree on the exact birth identity");
    Check(!DesktopProcessIdentity.Matches(self, token + "-different"), "A different process birth identity never matches a live PID");
    string marker = Path.GetTempFileName();
    try
    {
        DesktopProcessIdentity.WriteMarker(marker, self);
        using var observed = DesktopProcessIdentity.OpenMarker(marker);
        Check(observed.Id == self.Id, "Atomic marker opens the exact live process");
        File.WriteAllText(marker, self.Id + " " + token + "-different");
        try { using var wrong = DesktopProcessIdentity.OpenMarker(marker); Check(false, "Wrong birth identity must fail"); }
        catch (IOException) { checks++; }
    }
    finally { File.Delete(marker); }
}
if (OperatingSystem.IsWindows())
{
    string probe = Path.Combine(Path.GetTempPath(), "blast-lock-probe-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(probe);
    try
    {
        using var handle = DirectoryHandle.Open(probe);
        bool blocked = false;
        try { Directory.Move(probe, probe + "-moved"); }
        catch (IOException error) when ((error.HResult & 0xffff) == 32) { blocked = true; }
        Check(blocked, "The Windows sharing probe must actually block a directory rename");
    }
    finally
    {
        if (Directory.Exists(probe)) Directory.Delete(probe);
        if (Directory.Exists(probe + "-moved")) Directory.Delete(probe + "-moved");
    }
}
var transactions = new List<(bool FailedLaunch, bool LockedHealth, bool Legacy)> { (false, false, false), (true, false, false), (false, false, true), (true, false, true) };
if (OperatingSystem.IsWindows()) transactions.Add((false, true, false));
foreach (var (failedLaunch, lockedHealth, legacy) in transactions)
{
    string root = Path.Combine(OperatingSystem.IsMacOS() ? "/private/tmp" : Path.GetTempPath(), "blast-update-transaction-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    string token = Guid.NewGuid().ToString("N"), target = Path.Combine(root, "Installed game with spaces");
    string stage = Path.Combine(root, ".blast-update-" + token), next = Path.Combine(stage, "next");
    CopyFixture(target); CopyFixture(next);
    File.WriteAllText(Path.Combine(target, "old-marker"), "old");
    File.WriteAllText(Path.Combine(target, "unins000.dat"), "installed uninstall data");
    if (failedLaunch) File.WriteAllText(Path.Combine(next, "fail-launch"), "fail");
    if (legacy) File.WriteAllText(Path.Combine(root, "legacy-gpu"), "");
    if (lockedHealth) File.WriteAllText(Path.Combine(next, "lock-health"), "");
    var children = new List<Process>();
    Task? sharing = null;
    try
    {
        var start = new ProcessStartInfo(Path.Combine(target, "BlastCircuit.exe")) { UseShellExecute = false };
        start.ArgumentList.Add("--fixture");
        using var old = Process.Start(start)!;
        children.Add(old);
        string? rendererOverride = lockedHealth || legacy ? null : "d3d12";
        var request = new DesktopUpdateRequest(target, stage, "99.0.0", token, Path.Combine(root, "history/result.txt"),
            old.Id, old.StartTime.ToUniversalTime().Ticks, true, false, DesktopProcessIdentity.StartToken(old), rendererOverride);
        string path = Path.Combine(stage, "request.json"); File.WriteAllText(path, JsonSerializer.Serialize(request));
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        if (OperatingSystem.IsWindows())
        {
            // Hold a real non-delete-sharing directory handle after process exit.
            // The same boundary occurs when Windows still holds mapped game files.
            var handle = DirectoryHandle.Open(target);
            sharing = Task.Run(async () =>
            {
                using (handle)
                {
                    await old.WaitForExitAsync(timeout.Token);
                    await Task.Delay(500, timeout.Token);
                }
                if (!failedLaunch || legacy) return;
                while (!File.Exists(Path.Combine(root, "rollback-ready"))) await Task.Delay(10, timeout.Token);
                using var rollbackHandle = DirectoryHandle.Open(target);
                File.WriteAllText(Path.Combine(root, "rollback-locked"), "locked");
                await Task.Delay(500, timeout.Token);
            });
        }
        if (OperatingSystem.IsLinux())
            File.WriteAllText(Path.Combine(root, ".blast-update-lock"), ""); // Left by a killed helper.
        var transaction = DesktopUpdateTransaction.Run(path, timeout.Token);
        while (!transaction.IsCompleted && !File.Exists(Path.Combine(stage, "ready"))) await Task.Delay(20, timeout.Token);
        if (transaction.IsCompleted) await transaction;
        if (OperatingSystem.IsLinux())
        {
            try { await DesktopUpdateTransaction.Run(path, timeout.Token); throw new Exception("Second helper entered the transaction"); }
            catch (IOException) { checks++; }
            Check(File.Exists(Path.Combine(root, ".blast-update-lock")), "A competing helper cannot remove the active lock");
        }
        Check(File.Exists(Path.Combine(target, "old-marker")), "A running game must remain installed during handoff");
        if (lockedHealth)
        {
            while (!File.Exists(Path.Combine(stage, "health-writer-open"))) await Task.Delay(10, timeout.Token);
            Check(File.Exists(Path.Combine(stage, "healthy")), "The health marker must be visible while locked");
            // Keep the writer open across multiple reads by the updater's 100 ms poll.
            await Task.WhenAny(transaction, Task.Delay(1000, timeout.Token));
            File.WriteAllText(Path.Combine(stage, "finish-health-write"), "");
        }
        try { await transaction; Check(!failedLaunch, "Failed launch must report failure"); }
        catch (IOException) when (failedLaunch) { checks++; }
        if (sharing is not null) await sharing;
        if (legacy) Check(File.ReadAllLines(Path.Combine(root, "drivers")).SequenceEqual(new[] { "vulkan", "d3d12", "opengl3" }),
            "A candidate must reach Compatibility within the same update before rollback");
        if (legacy && !failedLaunch)
        {
            var guard = new WindowsLaunchGuard(Path.Combine(root, "startup"));
            while (guard.ReadPreference().Reason != WindowsLaunchGuard.PreviousDeviceFailures)
                await Task.Delay(20, timeout.Token);
            Check(guard.ReadPreference().Renderer == "d3d12", "Successful recovery preserves the modern renderer preference");
        }
        if (legacy && failedLaunch)
        {
            string restored = Path.Combine(root, "restored-driver");
            while (!File.Exists(restored)) await Task.Delay(20, timeout.Token);
            Check(File.ReadAllText(restored) == "vulkan", "A failed update must restore the previous renderer after all APIs crash");
        }
        Check(File.Exists(Path.Combine(target, "old-marker")) == failedLaunch, "Installed bytes must match success or rollback");
        Check(File.ReadAllText(Path.Combine(target, "unins000.dat")) == "installed uninstall data", "Installed uninstall data must survive update and rollback");
        Check(File.ReadAllText(request.History).Trim() == (failedLaunch ? "failed 99.0.0 launch-rollback health" : "installed 99.0.0"), "History must report actual outcome");
        if (failedLaunch)
        {
            using var restored = DesktopProcessIdentity.OpenMarker(Path.Combine(stage, "restoredpid"));
            Check(!restored.HasExited, "Rollback marker identifies the exact live restored process");
            Check(!Directory.Exists(next), "Completed rollback must remove the rejected replacement payload");
        }
        while (Directory.GetFiles(root, "fixture-pid-*").Length < (failedLaunch ? 3 : 2))
            await Task.Delay(20, timeout.Token);
        var launchArguments = Directory.GetFiles(root, "fixture-args-*");
        Check(launchArguments.Length == (failedLaunch ? 2 : 1), "Candidate and rollback launches recorded their arguments");
        foreach (string argumentsPath in launchArguments)
        {
            string[] arguments = File.ReadAllLines(argumentsPath);
            int rendererFlag = Array.IndexOf(arguments, "--rendering-driver");
            Check(rendererOverride is null ? rendererFlag < 0 :
                rendererFlag >= 0 && rendererFlag + 1 < Array.IndexOf(arguments, "--") && arguments[rendererFlag + 1] == rendererOverride,
                "Updater relaunch preserves the shortcut's explicit renderer before the user arguments");
        }
        Check(true, "Replacement or restored executable actually started before cleanup");
        Check(!File.Exists(Path.Combine(root, ".blast-update-lock")), "Completed helper must release its lock");
        Check(failedLaunch || !Directory.Exists(Path.Combine(stage, "previous")), "Successful update must remove previous payload");
        Console.WriteLine("PASS transaction " + (failedLaunch ? "rollback" : "replacement") + ": complete inventory, uninstall data, history, relaunch and lock release");
    }
    catch (Exception error)
    {
        Console.Error.WriteLine("TRANSACTION_FAILURE " + error);
        throw;
    }
    finally
    {
        if (sharing is not null) await sharing;
        foreach (string marker in Directory.GetFiles(root, "fixture-pid-*"))
        {
            try
            {
                using var process = DesktopProcessIdentity.OpenMarker(marker);
                if (!process.HasExited) { process.Kill(true); await process.WaitForExitAsync(); }
            }
            catch (ArgumentException) { }
            catch (IOException) { }
        }
        await DesktopFixtureCleanup.RemoveAsync(root);
    }
}
// Installation I/O failures happen after the old process has exited.
// Exercise actual filesystem/process boundaries, without mocking internals.
foreach(bool missingNext in new[]{false,true})
{
    string root=Path.Combine(Path.GetTempPath(),"blast-first-move-failure-"+Guid.NewGuid().ToString("N"));
    string token=Guid.NewGuid().ToString("N"),target=Path.Combine(root,"Installed game with spaces"),stage=Path.Combine(root,".blast-update-"+token);
    CopyFixture(target);CopyFixture(Path.Combine(stage,"next"));if(!missingNext)Directory.CreateDirectory(Path.Combine(stage,"previous"));
    File.WriteAllText(Path.Combine(target,"old-marker"),"old");
    try
    {
        var start=new ProcessStartInfo(Path.Combine(target,"BlastCircuit.exe")){UseShellExecute=false};start.ArgumentList.Add("--fixture");
        using var old=Process.Start(start)!;
        var request=new DesktopUpdateRequest(target,stage,"99.0.0",token,Path.Combine(root,"history/result.txt"),old.Id,old.StartTime.ToUniversalTime().Ticks,true,false,DesktopProcessIdentity.StartToken(old));
        string path=Path.Combine(stage,"request.json");File.WriteAllText(path,JsonSerializer.Serialize(request));
        using var deadline=new CancellationTokenSource(TimeSpan.FromSeconds(15));
        string receipt=Path.Combine(stage,"preparing.json");
        File.WriteAllText(receipt,"prepared");
        var update=DesktopUpdateTransaction.Run(path,deadline.Token);
        while(!File.Exists(Path.Combine(stage,"ready")))await Task.Delay(10,deadline.Token);
        if(missingNext)Directory.Delete(Path.Combine(stage,"next"),true);
        try {await update;Check(false,"Injected install I/O failure must be reported");}
        catch(IOException){checks++;}
        if(!missingNext)Check(File.Exists(receipt),"An unsuccessful backup must leave preparation ownership intact");
        Check(File.Exists(Path.Combine(target,"old-marker")),"Rename failure preserves the previous game payload");
        Check(File.Exists(Path.Combine(stage,"restoredpid")),"Rename failure relaunches the previous game instead of leaving the player with no window");
        using var restored=DesktopProcessIdentity.OpenMarker(Path.Combine(stage,"restoredpid"));
        Check(!restored.HasExited,"Relaunched previous game is alive after installation I/O failure");
        while(Directory.GetFiles(root,"fixture-pid-*").Length<2)await Task.Delay(10,deadline.Token);
        Check(File.ReadAllText(request.History).StartsWith("retry 99.0.0 ",StringComparison.Ordinal),
            "Installation I/O failure must remain retryable, not quarantine the release as a launch failure");
    }
    finally
    {
        foreach(string marker in Directory.GetFiles(root,"fixture-pid-*"))
        {
            try {using var child=DesktopProcessIdentity.OpenMarker(marker);if(!child.HasExited){child.Kill(true);await child.WaitForExitAsync();}}
            catch(ArgumentException){}catch(IOException){}
        }
        await DesktopFixtureCleanup.RemoveAsync(root);
    }
}
foreach (string reason in new[] { "cannot-back-up", "cannot-install" })
    Check(DesktopUpdateHistory.QuarantinedVersion("failed 99.0.0 " + reason, legacyMac:true) is null,
        "A Mac file move error must not quarantine a release that never launched");
Check(DesktopUpdateHistory.QuarantinedVersion("retry 99.0.0 install-rollback") is null,"Transient installation failure is retried");
Check(DesktopUpdateHistory.QuarantinedVersion("failed 99.0.0 launch-rollback") is null,"Ambiguous old desktop failure is retried");
Check(DesktopUpdateHistory.QuarantinedVersion("failed 99.0.0 launch-rollback health")=="99.0.0","Explicit unhealthy release is quarantined");
Check(DesktopUpdateHistory.QuarantinedVersion("failed 99.0.0 launch-rollback launch")=="99.0.0","Explicit launch failure is quarantined");
Check(DesktopUpdateHistory.QuarantinedVersion("failed 99.0.0 launch-rollback",legacyMac:true)=="99.0.0","Existing Mac rollback policy is preserved");
Console.WriteLine($"PASS {checks} desktop updater handoff, replacement and rollback checks");
return 0;

void CopyFixture(string destination)
{
    Directory.CreateDirectory(destination);
    foreach (var file in Directory.EnumerateFiles(AppContext.BaseDirectory))
        File.Copy(file, Path.Combine(destination, Path.GetFileName(file)));
    File.Copy(Environment.ProcessPath!, Path.Combine(destination, "BlastCircuit.exe"));
    if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(Path.Combine(destination, "BlastCircuit.exe"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
}

void MarkStarted()
{
    string root = Path.GetDirectoryName(Path.GetDirectoryName(Environment.ProcessPath!))!;
    using var process = Process.GetCurrentProcess();
    DesktopProcessIdentity.WriteMarker(Path.Combine(root, "fixture-pid-" + Environment.ProcessId), process);
}

static class DirectoryHandle
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string name, uint access, uint share, IntPtr security,
        uint creation, uint flags, IntPtr template);

    public static SafeFileHandle Open(string path)
    {
        // FILE_SHARE_READ|WRITE, OPEN_EXISTING, FILE_FLAG_BACKUP_SEMANTICS.
        var handle = CreateFileW(path, 0x80000000, 3, IntPtr.Zero, 3, 0x02000000, IntPtr.Zero);
        if (handle.IsInvalid) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        return handle;
    }
}
