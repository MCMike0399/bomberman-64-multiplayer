using System.Diagnostics;
using System.Text.Json;
using Bomber.Client.Updates;
namespace Bomber.Client.Startup;

/// <summary>Protects renderer initialization before Godot or its managed code runs.</summary>
public sealed class WindowsLaunchGuard(string stateDirectory)
{
    public const string PreviousVulkanFailure="previous-vulkan-startup-incomplete";
    public const string PreviousDeviceFailures="previous-vulkan-and-d3d12-startup-incomplete";
    public const string VulkanUnavailable="vulkan-initialization-unavailable";
    public static string DefaultDirectory=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Godot","app_userdata","Blast Circuit","startup");
    private static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web);
    private readonly string _directory=Path.GetFullPath(stateDirectory);
    public sealed record Preference(string Renderer="auto",string? Reason=null,string? RequestedDriver=null,Guid? SelectionId=null);
    private sealed record Marker(string Token,string Driver,int LauncherPid,string LauncherIdentity,DateTime CreatedUtc,int EnginePid=0,string? EngineIdentity=null);
    private sealed record Ready(string Token,int EnginePid,string Driver,string? FallbackReason);

    private sealed class Candidate(string stage, Preference original)
    {
        public string Stage { get; } = stage;
        public Preference Original { get; } = original;
        public Preference Choice { get; set; } = original;
    }

    public Preference ReadPreference()
    {
        try
        {
            using var file=new FileStream(Path.Combine(_directory,"renderer.json"),FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete);
            var value=JsonSerializer.Deserialize<Preference>(file,Json);
            return value is not null&&value.Renderer is "auto" or "vulkan" or "d3d12"?value:new();
        }
        catch(IOException){return new();}catch(UnauthorizedAccessException){return new();}catch(JsonException){return new();}
    }
    public void SelectRenderer(string renderer)
    {
        if(renderer is not ("auto" or "vulkan" or "d3d12"))throw new ArgumentException("Unknown renderer.",nameof(renderer));
        Directory.CreateDirectory(_directory);
        SavePreference(new Preference(renderer,SelectionId:Guid.NewGuid()));
    }
    private void SavePreference(Preference choice, Preference? expected=null)
    {
        // Settings and the launcher run in separate processes. A fresh selection
        // ID distinguishes a return to Auto from the original Auto preference.
        using var writer=new Mutex(false,"BlastCircuit.RendererPreference");
        try
        {
            if(!writer.WaitOne(TimeSpan.FromSeconds(2)))throw new IOException("Renderer preference is busy.");
        }
        catch(AbandonedMutexException) { /* Ownership passed to this process. */ }
        try
        {
            if(expected is null||ReadPreference()==expected)
                Atomic(Path.Combine(_directory,"renderer.json"),choice);
        }
        finally {writer.ReleaseMutex();}
    }
    public static bool RendererEvidenceAllowed(string? driver,string? requested,string? reason)=>driver=="vulkan"||
        driver=="d3d12"&&(requested=="vulkan"&&reason is VulkanUnavailable or PreviousVulkanFailure||requested=="d3d12"&&reason=="directx12-explicit-choice");
    public static string? Argument(IEnumerable<string> args,string name)=>args.FirstOrDefault(a=>a.StartsWith(name+"=",StringComparison.Ordinal)) is {} value?value[(name.Length+1)..]:null;

    public async Task<int> RunAsync(string engine,IReadOnlyList<string> arguments,CancellationToken ct,Func<Process,IDisposable>? engineLifetime=null)
    {
        Candidate? candidate=null;
        if (Guid.TryParseExact(Argument(arguments,"--update-token"),"N",out var updateToken))
        {
            string parent=Path.GetDirectoryName(Path.GetDirectoryName(Path.GetFullPath(engine))!)!;
            string stage=Path.Combine(parent,".blast-update-"+updateToken.ToString("N"));
            if (Directory.Exists(stage) && new DirectoryInfo(stage).LinkTarget is null)
                candidate=new Candidate(stage,ReadPreference());
        }
        // The updater watches this launcher. Keep it alive while the candidate
        // tries the remaining APIs, before rollback quarantines the release.
        for (int attempt=0; ; attempt++)
        {
            var result=await LaunchOnce(engine,arguments,ct,engineLifetime,candidate);
            if (!result.RecoverUpdate || attempt>=2) return result.ExitCode;
        }
    }

    private async Task<(int ExitCode,bool RecoverUpdate)> LaunchOnce(string engine,IReadOnlyList<string> arguments,
        CancellationToken ct,Func<Process,IDisposable>? engineLifetime,Candidate? candidate)
    {
        engine=Path.GetFullPath(engine);if(!File.Exists(engine))throw new FileNotFoundException("The installed game is missing.",engine);
        Directory.CreateDirectory(_directory);
        // Candidate crash markers and choices must never affect the restored game.
        string markers=candidate?.Stage??_directory;
        var preference=candidate?.Choice??ReadPreference();
        void Remember(Preference choice)
        {
            if(candidate is null) SavePreference(choice,preference);
            else candidate.Choice=choice;
        }
        var before=new List<string>();var user=new List<string>();bool userArgs=false;string? explicitDriver=null;
        for(int i=0;i<arguments.Count;i++)
        {
            string arg=arguments[i];if(arg=="--"){userArgs=true;continue;}
            if(!userArgs&&arg=="--rendering-driver"&&i+1<arguments.Count){explicitDriver=arguments[++i];continue;}
            if(!userArgs&&arg.StartsWith("--rendering-driver=",StringComparison.Ordinal)){explicitDriver=arg[19..];continue;}
            (userArgs?user:before).Add(arg);
        }
        string selected=explicitDriver??(preference.Renderer=="auto"?"vulkan":preference.Renderer);
        string requested=explicitDriver??preference.RequestedDriver??selected;
        string? reason=explicitDriver is null?preference.Reason:null;
        bool graphical=!before.Contains("--headless");
        bool recovering=selected=="d3d12"&&requested=="vulkan"&&reason is PreviousVulkanFailure or VulkanUnavailable;
        var stale=new List<string>();
        foreach(string file in Directory.EnumerateFiles(markers,"boot-*.json"))
        {
            Marker? value=ReadMarker(file);
            if(value is null||value.Driver!=selected)continue;
            bool alive=value.EnginePid>0?Alive(value.EnginePid,value.EngineIdentity):
                Alive(value.LauncherPid,value.LauncherIdentity)&&DateTime.UtcNow-value.CreatedUtc<TimeSpan.FromMinutes(1);
            if(!alive)stale.Add(file);
        }
        if(graphical&&stale.Count>0&&selected=="vulkan")
        {
            selected="d3d12";requested="vulkan";reason=PreviousVulkanFailure;
            Remember(new Preference(selected,reason,requested));
            recovering=true;
            foreach(string file in stale)File.Delete(file);
        }
        else if(graphical&&(stale.Count>0&&recovering||reason==PreviousDeviceFailures))
        {
            // A driver crash bypasses Godot's normal initialization-error fallback.
            if(reason!=PreviousDeviceFailures)
            {
                reason=PreviousDeviceFailures;
                Remember(new Preference(selected,reason,requested));
            }
            selected="opengl3";
            before.AddRange(["--rendering-method","gl_compatibility"]);
            foreach(string file in stale)File.Delete(file);
        }
        bool guarded=graphical&&(selected=="vulkan"||selected=="d3d12"&&recovering);
        string token=Guid.NewGuid().ToString("N"),markerPath=Path.Combine(markers,"boot-"+token+".json"),readyPath=Path.Combine(markers,"boot-"+token+".healthy");
        using var self=Process.GetCurrentProcess();string selfIdentity=DesktopProcessIdentity.StartToken(self);
        var marker=new Marker(token,selected,self.Id,selfIdentity,DateTime.UtcNow);
        if(guarded)Atomic(markerPath,marker); // Durable BEFORE Process.Start can enter a Vulkan layer.
        // Inherit console handles directly. Waiting for pipe EOF would let the
        // detached update helper keep this launcher alive while it waits for it.
        var start=new ProcessStartInfo(engine){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(engine)!};
        start.ArgumentList.Add("--rendering-driver");start.ArgumentList.Add(selected);
        foreach(string arg in before)start.ArgumentList.Add(arg);
        start.ArgumentList.Add("--");foreach(string arg in user)start.ArgumentList.Add(arg);
        foreach(string arg in new[]{"--launcher-state-dir="+_directory,"--launcher-parent-pid="+self.Id,"--launcher-parent-identity="+selfIdentity,"--launcher-engine-driver="+selected,"--launcher-requested-driver="+requested})start.ArgumentList.Add(arg);
        if(explicitDriver is "vulkan" or "d3d12")start.ArgumentList.Add("--launcher-renderer-override="+explicitDriver);
        if(reason is not null)start.ArgumentList.Add("--launcher-fallback-reason="+reason);
        if(guarded)foreach(string arg in new[]{"--launcher-marker="+markerPath,"--launcher-ready="+readyPath,"--launcher-token="+token})start.ArgumentList.Add(arg);
        using var child=Process.Start(start)??throw new IOException("Engine did not start.");
        bool healthy=false,decisionComplete=false;
        try
        {
            using var lifetime=engineLifetime?.Invoke(child);
            if(guarded)
            {
                string? engineIdentity=null;
                try {if(!child.HasExited)engineIdentity=DesktopProcessIdentity.StartToken(child);}
                // A first-frame crash can remove /proc/PID/stat between the
                // liveness check and the read. Preserve the durable parent
                // marker and return the actual child exit below. Other birth,
                // permission and marker-write failures must still propagate.
                catch(DirectoryNotFoundException) when(OperatingSystem.IsLinux()&&child.HasExited&&!Directory.Exists($"/proc/{child.Id}"))
                {engineIdentity=null;}
                catch(FileNotFoundException missingStat) when(OperatingSystem.IsLinux()&&child.HasExited&&missingStat.FileName==$"/proc/{child.Id}/stat")
                {engineIdentity=null;}
                // A dead child with no birth token is never considered alive.
                // Bind its PID so a later launch does not mistake the still-live
                // launcher for an engine that is currently starting.
                await BindEngineAsync(markerPath,marker with{EnginePid=child.Id,EngineIdentity=engineIdentity},ct);
            }
            var exited=child.WaitForExitAsync(ct);
            while(true)
            {
                bool finished=exited.IsCompleted;
                if(guarded&&!healthy&&ReadReady(readyPath,token,child.Id)is {} ready)
                {
                    healthy=true;File.Delete(markerPath);File.Delete(readyPath);
                    if(ready.Driver=="d3d12"&&preference.Renderer=="auto"&&selected=="vulkan")
                        Remember(new Preference("d3d12",VulkanUnavailable,"vulkan"));
                }
                if(candidate is not null && !decisionComplete && candidate.Choice!=candidate.Original &&
                    File.Exists(Path.Combine(candidate.Stage,"healthy")) &&
                    !Path.Exists(Path.Combine(candidate.Stage,"previous")))
                {
                    // Only a committed install has discarded its backup while this
                    // launcher is still running. Preserve settings edited meanwhile.
                    decisionComplete=true;
                    try
                    {
                        SavePreference(candidate.Choice,candidate.Original);
                    }
                    catch(Exception error) when(error is IOException or UnauthorizedAccessException)
                    {
                        // A preference write failure must not kill a healthy, installed game.
                        Console.Error.WriteLine("Could not save renderer recovery: "+error.Message);
                    }
                }
                if(finished)break;
                await Task.WhenAny(exited,Task.Delay(50,ct));ct.ThrowIfCancellationRequested();
            }
            await exited;
            // A clean early user close is not a renderer crash.
            if(guarded&&(healthy||child.ExitCode==0)){File.Delete(markerPath);File.Delete(readyPath);}
            bool recoverUpdate=guarded&&!healthy&&child.ExitCode!=0&&explicitDriver is null&&candidate is not null;
            return (child.ExitCode,recoverUpdate);
        }
        catch
        {
            if(!child.HasExited){child.Kill(true);await child.WaitForExitAsync(CancellationToken.None);}
            throw;
        }
    }

    public static bool ReportHealthy(IEnumerable<string> args,string driver,string? fallbackReason)
    {
        string? file=Argument(args,"--launcher-marker"),ready=Argument(args,"--launcher-ready"),token=Argument(args,"--launcher-token");
        if(file is null&&ready is null&&token is null)return true;
        if(token is null||!Guid.TryParseExact(token,"N",out _)||file is null||ready is null||
            Path.GetFileName(file)!="boot-"+token+".json"||Path.ChangeExtension(file,".healthy")!=ready)return false;
        Marker? marker=ReadMarker(file);if(marker is null||marker.Token!=token||marker.EnginePid!=Environment.ProcessId)return false;
        Atomic(ready,new Ready(token,Environment.ProcessId,driver,fallbackReason));return true;
    }
    public static int? VerifiedLauncherPid(IEnumerable<string> args,string installedExecutable)
    {
        if(!int.TryParse(Argument(args,"--launcher-parent-pid"),out int pid)||Argument(args,"--launcher-parent-identity")is not {} identity)return null;
        try
        {
            using var parent=Process.GetProcessById(pid);
            return DesktopProcessIdentity.Matches(parent,identity)&&string.Equals(Path.GetFullPath(parent.MainModule!.FileName!),Path.GetFullPath(installedExecutable),StringComparison.OrdinalIgnoreCase)?pid:null;
        }
        catch(ArgumentException){return null;}catch(InvalidOperationException){return null;}catch(System.ComponentModel.Win32Exception){return null;}
    }
    // The launcher atomically replaces the initial marker with the engine PID
    // while the child may still be reading the initial snapshot.
    internal static FileStream OpenMarkerSnapshot(string path) =>
        new(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);

    private static Marker? ReadMarker(string path)
    {
        try
        {
            using var snapshot=OpenMarkerSnapshot(path);
            var marker=JsonSerializer.Deserialize<Marker>(snapshot,Json);
            return marker is not null&&Guid.TryParseExact(marker.Token,"N",out _)&&Path.GetFileName(path)=="boot-"+marker.Token+".json"?marker:null;
        }
        catch(IOException){return null;}catch(JsonException){return null;}
    }
    private static Ready? ReadReady(string path,string token,int pid)
    {
        try {var value=JsonSerializer.Deserialize<Ready>(File.ReadAllText(path),Json);return value is not null&&value.Token==token&&value.EnginePid==pid&&value.Driver is "vulkan" or "d3d12" or "opengl3" or "opengl3_angle"?value:null;}
        catch(IOException){return null;}catch(JsonException){return null;}
    }
    private static bool Alive(int pid,string? identity)
    {
        if(identity is null)return false;
        try {using var process=Process.GetProcessById(pid);return DesktopProcessIdentity.Matches(process,identity)&&!process.HasExited;}
        catch(ArgumentException){return false;}catch(InvalidOperationException){return false;}catch(System.ComponentModel.Win32Exception){return false;}
    }
    // Windows can deny replacement even with delete sharing. Keep the original
    // marker intact and retry only the rename during the child's brief read.
    internal static async Task BindEngineAsync<T>(string path,T value,CancellationToken ct)
    {
        string temp=WriteTemp(path,value);
        try
        {
            var elapsed=Stopwatch.StartNew();
            while(true)
            {
                ct.ThrowIfCancellationRequested();
                try {File.Move(temp,path,true);return;}
                catch(Exception error) when(OperatingSystem.IsWindows() &&
                    error is IOException or UnauthorizedAccessException &&
                    (error.HResult & 0xffff) is 5 or 32 or 33 &&
                    elapsed.Elapsed<TimeSpan.FromSeconds(1))
                {
                    await Task.Delay(20,ct);
                }
            }
        }
        finally{if(File.Exists(temp))File.Delete(temp);}
    }
    private static void Atomic<T>(string path,T value)
    {
        string temp=WriteTemp(path,value);
        try {File.Move(temp,path,true);}
        finally{if(File.Exists(temp))File.Delete(temp);}
    }
    private static string WriteTemp<T>(string path,T value)
    {
        string temp=path+".tmp-"+Guid.NewGuid().ToString("N");
        try
        {
            using var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None);
            byte[] data=JsonSerializer.SerializeToUtf8Bytes(value,Json);
            stream.Write(data);
            stream.Flush(true);
            return temp;
        }
        catch {if(File.Exists(temp))File.Delete(temp);throw;}
    }
}
