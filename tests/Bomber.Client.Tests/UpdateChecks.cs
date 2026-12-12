using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using Bomber.Client.Updates;

internal static class UpdateChecks
{
    public static async Task<int> Run()
    {
        int checks=0;
        void Check(bool ok,string text){if(!ok)throw new Exception("Update: "+text);checks++;}
        void Reject(Action action,string text){try{action();}catch(Exception e)when(e is InvalidDataException or CryptographicException or FormatException or InvalidOperationException){checks++;return;}throw new Exception("Update should reject "+text);}
        string writeRoot=Path.Combine(Path.GetTempPath(),"blast-location-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(writeRoot);
        try
        {
            DesktopUpdateInstaller.CheckWriteAccess(Path.Combine(writeRoot,"game.AppImage"),true);
            Check(Directory.GetFiles(writeRoot).Length==0,"write-location precheck cleans its owned probe");
            if(!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(writeRoot,UnixFileMode.UserRead|UnixFileMode.UserExecute);
                try
                {
                    try{DesktopUpdateInstaller.CheckWriteAccess(Path.Combine(writeRoot,"game.AppImage"),true);Check(false,"read-only update folder must be rejected");}
                    catch(IOException error){Check(error.Message.Contains("folder you own",StringComparison.Ordinal),"read-only AppImage folder gives an actionable move instruction");}
                }
                finally{File.SetUnixFileMode(writeRoot,UnixFileMode.UserRead|UnixFileMode.UserWrite|UnixFileMode.UserExecute);}
            }
        }
        finally{Directory.Delete(writeRoot,true);}
        if (!OperatingSystem.IsWindows()) await CheckBusyMacInstaller();
        if (OperatingSystem.IsLinux()) await CheckInterruptedRestore();
        checks += CheckStagingCleanup();
        using var key=ECDsa.Create(ECCurve.NamedCurves.nistP256);
        string publicKey=Convert.ToBase64String(key.ExportSubjectPublicKeyInfo());
        byte[] data="verified game payload"u8.ToArray();
        var metadata=new{schemaVersion=1,version="0.22.0",sha256=Convert.ToHexStringLower(SHA256.HashData(data)),size=data.Length};
        byte[] manifest=JsonSerializer.SerializeToUtf8Bytes(metadata);
        string signature=Convert.ToBase64String(key.SignData(manifest,HashAlgorithmName.SHA256,DSASignatureFormat.Rfc3279DerSequence));
        var release=UpdateRelease.VerifyManifest(manifest,signature,publicKey);
        Check(release.Version=="0.22.0","valid signature and version");
        var tampered=manifest.ToArray();tampered[10]^=1;Reject(()=>UpdateRelease.VerifyManifest(tampered,signature,publicKey),"tampered manifest");
        using var other=ECDsa.Create(ECCurve.NamedCurves.nistP256);
        Reject(()=>UpdateRelease.VerifyManifest(manifest,signature,Convert.ToBase64String(other.ExportSubjectPublicKeyInfo())),"wrong signing key");
        foreach(string version in new[]{"1.2","v1.2.3","1.2.3-beta","01.2.3","1.2.3/../x"})Reject(()=>UpdateRelease.ParseVersion(version),"ambiguous version");
        Check(UpdateRelease.ParseVersion("0.21.10")>UpdateRelease.ParseVersion("0.21.9"),"versions compare numerically");
        object Asset(string name)=>new{name,browser_download_url=$"https://github.com/{UpdateRelease.Repository}/releases/download/v0.22.0/{name}"};
        byte[] feed=JsonSerializer.SerializeToUtf8Bytes(new{draft=false,prerelease=false,tag_name="v0.22.0",assets=new[]{Asset(UpdateRelease.ArchiveName),Asset(UpdateRelease.ManifestName),Asset(UpdateRelease.ManifestName+".sig")}});
        var files=new Dictionary<string,byte[]>{{UpdateRelease.Feed.AbsoluteUri,feed},{release.ArchiveUrl.AbsoluteUri,data},{release.ArchiveUrl.AbsoluteUri.Replace(UpdateRelease.ArchiveName,UpdateRelease.ManifestName),manifest},{release.ArchiveUrl.AbsoluteUri.Replace(UpdateRelease.ArchiveName,UpdateRelease.ManifestName+".sig"),System.Text.Encoding.ASCII.GetBytes(signature)}};
        using var service=new UpdateService(new Responses(files),publicKey);
        Check(await service.Check("0.21.0",default)==release,"official feed verifies release metadata");
        Check(await service.Check("0.22.0",default)==null&&await service.Check("0.23.0",default)==null,"equal versions and downgrades are ignored");
        string temp=Path.Combine(Path.GetTempPath(),"blast-updater-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(temp);
        try
        {
            string archive=Path.Combine(temp,"download.zip");await service.Download(release,archive,default);
            Check(File.ReadAllBytes(archive).SequenceEqual(data),"download size/hash verify");
            files[release.ArchiveUrl.AbsoluteUri]="tampered game payload"u8.ToArray();
            try{await service.Download(release,Path.Combine(temp,"bad.zip"),default);throw new Exception("Tampered archive accepted.");}catch(InvalidDataException){checks++;}
            string zip=Path.Combine(temp,"unsafe.zip");
            using(var zipped=ZipFile.Open(zip,ZipArchiveMode.Create))
            {using var writer=new StreamWriter(zipped.CreateEntry("Blast Circuit.app/../outside").Open());writer.Write("bad");}
            Reject(()=>MacUpdateInstaller.ValidateArchive(zip),"archive traversal");
            using var json=JsonDocument.Parse(JsonSerializer.Serialize(new{assets=new[]{new{name=UpdateRelease.ManifestName,browser_download_url="http://example.com/update.json"}}}));
            Reject(()=>UpdateRelease.AssetUrl(json.RootElement,UpdateRelease.ManifestName,"0.22.0"),"foreign/insecure asset URL");
        }
        finally{Directory.Delete(temp,true);}
        using var absent=new UpdateService(new Responses([]),publicKey);
        Check(await absent.Check("0.21.0",default)==null,"empty release feed is normal");
        Console.WriteLine($"PASS {checks} signed update, download and archive boundary checks");return checks;
    }
    private static async Task CheckBusyMacInstaller()
    {
        string root = Directory.CreateTempSubdirectory("blast-busy-").FullName;
        try
        {
            string app = Directory.CreateDirectory(Path.Combine(root, "Blast Circuit.app")).FullName;
            string gate = Path.Combine(root, ".blast-update-lock");
            PreparedUpdate Prepare()
            {
                string token = Guid.NewGuid().ToString("N");
                string stage = Directory.CreateDirectory(Path.Combine(root, ".blast-update-" + token)).FullName;
                using var script = typeof(MacUpdateInstaller).Assembly.GetManifestResourceStream("BlastCircuit.UpdateInstaller")!;
                using (var file = File.Create(Path.Combine(stage, "install.sh"))) script.CopyTo(file);
                return new PreparedUpdate(app, stage, "99.0.0", token, Path.Combine(root, "history"));
            }
            var pending = Prepare();
            File.WriteAllText(Path.Combine(pending.Stage, "install.sh"), "sleep 2\n");
            using (var cancel = new CancellationTokenSource(300))
            {
                try
                {
                    await MacUpdateInstaller.Schedule(pending, Environment.ProcessId, cancel.Token).WaitAsync(TimeSpan.FromSeconds(3));
                    throw new Exception("An unresponsive installer cannot accept a handoff");
                }
                catch (OperationCanceledException) when (cancel.IsCancellationRequested) { }
            }
            if (!Directory.Exists(pending.Stage)) throw new Exception("Cancellation lost the prepared update");
            var first = Prepare();
            var second = Prepare();
            await MacUpdateInstaller.Schedule(first, Environment.ProcessId, default);
            using var helper = DesktopProcessIdentity.OpenMarker(Path.Combine(first.Stage, "helperpid"));
            try
            {
                try
                {
                    await MacUpdateInstaller.Schedule(second, Environment.ProcessId, default);
                    throw new Exception("The second game must stay open while another installer holds the lock");
                }
                catch (IOException) when (Directory.Exists(second.Stage) && Directory.Exists(app)) { }
            }
            finally { helper.Kill(true); await helper.WaitForExitAsync(); }
            Directory.CreateDirectory(Path.Combine(first.Stage, "previous.app"));
            DesktopUpdateInstaller.CleanupCompleted(app, "1.0.0");
            if (Directory.Exists(gate) || !Directory.Exists(Path.Combine(first.Stage, "previous.app")))
                throw new Exception("Reclaim the dead helper lock and keep its recovery bundle");
            await MacUpdateInstaller.Schedule(second, Environment.ProcessId, default);
            using var retry = DesktopProcessIdentity.OpenMarker(Path.Combine(second.Stage, "helperpid"));
            retry.Kill(true);
            await retry.WaitForExitAsync();
        }
        finally { Directory.Delete(root, true); }
    }

    private static async Task CheckInterruptedRestore()
    {
        if (!OperatingSystem.IsLinux()) return;
        string root = Directory.CreateTempSubdirectory("blast-interrupted-").FullName;
        try
        {
            string token = Guid.NewGuid().ToString("N");
            string target = Path.Combine(root, "game.AppImage");
            string stage = Directory.CreateDirectory(Path.Combine(root, ".blast-update-" + token)).FullName;
            string next = Path.Combine(stage, "next.AppImage");
            File.WriteAllText(target, "original"); // Non-executable so relaunch stops before restoredpid.
            File.WriteAllText(next, "#!/bin/sh\nexit 23\n");
            File.SetUnixFileMode(next, UnixFileMode.UserRead | UnixFileMode.UserExecute);
            File.WriteAllText(Path.Combine(stage, "preparing.json"),
                JsonSerializer.Serialize(new { Target = target, Token = token, Pid = int.MaxValue }));
            string path = Path.Combine(stage, "request.json");
            File.WriteAllText(path, JsonSerializer.Serialize(new DesktopUpdateRequest(target, stage, "2.0.0",
                token, Path.Combine(root, "history"), int.MaxValue, 1, true, true, "exited")));
            try { await DesktopUpdateTransaction.Run(path, default); }
            catch (System.ComponentModel.Win32Exception) when (File.Exists(next) && !File.Exists(Path.Combine(stage, "restoredpid"))) { }
            DesktopUpdateInstaller.CleanupCompleted(target, "1.0.0");
            if (Directory.Exists(stage) || File.ReadAllText(target) != "original")
                throw new Exception("Interrupted relaunch must leave the restored game without a rejected payload");
        }
        finally { Directory.Delete(root, true); }
    }

    private static int CheckStagingCleanup()
    {
        int checks = 0;
        void Check(bool ok, string message) { if (!ok) throw new Exception("Update cleanup: " + message); checks++; }
        string root = Directory.CreateTempSubdirectory("blast-cleanup-").FullName;
        try
        {
            bool image = OperatingSystem.IsLinux();
            string target = Path.Combine(root, image ? "Installed game.AppImage" : "Installed game");
            if (image) File.WriteAllText(target, "installed game"); else Directory.CreateDirectory(target);
            string next = image ? "next.AppImage" : "next";
            string previous = image ? "previous.AppImage" : "previous";
            string Create(string version, string targetPath, string? marker)
            {
                string token = Guid.NewGuid().ToString("N");
                string stage = Directory.CreateDirectory(Path.Combine(root, ".blast-update-" + token)).FullName;
                var request = new DesktopUpdateRequest(targetPath, stage, version, token, Path.Combine(root, "history"), 1, 1, false, image);
                File.WriteAllText(Path.Combine(stage, "request.json"), JsonSerializer.Serialize(request));
                if (marker is not null) File.WriteAllText(Path.Combine(stage, marker), version);
                return stage;
            }
            string Interrupted(int pid, string owner)
            {
                string token = Guid.NewGuid().ToString("N");
                string stage = Directory.CreateDirectory(Path.Combine(root, ".blast-update-" + token)).FullName;
                File.WriteAllText(Path.Combine(stage, "preparing.json"), JsonSerializer.Serialize(new { Target = owner, Token = token, Pid = pid }));
                File.WriteAllText(Path.Combine(stage, "update.zip"), "partial download");
                return stage;
            }
            string abandoned = Interrupted(int.MaxValue, target);
            string declined = Interrupted(int.MaxValue, target);
            File.WriteAllText(Path.Combine(declined, "request.json"), "{}");
            string active = Interrupted(Environment.ProcessId, target);
            string foreign = Interrupted(int.MaxValue, target + "-other");
            string oldSuccess = Create("0.56.0", target, "healthy");
            File.WriteAllText(Path.Combine(oldSuccess, "update.zip"), "retained archive");
            string recentSuccess = Create("0.58.0", target, "healthy");
            string rollback = Create("0.59.0", target, "restoredpid");
            File.WriteAllText(Path.Combine(rollback, next), "failed update");
            string recovery = Create("0.59.0", target, "restoredpid");
            File.WriteAllText(Path.Combine(recovery, previous), "only recovery copy");
            string pending = Create("0.59.0", target, null);
            File.WriteAllText(Path.Combine(pending, next), "prepared update");
            string anotherInstall = Create("0.57.0", target + "-other", "healthy");
            string unrelated = Directory.CreateDirectory(Path.Combine(root, ".blast-update-personal")).FullName;
            string lockPath = Path.Combine(root, ".blast-update-lock");
            using (File.Create(lockPath))
            {
                DesktopUpdateInstaller.CleanupCompleted(target, "0.58.0");
                Check(Directory.Exists(recentSuccess) && Directory.Exists(declined),
                    "a live installer protects completed and pending payloads");
            }
            if (OperatingSystem.IsWindows()) File.Delete(lockPath);
            DesktopUpdateInstaller.CleanupCompleted(target, "0.58.0");
            Check(!Directory.Exists(abandoned), "a stopped game's partial download is reclaimed");
            Check(!Directory.Exists(declined), "reclaim a download after unsuccessful helper startup");
            Check(Directory.Exists(active) && Directory.Exists(foreign), "keep live downloads and other installations");
            Check(!Directory.Exists(oldSuccess) && !Directory.Exists(recentSuccess), "an ordinary launch removes both older and current completed stages");
            Check(!Directory.Exists(rollback), "a completed rollback leaves no abandoned update beside the restored game");
            Check(File.Exists(Path.Combine(recovery, previous)), "leave the only recovery copy alone");
            Check(File.Exists(Path.Combine(pending, next)), "leave an unfinished update alone");
            Check(Directory.Exists(anotherInstall) && Directory.Exists(unrelated), "leave other installations and unrelated folders alone");
        }
        finally { Directory.Delete(root, true); }
        return checks;
    }
    private sealed class Responses(Dictionary<string,byte[]> files):HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)=>Task.FromResult(
            files.TryGetValue(request.RequestUri!.AbsoluteUri,out var content)?new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(content)}:new HttpResponseMessage(HttpStatusCode.NotFound){Content=new ByteArrayContent([])});
    }
}
