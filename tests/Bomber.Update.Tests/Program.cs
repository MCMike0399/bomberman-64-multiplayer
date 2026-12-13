using System.Diagnostics;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using Bomber.Client.Updates;

if(!OperatingSystem.IsMacOS()||args.Length is <3 or >4)throw new ArgumentException("Run on macOS: <new app> <previous app> <fresh output directory> [--high-fullscreen]");
bool highFullscreen=args.Length==4&&args[3]=="--high-fullscreen";
bool requireOldShutdown=Environment.GetEnvironmentVariable("BLAST_UPDATE_REQUIRE_OLD_SHUTDOWN")=="1";
if(args.Length==4&&!highFullscreen)throw new ArgumentException("Unknown fixture option.");
if(highFullscreen&&!(await Tool("/usr/sbin/sysctl","-n","hw.model")).Trim().StartsWith("VirtualMac",StringComparison.Ordinal))
    throw new InvalidOperationException("The saved High/fullscreen fixture requires an isolated macOS VM; it changes guest preferences.");
string source=Path.GetFullPath(args[0]),previous=Path.GetFullPath(args[1]),output=Path.GetFullPath(args[2]);
if(Directory.Exists(output))throw new IOException("Use a fresh output directory.");Directory.CreateDirectory(output);
string version=await MacUpdateInstaller.PlistValue(source,"CFBundleShortVersionString");
string oldVersion=await MacUpdateInstaller.PlistValue(previous,"CFBundleShortVersionString");
if(UpdateRelease.ParseVersion(version)<=UpdateRelease.ParseVersion(oldVersion))throw new Exception("Fixtures need a newer app.");
var results=new List<object>();
// All cases exercise the same Launch Services installation path.
string installRoot=Path.Combine(output,"Installed"),target=Path.Combine(installRoot,"Blast Circuit.app");
string goodArchive=Path.Combine(output,"good.zip"),badArchive=Path.Combine(output,"bad.zip");
await Tool("/usr/bin/ditto","-c","-k","--sequesterRsrc","--keepParent",source,goodArchive);
string badRoot=Path.Combine(output,"crash-fixture"),badApp=Path.Combine(badRoot,"Blast Circuit.app");Directory.CreateDirectory(badRoot);
try
{
    await Tool("/usr/bin/ditto",source,badApp);
    string cfile=Path.Combine(output,"exit-immediately.c");await File.WriteAllTextAsync(cfile,"int main(void) { return 23; }\n");
    await Tool("/usr/bin/clang",cfile,"-o",Path.Combine(badApp,"Contents/MacOS/Blast Circuit"));
    await Tool("/usr/bin/codesign","--force","--deep","--sign","-",badApp);
    await Tool("/usr/bin/codesign","--verify","--deep","--strict",badApp);
    await Tool("/usr/bin/ditto","-c","-k","--sequesterRsrc","--keepParent",badApp,badArchive);
}
finally{if(Directory.Exists(badRoot))Directory.Delete(badRoot,true);}
// Test the installed helper's deadline before any candidate launch in this fixture.
Directory.CreateDirectory(installRoot);
await Tool("/usr/bin/ditto",source,target);
try
{
    // Older installed helpers pass the token without a preparation receipt.
    // Exercise their 45-second contract against the real candidate menu.
    string token=Guid.NewGuid().ToString("N");
    string stage=Directory.CreateDirectory(Path.Combine(installRoot,".blast-update-"+token)).FullName;
    string legacy=Directory.CreateDirectory(Path.Combine(output,"legacy-handoff")).FullName;
    string prefs=Path.Combine(legacy,"preferences.cfg");
    File.WriteAllText(prefs,"[player]\nautomaticUpdates=false\n");
    try
    {
        DateTime started=DateTime.UtcNow;
        string menu=await Tool(Path.Combine(target,"Contents/MacOS/Blast Circuit"),"--windowed","--","--display-windowed",
            "--update-token="+token,"--smoke-menu","--smoke-seconds=5","--smoke-output="+legacy,"--smoke-preferences="+prefs);
        string marker=Path.Combine(stage,"healthy");
        using var health=JsonDocument.Parse(File.ReadAllText(Path.Combine(stage,"health.json")));
        if(!menu.Contains("GODOT_SMOKE_OK menu")||File.ReadAllText(marker).Trim()!=version||
            File.GetLastWriteTimeUtc(marker)-started>=TimeSpan.FromSeconds(45)||
            health.RootElement.GetProperty("screen").GetString()!="Modes"||
            !health.RootElement.GetProperty("legacyMacHandoff").GetBoolean())
            throw new Exception("Candidate did not reach the menu within the installed Mac helper deadline.");
    }
    finally {Directory.Delete(stage,true);}
}
finally{Directory.Delete(target,true);}
await RunCase("successful-install",goodArchive,true);
Directory.CreateDirectory(installRoot);
var warmup=Stopwatch.StartNew();
await Tool("/usr/bin/ditto",source,target);
try
{
    string warmupOutput=Path.Combine(output,"warmup");Directory.CreateDirectory(warmupOutput);
    string log=await Tool(Path.Combine(target,"Contents/MacOS/Blast Circuit"),"--windowed","--","--display-windowed","--smoke","--smoke-seconds=1",
        "--smoke-output="+warmupOutput,"--smoke-preferences="+Path.Combine(warmupOutput,"preferences.cfg"));
    if(!log.Contains("GODOT_SMOKE_OK"))throw new Exception("Candidate did not complete renderer warmup at the install path.");
}
finally{Directory.Delete(target,true);}
warmup.Stop();
Console.WriteLine($"WARM install path: {warmup.Elapsed.TotalSeconds:F3}s");
await RunCase("failed-launch-rollback",badArchive,false);
if(highFullscreen)await RunCase("successful-install-high-fullscreen",goodArchive,true,highStartup:true);
File.WriteAllText(Path.Combine(output,"summary.json"),JsonSerializer.Serialize(new{passed=true,warmupSeconds=warmup.Elapsed.TotalSeconds,cases=results},new JsonSerializerOptions{WriteIndented=true}));
Console.WriteLine("PASS actual macOS updater: signed feed/download, running-app handoff, verified new launch and failed-launch rollback");

