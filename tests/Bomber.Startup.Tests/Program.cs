using System.Diagnostics;
using Bomber.Client.Startup;
using Bomber.Client.Updates;

if(WindowsLaunchGuard.Argument(args,"--hold-output")is {} releaseFile)
{
    using(var self=Process.GetCurrentProcess())DesktopProcessIdentity.WriteMarker(releaseFile+".ready",self);
    using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(10));
    while(!File.Exists(releaseFile))await Task.Delay(10,timeout.Token);
    return 0;
}
if(args.Contains("--fixture"))
{
    string output=args.First(a=>a.StartsWith("--fixture-output="))[17..];
    int driverIndex=Array.IndexOf(args,"--rendering-driver");string driver=args[driverIndex+1];
    string? marker=args.FirstOrDefault(a=>a.StartsWith("--launcher-marker="))?[18..];
    File.AppendAllText(output,driver+" marker="+(marker is not null&&File.Exists(marker))+"\n");
    if(WindowsLaunchGuard.Argument(args,"--launcher-engine-driver")!=driver)return 25;
    if(driver=="opengl3"&&(!args.Contains("--rendering-method")||args[Array.IndexOf(args,"--rendering-method")+1]!="gl_compatibility"))return 27;
    if(WindowsLaunchGuard.Argument(args,"--launcher-renderer-override")!=WindowsLaunchGuard.Argument(args,"--fixture-expected-override"))return 26;
    if(WindowsLaunchGuard.Argument(args,"--start-output-holder")is {} release)
    {
        var start=new ProcessStartInfo(Environment.ProcessPath!){UseShellExecute=false};
        start.ArgumentList.Add("--hold-output="+release);
        using var holder=Process.Start(start)??throw new IOException("Could not start the handoff fixture");
        using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(3));
        while(!File.Exists(release+".ready"))await Task.Delay(10,timeout.Token);
    }
    if(args.Contains("--fixture-healthy"))
    {
        // The parent records the child identity just after Process.Start.
        var deadline=Stopwatch.StartNew();
        while(!WindowsLaunchGuard.ReportHealthy(args,WindowsLaunchGuard.Argument(args,"--fixture-actual-driver")??driver,null))
        {
            if(deadline.Elapsed>TimeSpan.FromSeconds(3))return 24;
            await Task.Delay(10);
        }
        await Task.Delay(200); // Let the launcher consume the healthy acknowledgement.
    }
    return driver=="vulkan"||args.Contains("--fixture-crash")?23:0; // Abnormal first-frame exit, before any healthy acknowledgement.
}
string root=Path.Combine(Path.GetTempPath(),"blast-startup-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
int checks=0;
void Check(bool value,string text){if(!value)throw new Exception(text);checks++;}
try
{
    // Hold the child reader across the same overwrite used to bind the engine PID.
    string initial=Path.Combine(root,"boot-"+Guid.NewGuid().ToString("N")+".json");
    File.WriteAllText(initial,"{}");
    Task binding;
    using(var snapshot=new StreamReader(WindowsLaunchGuard.OpenMarkerSnapshot(initial)))
    {
        binding=WindowsLaunchGuard.BindEngineAsync(initial,new {enginePid=42},CancellationToken.None);
        Check(snapshot.ReadToEnd()=="{}", "A concurrent marker reader sees the intact initial snapshot");
    }
    await binding.WaitAsync(TimeSpan.FromSeconds(3));
    Check(File.ReadAllText(initial)=="{\"enginePid\":42}", "The launcher publishes the engine PID after the read");
    if(OperatingSystem.IsWindows())
    {
        using var locked=new FileStream(initial,FileMode.Open,FileAccess.Read,FileShare.Read);
        bool denied=false;
        try
        {
            await WindowsLaunchGuard.BindEngineAsync(initial,new {enginePid=43},CancellationToken.None)
                .WaitAsync(TimeSpan.FromSeconds(3));
        }
        catch(Exception error) when(error is IOException or UnauthorizedAccessException &&
            (error.HResult & 0xffff) is 5 or 32 or 33) {denied=true;}
        Check(denied && File.ReadAllText(initial)=="{\"enginePid\":42}" &&
            !Directory.EnumerateFiles(root,"*.tmp-*").Any(),
            "Persistent contention surfaces the error, preserves the marker and removes the temporary file");
    }
    string engine=Path.Combine(root,"BlastCircuit.Player.exe");
    foreach(string file in Directory.GetFiles(AppContext.BaseDirectory))File.Copy(file,Path.Combine(root,Path.GetFileName(file)));
    File.Copy(Environment.ProcessPath!,engine);if(!OperatingSystem.IsWindows())File.SetUnixFileMode(engine,UnixFileMode.UserRead|UnixFileMode.UserWrite|UnixFileMode.UserExecute);
    string output=Path.Combine(root,"engines.txt");var guard=new WindowsLaunchGuard(Path.Combine(root,"state"));
    using var deadline=new CancellationTokenSource(TimeSpan.FromSeconds(20));
    string[] childArgs=["--fixture","--fixture-output="+output];
    Check(await guard.RunAsync(engine,childArgs,deadline.Token,child=>
    {
        // Deterministically reproduce Linux removing /proc/PID/stat before
        // the launcher binds the child's identity. No startup sleep or retry.
        if(!child.WaitForExit(5000))throw new Exception("Injected early-crash child did not exit");
        return new EngineScope(()=>{});
    })==23,"An engine exiting before birth capture preserves its exact first-frame crash");
    Check(File.ReadAllLines(output)[0]=="vulkan marker=True","Crash guard marker exists before renderer process code executes");
    Check(await guard.RunAsync(engine,childArgs,deadline.Token)==0,"Next launch recovers through DirectX12");
    Check(File.ReadAllLines(output)[1].StartsWith("d3d12 ",StringComparison.Ordinal),"Recovered renderer is actually DirectX12");
    Check(await guard.RunAsync(engine,childArgs,deadline.Token)==0,"Recovered choice is remembered on later launch");
    Check(File.ReadAllLines(output)[2].StartsWith("d3d12 ",StringComparison.Ordinal),"Remembered choice remains DirectX12");
    guard.SelectRenderer("auto");
    Check(await guard.RunAsync(engine,[..childArgs,"--fixture-healthy"],deadline.Token)==23,"A post-health crash remains a failed process");
    Check(!Directory.EnumerateFiles(Path.Combine(root,"state"),"boot-*.json").Any(),"Healthy renderer acknowledgement clears the startup marker even if a later game crash occurs");
    Check(await guard.RunAsync(engine,[..childArgs,"--fixture-healthy"],deadline.Token)==23,"A later gameplay crash does not silently change the renderer");
    Check(File.ReadAllLines(output)[4].StartsWith("vulkan ",StringComparison.Ordinal),"Healthy startup retains Vulkan on next launch");
    Check(await guard.RunAsync(engine,["--headless",..childArgs],deadline.Token)==23,"Headless child exit is preserved");
    Check(File.ReadAllLines(output)[5]=="vulkan marker=False","Headless execution does not create a graphical startup crash marker");
    bool restored=false;
    Check(await guard.RunAsync(engine,["--headless",..childArgs],deadline.Token,_=>new EngineScope(()=>restored=true))==23,"The owned engine may fail after creating its lifetime guard");
    Check(restored,"Launcher-owned state is restored after an abnormal engine exit");
    Check(await guard.RunAsync(engine,["--rendering-driver","d3d12",..childArgs,"--fixture-expected-override=d3d12"],deadline.Token)==0,
        "An explicit DirectX 12 shortcut choice reaches the game as an update override");
    Check(guard.ReadPreference().Renderer=="auto","A shortcut's renderer choice does not change the saved preference");
    string release=Path.Combine(root,"release-output-holder");
    var handoff=guard.RunAsync(engine,["--rendering-driver","d3d12",..childArgs,"--fixture-expected-override=d3d12","--start-output-holder="+release],deadline.Token);
    Process? outputHolder=null;
    try
    {
        using var witnessTimeout=new CancellationTokenSource(TimeSpan.FromSeconds(4));
        while(!File.Exists(release+".ready"))await Task.Delay(10,witnessTimeout.Token);
        outputHolder=DesktopProcessIdentity.OpenMarker(release+".ready");
        Check(await handoff.WaitAsync(TimeSpan.FromSeconds(2))==0,
            "The launcher exits while the engine's detached child still owns its inherited output handles");
    }
    finally
    {
        File.WriteAllText(release,"");
        using var cleanupTimeout=new CancellationTokenSource(TimeSpan.FromSeconds(4));
        using(outputHolder)
            if(outputHolder is not null)await outputHolder.WaitForExitAsync(cleanupTimeout.Token);
        await handoff;
    }
    foreach(string compatibilityDriver in new[]{"opengl3","opengl3_angle"})
    {
        var startup=new WindowsLaunchGuard(Path.Combine(root,compatibilityDriver));
        string log=Path.Combine(root,compatibilityDriver+".txt");
        string[] compatibilityArgs=["--fixture","--fixture-output="+log,"--fixture-healthy","--fixture-actual-driver="+compatibilityDriver];
        Check(await startup.RunAsync(engine,compatibilityArgs,deadline.Token)==23,
            "A crash after the Compatibility menu remains a failed process");
        Check(await startup.RunAsync(engine,compatibilityArgs,deadline.Token)==23&&
            File.ReadAllLines(log).SequenceEqual(new[]{"vulkan marker=True","vulkan marker=True"}),
            "A healthy Compatibility startup does not make a later gameplay crash look like a Vulkan startup failure");
        Check(startup.ReadPreference().Renderer=="auto",
            "Compatibility fallback does not prevent Auto from retrying the modern APIs on the next launch");
    }
    var legacy=new WindowsLaunchGuard(Path.Combine(root,"legacy"));
    Check(await legacy.RunAsync(engine,childArgs,deadline.Token)==23,"Vulkan crashes before startup on the legacy device");
    await legacy.RunAsync(engine,["--headless",..childArgs],deadline.Token);
    Check(legacy.ReadPreference().Renderer=="auto","A headless run must not change the graphical preference");
    Check(await legacy.RunAsync(engine,[..childArgs,"--fixture-crash"],deadline.Token)==23&&
        File.ReadLines(output).Last().StartsWith("d3d12 "),"DirectX recovery can also crash before reaching the menu");
    Check(await legacy.RunAsync(engine,[..childArgs,"--fixture-healthy"],deadline.Token)==0&&
        File.ReadLines(output).Last().StartsWith("opengl3 "),"After both modern APIs crash the next launch must reach Compatibility");
    Check(legacy.ReadPreference().Renderer=="d3d12","Compatibility does not overwrite the modern renderer preference");
    Check(await legacy.RunAsync(engine,[..childArgs,"--fixture-healthy"],deadline.Token)==0&&
        File.ReadLines(output).Last().StartsWith("opengl3 "),"An update restart must not retry the crashing API");
    legacy.SelectRenderer("auto");
    Check(await legacy.RunAsync(engine,[..childArgs,"--fixture-healthy"],deadline.Token)==23&&
        File.ReadLines(output).Last().StartsWith("vulkan "),"Choosing Auto after a driver update retries Vulkan");
    var concurrent=new WindowsLaunchGuard(Path.Combine(root,"concurrent"));
    var settings=new WindowsLaunchGuard(Path.Combine(root,"concurrent"));
    Check(await concurrent.RunAsync(engine,[..childArgs,"--fixture-healthy","--fixture-actual-driver=d3d12"],deadline.Token,_=>
    {
        // The launch started on Auto. The player changes it and returns to Auto
        // before the child can report fallback to the launcher.
        settings.SelectRenderer("vulkan");
        settings.SelectRenderer("auto");
        return new EngineScope(()=>{});
    })==23,"The overlapping launcher observes the fixture exit");
    Check(settings.ReadPreference().Renderer=="auto","A newer explicit Auto selection wins over in-flight recovery");
    WindowsHotkeyChecks.Run(Check,args);
    FinalizerDrainChecks.Run(Check);
    if (OperatingSystem.IsWindows())
    {
        string folder = Directory.CreateDirectory(Path.Combine(root, "locked")).FullName;
        Task removal;
        using (File.Create(Path.Combine(folder, "busy.exe")))
        {
            removal = DesktopFixtureCleanup.RemoveAsync(folder);
            Check(!removal.IsCompleted, "Cleanup must wait for the locked image");
        }
        await removal;
        Check(!Directory.Exists(folder), "Cleanup removes the directory after the image is released");
    }
}
catch (Exception error)
{
    Console.Error.WriteLine($"Launcher test failed before cleanup after {checks} checks. {error}");
    throw;
}
finally
{
    await DesktopFixtureCleanup.RemoveAsync(root);
}
Console.WriteLine($"PASS {checks} crash-safe renderer startup checks");
return 0;

sealed class EngineScope(Action restore):IDisposable
{
    public void Dispose()=>restore();
}