async Task RunCase(string name,string archive,bool success,bool highStartup=false)
{
    var elapsed=Stopwatch.StartNew();
    string folder=Path.Combine(output,name),history=Path.Combine(folder,"History");
    Directory.CreateDirectory(folder);
    Directory.CreateDirectory(installRoot);
    await Tool("/usr/bin/ditto",previous,target);
    using var key=ECDsa.Create(ECCurve.NamedCurves.nistP256);
    byte[] archiveBytes=File.ReadAllBytes(archive);
    byte[] manifest=JsonSerializer.SerializeToUtf8Bytes(new{schemaVersion=1,version,sha256=Convert.ToHexStringLower(SHA256.HashData(archiveBytes)),size=archiveBytes.LongLength});
    byte[] signature=System.Text.Encoding.ASCII.GetBytes(Convert.ToBase64String(key.SignData(manifest,HashAlgorithmName.SHA256,DSASignatureFormat.Rfc3279DerSequence)));
    string Base(string file)=>$"https://github.com/{UpdateRelease.Repository}/releases/download/v{version}/{file}";
    object Asset(string file)=>new{name=file,browser_download_url=Base(file)};
    byte[] feed=JsonSerializer.SerializeToUtf8Bytes(new{draft=false,prerelease=false,tag_name="v"+version,assets=new[]{Asset(UpdateRelease.ArchiveName),Asset(UpdateRelease.ManifestName),Asset(UpdateRelease.ManifestName+".sig")}});
    using var service=new UpdateService(new FixtureHttp(new(){[UpdateRelease.Feed.AbsoluteUri]=feed,[Base(UpdateRelease.ArchiveName)]=archiveBytes,[Base(UpdateRelease.ManifestName)]=manifest,[Base(UpdateRelease.ManifestName+".sig")]=signature}),Convert.ToBase64String(key.ExportSubjectPublicKeyInfo()));
    // Fixture budget only; the installer keeps its own 60 s handoff and 180 s live startup deadlines.
    using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(315));
    string? preferences=null;byte[]? savedPreferences=null;
    try
    {
        var release=await service.Check(oldVersion,timeout.Token)??throw new Exception("Missing fixture release");
        var prepared=await MacUpdateInstaller.Prepare(service,release,target,history,timeout.Token);
        if(File.Exists(Path.Combine(prepared.Stage,"update.zip")))throw new Exception("Prepared Mac update retained its download ZIP.");
        var launch=new ProcessStartInfo(Path.Combine(target,"Contents/MacOS/Blast Circuit")){UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true};
        // While the helper waits (60 s) for this running app, run it headless: first-use pipeline
        // compilation on a slow CI GPU must not decide the handoff. The relaunch always renders.
        foreach(var arg in highStartup?new[]{"--windowed","--","--display-windowed","--smoke","--smoke-seconds=4"}:new[]{"--headless","--","--smoke","--smoke-seconds=4"})
            launch.ArgumentList.Add(arg);
        string oldShutdownFolder=Path.Combine(folder,"old-shutdown");Directory.CreateDirectory(oldShutdownFolder);
        launch.ArgumentList.Add("--smoke-output="+oldShutdownFolder);
        // Per-case preferences keep current-source handoff checks out of personal settings.
        launch.ArgumentList.Add("--smoke-preferences="+Path.Combine(oldShutdownFolder,"preferences.cfg"));
        using var old=Process.Start(launch)!;
        var stdout=old.StandardOutput.ReadToEndAsync();var stderr=old.StandardError.ReadToEndAsync();
        if(highStartup)
        {
            // The old build renders with settled/default settings first. The new
            // process must then load High before any menu layout, as real updates do.
            await old.WaitForExitAsync(timeout.Token);
            preferences=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Library/Application Support/Godot/app_userdata/Blast Circuit/preferences.cfg");
            if(File.Exists(preferences))savedPreferences=File.ReadAllBytes(preferences);
            Directory.CreateDirectory(Path.GetDirectoryName(preferences)!);
            File.WriteAllText(preferences,"[video]\ngraphicsPreset=\"high\"\nfullscreen=true\nresolution=Vector2i(0, 0)\n");
        }
        await MacUpdateInstaller.Schedule(prepared,old.Id,timeout.Token,windowed:!highStartup);
        if(!highStartup)
        {
            await Task.Delay(800,timeout.Token);
            if(await MacUpdateInstaller.PlistValue(target,"CFBundleShortVersionString")!=oldVersion)throw new Exception("Updater replaced a running app before it exited.");
        }
        await old.WaitForExitAsync(timeout.Token);
        var oldLog=await stdout;File.WriteAllText(Path.Combine(folder,"old-launch.log"),oldLog+await stderr);
        if(old.ExitCode!=0||!oldLog.Contains("GODOT_SMOKE_OK"))throw new Exception("Old app did not complete real gameplay before update.");
        JsonElement? oldShutdown=null;
        string shutdownPath=Path.Combine(oldShutdownFolder,"shutdown.json");
        if(File.Exists(shutdownPath))oldShutdown=JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(shutdownPath));
        if(requireOldShutdown&&(oldShutdown is not {} shutdown||
            !shutdown.GetProperty("savedStateFlushed").GetBoolean()||!shutdown.GetProperty("drain").GetProperty("completed").GetBoolean()||
            shutdown.GetProperty("watchdogEnabled").GetBoolean()||shutdown.GetProperty("watchdogFired").GetBoolean()||
            shutdown.GetProperty("error").ValueKind!=JsonValueKind.Null||oldLog.Contains("ERROR:")||
            oldLog.Contains("BLAST_SHUTDOWN_FINALIZERS_FAILED")||
            (shutdown.GetProperty("schemaVersion").GetInt32()==2&&(!shutdown.TryGetProperty("managedFinalizers",out var finalizers)||
                !finalizers.TryGetProperty("completed",out var completed)||completed.ValueKind!=JsonValueKind.True))))
            throw new Exception("Current-source Mac updater handoff did not save, drain and exit cleanly");
        string receipt=Path.Combine(history,"last-update.txt");
        while(!File.Exists(receipt))await Task.Delay(250,timeout.Token);
        string result=File.ReadAllText(receipt).Trim();
        string expected=success?"installed "+version:"failed "+version+" launch-rollback";
        if(result!=expected)throw new Exception(name+": "+result);
        if(await MacUpdateInstaller.PlistValue(target,"CFBundleShortVersionString")!=(success?version:oldVersion))throw new Exception("Installed version does not match transaction result.");
        // The history receipt precedes cleanup. The lock signals when cleanup is done.
        await WaitForInstaller(timeout.Token);
        if(Directory.Exists(prepared.Stage))throw new Exception("Completed Mac update retained its staging directory.");
        await Tool("/usr/bin/codesign","--verify","--deep","--strict",target);
        // The relaunched app must outlive the installer, not disappear with its process group.
        await Task.Delay(2500,timeout.Token);
        var active=await OwnedPids(target);
        if(active.Length!=1)throw new Exception("Expected exactly one running installed app after helper exit.");
        results.Add(new{name,result,installedVersion=success?version:oldVersion,running=true,stagingCleaned=true,savedHighFullscreen=highStartup,oldShutdown,seconds=elapsed.Elapsed.TotalSeconds});
        Console.WriteLine("PASS "+name+": "+result);
    }
    finally
    {
        // A timeout may leave the helper finishing a rollback. Never delete its
        // files or start the next case while it still owns this installation.
        using var cleanup=new CancellationTokenSource(TimeSpan.FromSeconds(260));
        await WaitForInstaller(cleanup.Token);
        foreach(int pid in await OwnedPids(target))
        {try{using var process=Process.GetProcessById(pid);process.Kill();await process.WaitForExitAsync();}catch(ArgumentException){}}
        if(preferences is not null)
        {if(savedPreferences is not null)File.WriteAllBytes(preferences,savedPreferences);else File.Delete(preferences);}
        // These are isolated test bundles; preserve logs, never leave a second launchable app.
        if(Directory.Exists(installRoot))Directory.Delete(installRoot,true);
    }
}
async Task WaitForInstaller(CancellationToken ct)
{
    while(Directory.Exists(Path.Combine(installRoot,".blast-update-lock")))await Task.Delay(100,ct);
}
static async Task<int[]> OwnedPids(string app)
{
    string command=Path.Combine(app,"Contents/MacOS/Blast Circuit");
    // Launch Services canonicalizes /var to /private/var in guest temporary
    // directories. Match the physical bundle path as well as the launch argv.
    string physical=(await Tool("/bin/sh","-c","cd \"$1\" && /bin/pwd -P","owned-update-app",app)).Trim();
    string canonical=Path.Combine(physical,"Contents/MacOS/Blast Circuit");
    var text=await Tool("/bin/ps","-axo","pid=,command=");
    return text.Split('\n',StringSplitOptions.RemoveEmptyEntries).Select(line=>line.Trim().Split(' ',2,StringSplitOptions.RemoveEmptyEntries))
        .Where(parts=>parts.Length==2&&new[]{command,canonical}.Any(path=>parts[1]==path||parts[1].StartsWith(path+" ",StringComparison.Ordinal)))
        .Select(parts=>int.Parse(parts[0])).ToArray();
}
static async Task<string> Tool(string file,params string[] args)
{
    var start=new ProcessStartInfo(file){UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true};foreach(var arg in args)start.ArgumentList.Add(arg);
    using var process=Process.Start(start)!;var output=process.StandardOutput.ReadToEndAsync();var error=process.StandardError.ReadToEndAsync();await process.WaitForExitAsync();
    string text=await output,details=await error;if(process.ExitCode!=0)throw new Exception(file+": "+details);return text;
}
sealed class FixtureHttp(Dictionary<string,byte[]> data):HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)=>Task.FromResult(
        data.TryGetValue(request.RequestUri!.AbsoluteUri,out var bytes)?new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(bytes)}:new HttpResponseMessage(HttpStatusCode.NotFound));
}
