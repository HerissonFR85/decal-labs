// Décal Labs 1.9 RC updater. Public release verification key is pinned, private key is not included.
// No network operation can occur until both explicit consent and a configured pin exist.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

internal static class Program
{
    const string Repo = "https://github.com/HerissonFR85/decal-labs/releases/download/";
    const string LatestApi = "https://api.github.com/repos/HerissonFR85/decal-labs/releases/latest";
    // Creator-controlled free update public verification key; never include private signing material.
    const string ProductionPublicKeyPem = "-----BEGIN PUBLIC KEY-----\nMFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAElc4H2/lK/+Qj7yi+1dB8ORCCziwY\nLNDlGu+vrFIBDxSl2aVQkSAo//x2jn+ortr7BR+lu0LlVndEHw0G8MGYSg==\n-----END PUBLIC KEY-----";
    static readonly string[] Required = {"Decal-Labs.exe","Decal-Labs.exe.config","editor.html","guide.html","catalogue/catalogue-index.json","Microsoft.Web.WebView2.Core.dll","Microsoft.Web.WebView2.WinForms.dll","WebView2Loader.dll","Microsoft-WebView2-SDK-LICENSE.txt"};
    static readonly string[] FixturePaths=Required.Concat(new[]{"catalogue/base.bin","catalogue/append.bin"}).ToArray();
    static readonly Regex Tag = new(@"^v[0-9]+\.[0-9]+\.[0-9]+$",RegexOptions.CultureInvariant);
    static readonly Regex Name = new(@"^[A-Za-z0-9][A-Za-z0-9._-]{0,139}$",RegexOptions.CultureInvariant);
    static readonly Regex Hex = new(@"^[a-f0-9]{64}$",RegexOptions.CultureInvariant);
    const long MaxBlob=2L*1024*1024*1024, MaxTotal=8L*1024*1024*1024;
    const int MaxManifest=1024*1024;
    static readonly JsonSerializerOptions Opt = new(){PropertyNameCaseInsensitive=false,UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow};
    static string Full(string path)=>Path.GetFullPath(path);
    static string Bootstrap="";
    static string Updates="";
    static string QaToken="";
    const string RcProduct="Decal Labs 1.9 RC";
    const string BaselineApp="1.9.0";
    const string BaselineCatalogue="2026.12.22.1";
    static string StableUpdater=>Path.Combine(Bootstrap,"Decal-Labs-Updater.exe");
    static string QaSource=>Path.Combine(Path.GetTempPath(),"dl190-rc-updater-private","qa",QaToken);
    static void SetRoots(string token){
        QaToken=token;
        string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string product=token.Length==0?RcProduct:RcProduct+" QA";
        Bootstrap=Path.Combine(local,"Programs","La Fabrik Pixels",product);
        var data=Path.Combine(local,"La Fabrik Pixels",product);
        if(token.Length>0){Bootstrap=Path.Combine(Bootstrap,token);data=Path.Combine(data,token);}
        Updates=Path.Combine(data,"Updates");
        string defaultRoot=CanonicalDirectory(Bootstrap);
        string actual=CanonicalDirectory(AppContext.BaseDirectory);
        CheckExistingAncestors(actual);CheckExistingAncestors(Updates);
        string identity=token.Length==0?"rc190":token;
        string regName=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\LaFabrikPixels.DecalLabs.RC190"+(token.Length==0?"":".QA."+token);
        if(!OperatingSystem.IsWindows())throw new PlatformNotSupportedException("Windows requis.");
        using var reg=Registry.CurrentUser.OpenSubKey(regName,false);
        string? registered=reg?.GetValue("InstallLocation") as string;
        bool isDefault=string.Equals(actual,defaultRoot,StringComparison.OrdinalIgnoreCase);
        if(registered!=null)Ensure(string.Equals(actual,CanonicalDirectory(registered),StringComparison.OrdinalIgnoreCase),"Installation hors emplacement enregistre.");
        if(!isDefault){
            Ensure(registered!=null,"Emplacement personnalise non enregistre.");
            ValidateInstallMarker(actual,identity,false);
        }else if(File.Exists(Path.Combine(actual,".decal-labs-190-rc-install"))){
            ValidateInstallMarker(actual,identity,true);
        }
        Bootstrap=actual;
        CheckExistingAncestors(Bootstrap);CheckExistingAncestors(Updates);
    }

    static string CanonicalDirectory(string path){
        Ensure(Path.IsPathFullyQualified(path),"Chemin installation non absolu.");
        var full=Full(path).TrimEnd(Path.DirectorySeparatorChar);
        var drive=Path.GetPathRoot(full)!;
        Ensure(drive.Length==3&&drive[1]==':'&&new DriveInfo(drive).DriveType==DriveType.Fixed,"Installation sur disque local fixe requise.");
        Ensure(!string.Equals(full,drive.TrimEnd(Path.DirectorySeparatorChar),StringComparison.OrdinalIgnoreCase),"Racine disque refusee.");
        return full;
    }
    static void ValidateInstallMarker(string actual,string identity,bool allowLegacy){
        var marker=Path.Combine(actual,".decal-labs-190-rc-install");CheckExistingAncestors(marker);
        var uninstaller=Path.Combine(actual,"Uninstall-Decal-Labs-1.9-RC.exe");CheckExistingAncestors(uninstaller);
        Ensure(File.Exists(marker)&&new FileInfo(marker).Length<=4096&&File.Exists(uninstaller),"Marqueur installation manquant.");
        var lines=File.ReadAllLines(marker,Encoding.ASCII);
        Ensure(lines.Length==3||(allowLegacy&&lines.Length==2),"Marqueur installation invalide.");
        Ensure(lines[0]==identity&&Hex.IsMatch(lines[1])&&ShaFile(uninstaller)==lines[1],"Identite installation invalide.");
        if(lines.Length==3){
            var declared=Encoding.UTF8.GetString(Convert.FromBase64String(lines[2]));
            Ensure(string.Equals(actual,CanonicalDirectory(declared),StringComparison.OrdinalIgnoreCase),"Marqueur hors emplacement.");
        }
    }
    static int Main(string[] args)
    {
        try {
            if(args.SequenceEqual(new[]{"self-test"})){SelfTest();return 0;}
            var token="";
            if(args.Length>=2&&args[0]=="--qa"){
                token=args[1];Ensure(Regex.IsMatch(token,@"^[a-f0-9]{16}$"),"Identifiant QA invalide.");args=args.Skip(2).ToArray();
            }
            SetRoots(token);
            var cmd=args.FirstOrDefault()??"status";
            string key=ProductionPublicKeyPem;
            if(token.Length>0){
                string qaPin=Path.Combine(QaSource,"qa-public.pem");
                if(File.Exists(qaPin)){CheckExistingAncestors(qaPin);key=File.ReadAllText(qaPin);using var q=ECDsa.Create();using var prod=ECDsa.Create();q.ImportFromPem(key);prod.ImportFromPem(ProductionPublicKeyPem);Ensure(!q.ExportSubjectPublicKeyInfo().SequenceEqual(prod.ExportSubjectPublicKeyInfo()),"Clé QA distincte requise.");}
            }
            var e=new Engine(Bootstrap,Updates,key,token.Length==0);
            if(cmd=="restart-worker"){
                Ensure(args.Length==3&&int.TryParse(args[1],out _)&&long.TryParse(args[2],out _),"Restart worker invalide.");
                int pid=int.Parse(args[1]);long ticks=long.Parse(args[2]);
                try{using var p=Process.GetProcessById(pid);Ensure(p.StartTime.ToUniversalTime().Ticks==ticks,"Processus remplacé.");Ensure(EligibleHost(p.MainModule!.FileName),"Processus hors Décal Labs.");if(!p.WaitForExit(120000))return 0;}catch(ArgumentException){}
                _=e.LaunchApp();return 0;
            }
            if(cmd=="restart"){
                Ensure(args.Length==2&&int.TryParse(args[1],out _)&&int.Parse(args[1])>0,"PID invalide.");
                using var p=Process.GetProcessById(int.Parse(args[1]));
                Ensure(EligibleHost(p.MainModule!.FileName),"Processus hors Décal Labs.");
                string dotnet=Path.Combine(Bootstrap,"UpdaterRuntime","dotnet.exe");
                string dll=Path.Combine(Bootstrap,"Decal-Labs-Updater-Core.dll");
                string a=Quote(dotnet)+" "+Quote(dll)+(token.Length>0?" --qa "+token:"")+" restart-worker "+p.Id+" "+p.StartTime.ToUniversalTime().Ticks;
                _=SpawnDetached(dotnet,a,Bootstrap,true);
                Print(new{status="restarting"});return 0;
            }
            Ensure(args.Length<=((cmd=="apply"||cmd=="qa-apply-local"||cmd=="qa-check-local")?2:1),"Arguments non autorisés.");
            switch(cmd) {
                case "launch": Print(e.LaunchApp()); break;
                case "status": Print(e.Report()); break;
                case "enable": e.WithLock(()=>{e.SetConsent(true); return 0;}); Print(e.Report()); break;
                case "disable": e.WithLock(()=>{e.SetConsent(false); return 0;}); Print(e.Report()); break;
                case "auto-on": e.WithLock(()=>{e.SetAuto(true); return 0;}); Print(e.Report()); break;
                case "auto-off": e.WithLock(()=>{e.SetAuto(false); return 0;}); Print(e.Report()); break;
                case "cancel": Print(e.Cancel());break;
                case "check":
                case "auto-check":
                    e.WithLock(()=>{if(!e.CanNetwork){Print(e.Report());return 0;}if(!e.BeginCheck(cmd=="auto-check",DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())){Print(e.Report("not-due"));return 0;}
                        if(token.Length>0){Print(new{status="qa-offline",message="Les requêtes GitHub sont désactivées en QA."});return 0;}
                        using var t=new GitHubTransport();var latest=t.Latest();if(latest==null){Print(new{status="no-release",message="Aucun manifeste officiel 1.9 signé disponible."});return 0;}
                        var(testTag,testEnv)=latest.Value;var m=e.ReadEnvelope(testEnv,true);Ensure(m.release==testTag,"Le manifeste ne correspond pas au tag stable.");Print(e.CheckReport(m));return 0;});break;
                case "apply":
                    if(token.Length>0){Print(new{status="qa-offline",message="Les requêtes GitHub sont désactivées en QA."});break;}
                    if(!e.CanNetwork){Print(e.Report());break;}
                    {
                        Ensure(args.Length==2&&long.TryParse(args[1],out _)&&long.Parse(args[1])>0,"Vérifiez d'abord la version proposée.");
                        e.WithLock(()=>{if(!e.CanNetwork){Print(e.Report());return 0;}using var t=new GitHubTransport();var latest=t.Latest();
                            if(latest==null){Print(new{status="no-release"});return 0;}
                            var(tag,env)=latest.Value;var m=e.ReadEnvelope(env,true);Ensure(m.release==tag&&m.sequence==long.Parse(args[1]),"La version proposée a changé : vérifiez à nouveau.");
                            if(m.sequence<=e.High){Print(new{status="current"});return 0;}
                            e.BeginTransfer();try{Print(e.Apply(env,t));}finally{e.EndTransfer();}return 0;});
                    }break;
                case "qa-check-local":
                    Ensure(token.Length>0&&args.Length==2&&Regex.IsMatch(args[1],@"^[1-9][0-9]{0,8}$"),"Mode local QA non autorisé.");
                    var fixture=Path.Combine(QaSource,"release-"+args[1],"decallabs-update.json");CheckExistingAncestors(fixture);
                    e.WithLock(()=>{if(!e.CanNetwork){Print(e.Report());return 0;}var m=e.ReadEnvelope(File.ReadAllBytes(fixture),true);Ensure(m.sequence==long.Parse(args[1]),"Séquence QA incohérente.");Print(e.CheckReport(m));return 0;});break;
                case "qa-apply-local":
                    Ensure(token.Length>0&&args.Length==2&&Regex.IsMatch(args[1],@"^[1-9][0-9]{0,8}$"),"Mode local QA non autorisé.");
                    string qaFolder=Path.Combine(QaSource,"release-"+args[1]);CheckExistingAncestors(qaFolder);
                    var qaManifest=Path.Combine(qaFolder,"decallabs-update.json");CheckExistingAncestors(qaManifest);var qaData=File.ReadAllBytes(qaManifest);
                    e.WithLock(()=>{var m=e.ReadEnvelope(qaData,true);Ensure(m.sequence==long.Parse(args[1]),"Séquence QA incohérente.");var t=new LocalQaTransport(qaFolder);e.BeginTransfer();try{Print(e.Apply(qaData,t));}finally{e.EndTransfer();}return 0;});
                    break;
                case "rollback": e.WithLock(()=>{e.Rollback();return 0;});Print(e.Report("rolled-back"));break;
                default:throw new InvalidDataException("Commande inconnue.");
            }
            return 0;
        }catch(OperationCanceledException){Print(new{status="cancelled",message="Mise à jour annulée avant activation."});return 0;}
        catch(Exception ex){Print(new{status="error",message=ex.Message});return 1;}
    }
    static bool EligibleHost(string path){
        var p=Full(path);if(!string.Equals(Path.GetFileName(p),"Decal-Labs.exe",StringComparison.OrdinalIgnoreCase))return false;
        if(string.Equals(p,Path.Combine(Bootstrap,"Decal-Labs.exe"),StringComparison.OrdinalIgnoreCase))return true;
        var gen=Path.Combine(Updates,"generations")+Path.DirectorySeparatorChar;
        if(!p.StartsWith(gen,StringComparison.OrdinalIgnoreCase))return false;
        return Hex.IsMatch(Path.GetFileName(Path.GetDirectoryName(p)!));
    }
    static string Quote(string s)=>"\""+s.Replace("\"","\\\"")+"\"";
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] struct StartupInfo {
        public int cb;public string? reserved,desktop,title;public int x,y,xSize,ySize,xCount,yCount,fill,flags;
        public short show,reserved2;public IntPtr pReserved2,stdInput,stdOutput,stdError;
    }
    [StructLayout(LayoutKind.Sequential)] struct ProcessInfo {public IntPtr process,thread;public int pid,tid;}
    [DllImport("kernel32.dll",EntryPoint="CreateProcessW",ExactSpelling=true,CharSet=CharSet.Unicode,SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)]
    static extern bool CreateProcessW(string app,StringBuilder cmd,IntPtr pa,IntPtr ta,[MarshalAs(UnmanagedType.Bool)] bool inherit,uint flags,IntPtr env,string cwd,ref StartupInfo si,out ProcessInfo pi);
    [DllImport("kernel32.dll")] [return:MarshalAs(UnmanagedType.Bool)] static extern bool CloseHandle(IntPtr h);
    static int SpawnDetached(string app,string cmd,string cwd,bool hidden){
        CheckExistingAncestors(app);var si=new StartupInfo{cb=Marshal.SizeOf<StartupInfo>()};
        if(hidden){si.flags=1;si.show=0;}
        Ensure(CreateProcessW(app,new StringBuilder(cmd),IntPtr.Zero,IntPtr.Zero,false,hidden?0x08000000u:0u,IntPtr.Zero,cwd,ref si,out var pi),"Démarrage de Décal Labs impossible.");
        CloseHandle(pi.thread);CloseHandle(pi.process);return pi.pid;
    }
    static void Print(object o)=>Console.WriteLine(JsonSerializer.Serialize(o));

    static string Sha(byte[] b)=>Convert.ToHexString(SHA256.HashData(b)).ToLowerInvariant();
    static string ShaFile(string p) {using var f=File.OpenRead(p);return Convert.ToHexString(SHA256.HashData(f)).ToLowerInvariant();}
    static void Ensure(bool c,string msg){if(!c)throw new InvalidDataException(msg);}
    static bool IsReparse(string p)=> (File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0;
    static void CheckExistingAncestors(string path)
    {
        var p=Full(path);
        while(!string.IsNullOrEmpty(p)){
            if(File.Exists(p)||Directory.Exists(p))Ensure(!IsReparse(p),"Un chemin contient un lien ou point de jonction : "+p);
            var parent=Path.GetDirectoryName(p);
            if(parent==null||parent==p)break; p=parent;
        }
    }
    static string Under(string root,string relative)
    {
        Ensure(AllowedPath(relative),"Chemin non autorisé.");
        var p=Full(Path.Combine(root,relative.Replace('/',Path.DirectorySeparatorChar)));
        Ensure(p.StartsWith(Full(root).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase),"Chemin hors installation.");
        CheckExistingAncestors(p);return p;
    }
    static bool AllowedPath(string p)
    {
        if(p=="catalogue/catalogue-index.json")return true;
        if(p.StartsWith("catalogue/",StringComparison.Ordinal)){var leaf=p["catalogue/".Length..];return Name.IsMatch(leaf)&&leaf.EndsWith(".bin",StringComparison.Ordinal)&&!leaf.Contains("..");}
        // Exact bootstrap application files or .NET/WebView dependencies, no directories, shell scripts or installers.
        if(!Name.IsMatch(p)||p.Contains('/')||p.Contains('\\')||p.Contains(':')||p.EndsWith('.'))return false;
        if(p.Equals("editor.html",StringComparison.Ordinal)||p.Equals("guide.html",StringComparison.Ordinal)||p.Equals("Decal-Labs.exe",StringComparison.Ordinal)||p.Equals("Microsoft-WebView2-SDK-LICENSE.txt",StringComparison.Ordinal))return true;
        if(p.StartsWith("Decal-Labs-Updater",StringComparison.OrdinalIgnoreCase))return false;
        return p.EndsWith(".dll",StringComparison.OrdinalIgnoreCase)
            || p.Equals("Decal-Labs.exe.config",StringComparison.Ordinal)
            || p.Equals("Decal-Labs.runtimeconfig.json",StringComparison.Ordinal)
            || p.Equals("Decal-Labs.deps.json",StringComparison.Ordinal);
    }
    static void NoDuplicates(JsonElement x)
    {
        if(x.ValueKind==JsonValueKind.Object){var s=new HashSet<string>(StringComparer.Ordinal);foreach(var p in x.EnumerateObject()){Ensure(s.Add(p.Name),"Clé JSON dupliquée.");NoDuplicates(p.Value);}}
        if(x.ValueKind==JsonValueKind.Array)foreach(var v in x.EnumerateArray())NoDuplicates(v);
    }
    static T Parse<T>(byte[] bytes){Ensure(bytes.Length<=MaxManifest,"Document JSON trop volumineux.");using var d=JsonDocument.Parse(bytes,new JsonDocumentOptions{MaxDepth=20});NoDuplicates(d.RootElement);return JsonSerializer.Deserialize<T>(bytes,Opt)??throw new InvalidDataException("JSON absent.");}
    sealed record Envelope(string payload,string signature);
    sealed record FileSpec(string path,string tag,string asset,long size,string sha256);
    sealed record Manifest(int schema,long sequence,string expires_utc,string release,string app_version,string catalogue_version,int catalogue_schema,int min_catalogue_schema,int max_catalogue_schema,FileSpec[] files);
    sealed record State(long high,string? current,string? previous);
    sealed record Settings(bool enabled,bool auto_check=false,long last_check_utc=0);
    static string OfficialAsset(string tag,string asset){
        Ensure(Tag.IsMatch(tag)&&Name.IsMatch(asset)&&asset!="."&&asset!="..","Nom ou tag officiel invalide.");
        return Repo+tag+"/"+asset;
    }
    static void ValidateManifest(Manifest m,bool fresh)
    {
        Ensure(m.schema==1&&m.sequence>0&&Tag.IsMatch(m.release),"Version de manifeste non supportée.");
        Ensure(Tag.IsMatch("v"+m.app_version)&&Name.IsMatch(m.catalogue_version),"Version de contenu non supportée.");
        Ensure(m.catalogue_schema==1&&m.min_catalogue_schema<=1&&m.max_catalogue_schema>=1,"Schéma catalogue incompatible."); // exact host v1
        Ensure(DateTimeOffset.TryParseExact(m.expires_utc,"yyyy-MM-dd'T'HH:mm:ss'Z'",CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out var expires),"Date d'expiration invalide.");
        if(fresh)Ensure(expires>DateTimeOffset.UtcNow&&expires<DateTimeOffset.UtcNow.AddDays(366),"Manifeste expiré ou horizon excessif.");
        Ensure(m.files!=null&&m.files.Length>=Required.Length&&m.files.Length<=256,"Liste de fichiers invalide.");
        var paths=new HashSet<string>(StringComparer.OrdinalIgnoreCase); long total=0;
        foreach(var f in m.files!){
            Ensure(AllowedPath(f.path)&&paths.Add(f.path),"Chemin non autorisé ou dupliqué.");
            _=OfficialAsset(f.tag,f.asset);Ensure(Hex.IsMatch(f.sha256)&&f.size>0&&f.size<=MaxBlob,"Taille / SHA invalide.");
            total=checked(total+f.size);Ensure(total<=MaxTotal,"Limite de taille globale dépassée.");
        }
        foreach(var p in Required)Ensure(m.files.Any(f=>f.path==p),"Fichier obligatoire manquant : "+p);
    }

    interface ITransport {Stream Open(FileSpec f);}
    sealed class GitHubTransport: ITransport,IDisposable
    {
        readonly HttpClient http=new(new HttpClientHandler{AllowAutoRedirect=false,UseProxy=false,UseCookies=false,AutomaticDecompression=DecompressionMethods.None}){Timeout=TimeSpan.FromMinutes(10)};
        public GitHubTransport(){http.DefaultRequestHeaders.UserAgent.ParseAdd("DecalLabs-Updater/1");}
        static bool Cdn(Uri u)=>u.Scheme=="https"&&u.IsDefaultPort&&u.UserInfo.Length==0&&u.Fragment.Length==0&&(u.Host=="release-assets.githubusercontent.com"||u.Host=="objects.githubusercontent.com");
        public static bool PermittedRedirect(string from,Uri target) => Cdn(target) && (from.StartsWith(Repo,StringComparison.Ordinal)||Cdn(new Uri(from)));
        HttpResponseMessage Get(string url,bool asset)
        {
            for(int i=0;i<5;i++){
                var r=http.GetAsync(url,HttpCompletionOption.ResponseHeadersRead).GetAwaiter().GetResult();
                if((int)r.StatusCode>=300&&(int)r.StatusCode<400){
                    var next=r.Headers.Location; r.Dispose();
                    Ensure(asset&&next!=null&&next.IsAbsoluteUri&&PermittedRedirect(url,next),"Redirection non autorisée.");url=next!.ToString();continue;
                }
                try{r.EnsureSuccessStatusCode();return r;}catch{r.Dispose();throw;}
            }
            throw new InvalidDataException("Trop de redirections.");
        }
        static byte[] Capped(Stream f,int cap) {
            using var mem=new MemoryStream();var b=new byte[32768];int n;
            while((n=f.Read(b))>0){Ensure(mem.Length+n<=cap,"Réponse trop volumineuse."); mem.Write(b,0,n);}return mem.ToArray();
        }
        public (string tag,byte[] envelope)? Latest()
        {
            HttpResponseMessage response;try{response=Get(LatestApi,false);}catch(HttpRequestException ex) when(ex.StatusCode==HttpStatusCode.NotFound){return null;}
            using var r=response;
            using var d=JsonDocument.Parse(Capped(r.Content.ReadAsStream(),MaxManifest));NoDuplicates(d.RootElement);
            var root=d.RootElement; Ensure(!root.GetProperty("draft").GetBoolean()&&!root.GetProperty("prerelease").GetBoolean(),"Release non stable.");
            var tag=root.GetProperty("tag_name").GetString()??"";Ensure(Tag.IsMatch(tag),"Tag invalide.");
            if(Version.Parse(tag[1..])<Version.Parse("1.9.0"))return null;
            try{using var a=Get(OfficialAsset(tag,"decallabs-update.json"),true);return (tag,Capped(a.Content.ReadAsStream(),MaxManifest));}
            catch(HttpRequestException ex) when(ex.StatusCode==HttpStatusCode.NotFound){return null;}
        }
        public Stream Open(FileSpec f) {var r=Get(OfficialAsset(f.tag,f.asset),true); if(r.Content.Headers.ContentLength is long n && n!=f.size){r.Dispose();throw new InvalidDataException("Longueur HTTP incorrecte.");} return new OwnedStream(r);}
        public void Dispose()=>http.Dispose();
    }
    sealed class LocalQaTransport: ITransport {
        readonly string dir;
        public LocalQaTransport(string dir){this.dir=Full(dir);}
        public Stream Open(FileSpec f){
            Ensure(Name.IsMatch(f.asset),"Asset local non autorisé.");
            var p=Full(Path.Combine(dir,"assets",f.asset));Ensure(p.StartsWith(dir+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase),"Asset hors QA.");CheckExistingAncestors(p);
            return File.OpenRead(p);
        }
    }

    sealed class OwnedStream: Stream
    {
        readonly HttpResponseMessage resp; readonly Stream inner;
        public OwnedStream(HttpResponseMessage r){resp=r;inner=r.Content.ReadAsStream();}
        public override bool CanRead=>true;public override bool CanSeek=>false;public override bool CanWrite=>false;public override long Length=>throw new NotSupportedException();public override long Position{get=>throw new NotSupportedException();set=>throw new NotSupportedException();}
        public override int Read(byte[] b,int o,int c){using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(60));return inner.ReadAsync(b.AsMemory(o,c),timeout.Token).AsTask().GetAwaiter().GetResult();}
        public override void Flush()=>throw new NotSupportedException();public override long Seek(long x,SeekOrigin o)=>throw new NotSupportedException();public override void SetLength(long x)=>throw new NotSupportedException();public override void Write(byte[]b,int o,int c)=>throw new NotSupportedException();
        protected override void Dispose(bool disposing){if(disposing){inner.Dispose();resp.Dispose();}base.Dispose(disposing);}
    }

    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    [return: MarshalAs(UnmanagedType.Bool)] static extern bool MoveFileEx(string from,string to,int flags);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    [return: MarshalAs(UnmanagedType.Bool)] static extern bool CreateHardLink(string newPath,string existing,IntPtr security);
    static void AtomicWrite(string p,byte[] content)
    {
        CheckExistingAncestors(p);Directory.CreateDirectory(Path.GetDirectoryName(p)!);
        var tmp=p+".tmp-"+Guid.NewGuid().ToString("N");
        try {
            using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(content);f.Flush(true);}
            if(OperatingSystem.IsWindows()){if(!MoveFileEx(tmp,p,1|8))throw new IOException("Échec du commit atomique.",Marshal.GetLastWin32Error());}
            else File.Move(tmp,p,true);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }

    sealed class Engine
    {
        readonly string bootstrap,root,objects,generations,statePath,settingsPath,key,activeTransfer,cancelTransfer; readonly bool requireTrustedBootstrap; string? transferId=null;
        public Engine(string bootstrap,string root,string key,bool requireTrustedBootstrap=false)
        {
            this.bootstrap=Full(bootstrap);this.root=Full(root);this.key=key;this.requireTrustedBootstrap=requireTrustedBootstrap;
            objects=Path.Combine(root,"objects");generations=Path.Combine(root,"generations");statePath=Path.Combine(root,"state.json");settingsPath=Path.Combine(root,"settings.json");activeTransfer=Path.Combine(root,"transfer-active.txt");cancelTransfer=Path.Combine(root,"transfer-cancel.txt");
            CheckExistingAncestors(this.bootstrap);CheckExistingAncestors(this.root);
        }
        public T WithLock<T>(Func<T> body) {
            using var mutex=new Mutex(false,@"Local\DecalLabsUpdater_"+Sha(Encoding.UTF8.GetBytes(root.ToUpperInvariant())));
            var acquired=false;try{try{acquired=mutex.WaitOne(TimeSpan.FromSeconds(10));}catch(AbandonedMutexException){acquired=true;}Ensure(acquired,"Une mise à jour est déjà en cours.");return body();}finally{if(acquired)mutex.ReleaseMutex();}
        }
        Settings ReadSettings(){
            CheckExistingAncestors(settingsPath);
            return File.Exists(settingsPath)?Parse<Settings>(File.ReadAllBytes(settingsPath)):new Settings(false,false);
        }
        public bool Enabled=>ReadSettings().enabled;
        public bool CanNetwork=>Enabled&&key.Length>0&&(!requireTrustedBootstrap||BootstrapManifest()!=null);
        public long High=>ReadState().high;
        Manifest? BootstrapManifest(){
            var p=Path.Combine(bootstrap,"bootstrap-manifest.json");if(!File.Exists(p))return null;
            CheckExistingAncestors(p);
            var e=Parse<Envelope>(File.ReadAllBytes(p));var payload=Convert.FromBase64String(e.payload);var sig=Convert.FromBase64String(e.signature);
            using var ec=ECDsa.Create();ec.ImportFromPem(ProductionPublicKeyPem);
            Ensure(ec.VerifyData(payload,sig,HashAlgorithmName.SHA256,DSASignatureFormat.Rfc3279DerSequence),"Manifeste initial non signé ou modifié.");
            var m=Parse<Manifest>(payload);ValidateManifest(m,false);return m;
        }
        Manifest? SelectedManifest(string dir){
            var boot=Full(bootstrap).TrimEnd(Path.DirectorySeparatorChar);
            if(string.Equals(Full(dir).TrimEnd(Path.DirectorySeparatorChar),boot,StringComparison.OrdinalIgnoreCase))return BootstrapManifest();
            return VerifyGeneration(Path.GetFileName(dir),false);
        }
        public void SetConsent(bool b){var s=ReadSettings();AtomicWrite(settingsPath,JsonSerializer.SerializeToUtf8Bytes(s with{enabled=b,auto_check=b&&s.auto_check}));}
        public void SetAuto(bool b){var s=ReadSettings();Ensure(!b||s.enabled,"Activez d'abord les mises à jour.");AtomicWrite(settingsPath,JsonSerializer.SerializeToUtf8Bytes(s with{auto_check=b}));}
        public bool BeginCheck(bool automatic,long now){
            var s=ReadSettings();if(!s.enabled||automatic&&!s.auto_check)return false;
            const long interval=30L*60*1000;
            if(automatic&&s.last_check_utc>now){AtomicWrite(settingsPath,JsonSerializer.SerializeToUtf8Bytes(s with{last_check_utc=now}));return false;}
            if(automatic&&s.last_check_utc>0&&now-s.last_check_utc<interval)return false;
            AtomicWrite(settingsPath,JsonSerializer.SerializeToUtf8Bytes(s with{last_check_utc=now}));return true;
        }
        public object CheckReport(Manifest m){
            var high=ReadState().high;var dir=ActivePath();var old=SelectedManifest(dir);
            var prev=old?.files.ToDictionary(x=>x.path,StringComparer.Ordinal)??new Dictionary<string,FileSpec>();
            bool changed(FileSpec f)=>!prev.TryGetValue(f.path,out var x)||x.sha256!=f.sha256;
            bool cached(FileSpec f){var p=Obj(f);return File.Exists(p)&&new FileInfo(p).Length==f.size;}
            var bytes=m.files.Where(f=>changed(f)&&!cached(f)).Sum(f=>f.size);
            if(old!=null){Ensure(Version.Parse(m.app_version)>=Version.Parse(old.app_version),"Version application antérieure refusée.");if(Version.TryParse(m.catalogue_version,out var v)&&Version.TryParse(old.catalogue_version,out var p))Ensure(v>=p,"Version catalogue antérieure refusée.");}
            bool appChanged=m.files.Any(f=>!f.path.StartsWith("catalogue/",StringComparison.Ordinal)&&changed(f)),catChanged=m.files.Any(f=>f.path.StartsWith("catalogue/",StringComparison.Ordinal)&&changed(f));
            bool versionChanged=old==null||m.app_version!=old.app_version||m.catalogue_version!=old.catalogue_version;
            return new{status=m.sequence>high&&versionChanged&&(appChanged||catChanged)?"available":"current",m.sequence,m.app_version,m.catalogue_version,files=m.files.Length,download_bytes=bytes,app_changed=appChanged,catalogue_changed=catChanged};
        }
        public object Report(string? result=null){
            var set=ReadSettings();var state=ReadState();var dir=ActivePath();var m=SelectedManifest(dir);
            var boot=BootstrapManifest();
            string selected=string.Equals(Full(dir).TrimEnd(Path.DirectorySeparatorChar),Full(bootstrap).TrimEnd(Path.DirectorySeparatorChar),StringComparison.OrdinalIgnoreCase)?"bootstrap":Path.GetFileName(dir);
            return new{status=result??(!set.enabled?"disabled":key.Length==0?"release-key-not-configured":requireTrustedBootstrap&&boot==null?"bootstrap-unverified":"enabled"),enabled=set.enabled,auto_check=set.auto_check,last_check_utc=set.last_check_utc,release_key_configured=key.Length>0,active=selected,activePath=dir,previous=state.previous??"bootstrap",sequence=state.high,app_version=m?.app_version??BaselineApp,catalogue_version=m?.catalogue_version??BaselineCatalogue,rollback_available=state.current!=null};
        }
        State ReadState(){
            if(!File.Exists(statePath))return new(BootstrapManifest()?.sequence??0,null,null);
            CheckExistingAncestors(statePath);var s=Parse<State>(File.ReadAllBytes(statePath));Ensure(s.high>=0&&(s.current==null||Hex.IsMatch(s.current))&&(s.previous==null||Hex.IsMatch(s.previous)),"Pointeur local invalide.");return s;
        }
        public void BeginTransfer(){transferId=Guid.NewGuid().ToString("N");AtomicWrite(activeTransfer,Encoding.UTF8.GetBytes(transferId));}
        public void EndTransfer(){
            CheckExistingAncestors(activeTransfer);CheckExistingAncestors(cancelTransfer);
            if(File.Exists(activeTransfer)&&File.ReadAllText(activeTransfer)==transferId)File.Delete(activeTransfer);
            if(File.Exists(cancelTransfer)&&File.ReadAllText(cancelTransfer)==transferId)File.Delete(cancelTransfer);
            transferId=null;
        }
        public object Cancel(){
            CheckExistingAncestors(activeTransfer);
            if(!File.Exists(activeTransfer))return new{status="idle"};
            var id=File.ReadAllText(activeTransfer);Ensure(Regex.IsMatch(id,@"^[a-f0-9]{32}$"),"Transfert invalide.");
            AtomicWrite(cancelTransfer,Encoding.UTF8.GetBytes(id));return new{status="cancelling"};
        }
        void CheckCancelled(){if(transferId==null)return;CheckExistingAncestors(cancelTransfer);if(File.Exists(cancelTransfer)&&File.ReadAllText(cancelTransfer)==transferId)throw new OperationCanceledException();}
        public Manifest ReadEnvelope(byte[] env,bool fresh)
        {
            Ensure(key.Length>0,"Clé publique de diffusion non configurée.");
            var e=Parse<Envelope>(env);var payload=Convert.FromBase64String(e.payload);var sig=Convert.FromBase64String(e.signature);
            using var ec=ECDsa.Create();ec.ImportFromPem(key);Ensure(ec.KeySize==256,"Clé P-256 attendue.");
            Ensure(ec.VerifyData(payload,sig,HashAlgorithmName.SHA256,DSASignatureFormat.Rfc3279DerSequence),"Signature du manifeste invalide.");
            var m=Parse<Manifest>(payload);ValidateManifest(m,fresh);return m;
        }
        static bool ValidFile(string p,FileSpec f) {CheckExistingAncestors(p);return File.Exists(p)&&new FileInfo(p).Length==f.size&&ShaFile(p)==f.sha256;}
        string Obj(FileSpec f)=>Path.Combine(objects,f.sha256);
        string Gen(string digest){Ensure(Hex.IsMatch(digest),"Empreinte invalide.");var p=Path.Combine(generations,digest);CheckExistingAncestors(p);return p;}
        static void LinkOrCopy(string from,string to){
            CheckExistingAncestors(from);CheckExistingAncestors(to);Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            if(OperatingSystem.IsWindows()&&CreateHardLink(to,from,IntPtr.Zero))return;
            File.Copy(from,to,false);
        }
        void ImportFromBootstrapOrCurrent(FileSpec f,string? current)
        {
            var p=Obj(f);if(ValidFile(p,f))return;
            foreach(var r in new[]{bootstrap,current==null?bootstrap:Gen(current)}.Distinct(StringComparer.OrdinalIgnoreCase)){
                var q=Under(r,f.path);
                if(!ValidFile(q,f))continue;
                var tmp=p+".tmp-"+Guid.NewGuid().ToString("N");
                try{LinkOrCopy(q,tmp);Ensure(ValidFile(tmp,f),"Copie locale invalide.");File.Move(tmp,p,true);}finally{if(File.Exists(tmp))File.Delete(tmp);}
                return;
            }
        }
        void Download(FileSpec f,ITransport t) {
            var dest=Obj(f);if(ValidFile(dest,f))return;
            var tmp=dest+".tmp-"+Guid.NewGuid().ToString("N");
            try{
                using(var input=t.Open(f))
                using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                    using var h=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);var b=new byte[1024*1024];long n=0;int x;
                    while((x=input.Read(b))>0){CheckCancelled();n+=x;Ensure(n<=f.size,"Fichier trop volumineux.");h.AppendData(b,0,x);output.Write(b,0,x);}
                    Ensure(n==f.size&&Convert.ToHexString(h.GetHashAndReset()).ToLowerInvariant()==f.sha256,"Fichier incomplet ou corrompu.");
                    output.Flush(true);
                }
                File.Move(tmp,dest,true);
            }finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
        static void ValidateIndex(Manifest m,string dir)
        {
            // Validate native v1 seek contract before activation, without decoding images.
            var p=Under(dir,"catalogue/catalogue-index.json");
            Ensure(new FileInfo(p).Length<20*1024*1024,"Index trop volumineux.");
            using var json=JsonDocument.Parse(File.ReadAllBytes(p),new JsonDocumentOptions{MaxDepth=20});
            NoDuplicates(json.RootElement);var r=json.RootElement;
            Ensure(r.GetProperty("schema").GetInt32()==1,"Format d'index non supporté.");
            Ensure(r.GetProperty("catalogueVersion").GetString()==m.catalogue_version,"Version catalogue incohérente.");
            long current=0;var ranges=new List<(long start,long end)>();
            var packPaths=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(var pack in r.GetProperty("packs").EnumerateArray()){
                var name=pack.GetProperty("file").GetString()??"";
                string path="catalogue/"+name;
                Ensure(AllowedPath(path)&&name.EndsWith(".bin",StringComparison.Ordinal)&&packPaths.Add(path),"Pack invalide ou dupliqué.");
                var spec=m.files.SingleOrDefault(f=>f.path==path);
                Ensure(spec!=null,"Pack manquant du manifeste.");
                var start=pack.GetProperty("start").GetInt64();var length=pack.GetProperty("length").GetInt64();
                Ensure(start==current&&length==spec!.size&&pack.GetProperty("sha256").GetString()==spec.sha256,"Pack incompatible avec manifeste.");
                current=checked(current+length);ranges.Add((start,current));
            }
            Ensure(ranges.Count>0&&current==r.GetProperty("bankSize").GetInt64(),"Banque incohérente.");
            Ensure(m.files.Where(f=>f.path.StartsWith("catalogue/",StringComparison.Ordinal)&&f.path.EndsWith(".bin",StringComparison.Ordinal)).All(f=>packPaths.Contains(f.path)),"Pack inutilisé.");
            var media=new HashSet<string>{"image/png","image/webp","image/jpeg","image/svg+xml","application/gzip"};
            var n=0;var spans=new HashSet<string>(StringComparer.Ordinal);
            foreach(var allowed in r.GetProperty("allow").EnumerateObject()){
                n++;Ensure(n<=200000,"Trop de références.");
                var pair=allowed.Name.Split('/');
                Ensure(pair.Length==2&&long.TryParse(pair[0],NumberStyles.None,CultureInfo.InvariantCulture,out _)&&long.TryParse(pair[1],NumberStyles.None,CultureInfo.InvariantCulture,out _),"Référence invalide.");
                var off=long.Parse(pair[0],CultureInfo.InvariantCulture);var len=long.Parse(pair[1],CultureInfo.InvariantCulture);
                Ensure(len>0&&off>=0&&off<=current&&len<=current-off&&ranges.Any(x=>off>=x.start&&off+len<=x.end),"Référence hors pack.");
                Ensure(media.Contains(allowed.Value.GetString()??""),"Type de média non autorisé.");spans.Add(allowed.Name);
            }
            Ensure(n>0,"Aucune référence média.");
            var ids=new HashSet<string>(StringComparer.Ordinal);foreach(var row in r.GetProperty("rows").EnumerateArray()){
                Ensure(row.ValueKind==JsonValueKind.Array&&row.GetArrayLength()>=16&&row.GetArrayLength()<=64,"Ligne catalogue invalide.");
                string id=row[0].GetString()??"";Ensure(id.Length>0&&id.Length<=140&&ids.Add(id),"Identifiant catalogue invalide ou dupliqué.");
                long w=row[6].GetInt64(),h=row[7].GetInt64();Ensure(w>0&&h>0&&w<=32768&&h<=32768,"Dimensions catalogue invalides.");
                string master=row[9].GetInt64()+"/"+row[10].GetInt64(),thumb=row[11].GetInt64()+"/"+row[12].GetInt64();
                Ensure(spans.Contains(master)&&spans.Contains(thumb),"Référence image absente de l’index.");
                Ensure(ids.Count<=100000,"Trop de lignes catalogue.");
            }Ensure(ids.Count>0,"Catalogue vide.");
        }
        Manifest VerifyGeneration(string digest,bool full)
        {
            var dir=Gen(digest);var path=Path.Combine(dir,"update-envelope.json");CheckExistingAncestors(path);
            var bytes=File.ReadAllBytes(path);Ensure(Sha(bytes)==digest,"Enveloppe locale modifiée.");var m=ReadEnvelope(bytes,false);
            // Do not rehash a gigabyte every launch; executable/HTML/index/small DLL integrity checked.
            foreach(var f in m.files){
                var p=Under(dir,f.path);Ensure(File.Exists(p)&&new FileInfo(p).Length==f.size,"Génération incomplète.");
                if(full||!f.path.EndsWith(".bin",StringComparison.Ordinal))Ensure(ValidFile(p,f),"Génération corrompue.");
            }
            ValidateIndex(m,dir);
            return m;
        }
        public object Apply(byte[] env,ITransport t,Action? beforeCommit=null)
        {
            // Gate even fixture transport, preventing accidental calls in disabled state.
            if(!Enabled||key.Length==0)return new{status="disabled",downloads=0,bytes=0L};
            var m=ReadEnvelope(env,true);var old=ReadState();Ensure(m.sequence>old.high,"Mise à jour ancienne ou rejouée."); var oldManifest=SelectedManifest(ActivePath());if(oldManifest!=null){Ensure(Version.Parse(m.app_version)>=Version.Parse(oldManifest.app_version),"Version application antérieure refusée.");if(Version.TryParse(m.catalogue_version,out var v)&&Version.TryParse(oldManifest.catalogue_version,out var p))Ensure(v>=p,"Version catalogue antérieure refusée.");}CheckCancelled();
            Directory.CreateDirectory(objects);Directory.CreateDirectory(generations);CheckExistingAncestors(objects);CheckExistingAncestors(generations);
            int downloads=0;long written=0;
            foreach(var f in m.files){
                CheckCancelled();ImportFromBootstrapOrCurrent(f,old.current);
                if(!ValidFile(Obj(f),f)){Download(f,t);downloads++;written+=f.size;}
            }
            var hash=Sha(env);var dest=Gen(hash);
            if(!Directory.Exists(dest)){
                var stage=Path.Combine(generations,"stage-"+Guid.NewGuid().ToString("N"));
                try {
                    Directory.CreateDirectory(stage);
                    foreach(var f in m.files){var p=Under(stage,f.path);LinkOrCopy(Obj(f),p);Ensure(ValidFile(p,f),"Génération mal écrite.");}
                    AtomicWrite(Path.Combine(stage,"update-envelope.json"),env);
                    Directory.Move(stage,dest);
                } finally {
                    if(Directory.Exists(stage)){Ensure(Full(stage).StartsWith(Full(generations)+Path.DirectorySeparatorChar+"stage-",StringComparison.OrdinalIgnoreCase),"Nettoyage refusé.");Directory.Delete(stage,true);}
                }
            }
            VerifyGeneration(hash,true);
            CheckCancelled();beforeCommit?.Invoke();CheckCancelled();
            AtomicWrite(statePath,JsonSerializer.SerializeToUtf8Bytes(new State(m.sequence,hash,old.current)));
            return new{status="installed",downloads,bytes=written};
        }
        public void Rollback() {
            var s=ReadState();Ensure(s.current!=null,"Aucune version précédente.");
            if(s.previous!=null)VerifyGeneration(s.previous,true);
            // null means original installed bootstrap. Keep high-water mark to reject old network replay.
            if(s.previous==null)foreach(var p in Required)Ensure(File.Exists(Under(bootstrap,p)),"Version initiale incomplète.");
            AtomicWrite(statePath,JsonSerializer.SerializeToUtf8Bytes(new State(s.high,s.previous,s.current)));
        }
        public string ActivePath()
        {
            var s=ReadState();
            if(s.current==null)return bootstrap;
            try {VerifyGeneration(s.current,false);return Gen(s.current);}
            catch{
                if(s.previous!=null){try{VerifyGeneration(s.previous,false);return Gen(s.previous);}catch{}}
                return bootstrap;
            }
        }
        public object LaunchApp(){
            var dir=ActivePath();var app=Under(dir,"Decal-Labs.exe");
            Ensure(File.Exists(app),"Application Décal Labs absente.");
            if(string.Equals(Full(dir).TrimEnd(Path.DirectorySeparatorChar),Full(bootstrap).TrimEnd(Path.DirectorySeparatorChar),StringComparison.OrdinalIgnoreCase)){
                var m=BootstrapManifest();if(m!=null){
                    foreach(var f in m.files){var p=Under(dir,f.path);Ensure(File.Exists(p)&&new FileInfo(p).Length==f.size,"Installation initiale incomplète.");if(!f.path.EndsWith(".bin",StringComparison.Ordinal))Ensure(ValidFile(p,f),"Installation initiale modifiée.");}
                    ValidateIndex(m,dir);
                }
            }
            Environment.SetEnvironmentVariable("DECALLABS_UPDATER_EXE",StableUpdater);
            Environment.SetEnvironmentVariable("DECALLABS_UPDATER_QA_TOKEN",QaToken);
            var pid=SpawnDetached(app,Quote(app),dir,QaToken.Length>0);
            return new{status="launched",pid,activePath=dir,exe=app};
        }
    }
    sealed class FixtureTransport: ITransport
    {
        readonly Dictionary<string,byte[]> assets;public int Calls;
        public FixtureTransport(Dictionary<string,byte[]> a){assets=a;}
        public Stream Open(FileSpec f){Calls++;return new MemoryStream(assets[f.asset],false);}
    }
    static byte[] Sign(Manifest m,ECDsa k){var p=JsonSerializer.SerializeToUtf8Bytes(m);return JsonSerializer.SerializeToUtf8Bytes(new Envelope(Convert.ToBase64String(p),Convert.ToBase64String(k.SignData(p,HashAlgorithmName.SHA256,DSASignatureFormat.Rfc3279DerSequence))));}
    static void RefreshIndex(Dictionary<string,byte[]> files,string cat="cat1")
    {
        long offset=0;var packs=new List<object>();var allow=new Dictionary<string,string>();
        foreach(var name in new[]{"base.bin","append.bin"}){
            var b=files["catalogue/"+name];packs.Add(new {file=name,start=offset,length=b.Length,sha256=Sha(b)});
            allow.Add(offset+"/1","image/webp");offset+=b.Length;
        }
        var rows=new object[][]{new object[]{"FIXTURE","Demo","Test","Autres","Paysage","",1,1,"International",0,1,0,1,"test","International","image/webp"}};files["catalogue/catalogue-index.json"]=JsonSerializer.SerializeToUtf8Bytes(new{schema=1,catalogueVersion=cat,bankSize=offset,packs,allow,rows});
    }
    static void SelfTest()
    {
        // Fixture root exclusively own created Temp directory; no actual user installation or net.
        var lab=Path.Combine(Path.GetTempPath(),"DecalLabs-updater-fixture-"+Guid.NewGuid().ToString("N"));
        var boot=Path.Combine(lab,"boot");var upd=Path.Combine(lab,"Updates");Directory.CreateDirectory(boot);
        try{
            using var k=ECDsa.Create(ECCurve.NamedCurves.nistP256); var pin=k.ExportSubjectPublicKeyInfoPem();
            var data=FixturePaths.ToDictionary(x=>x,x=>Encoding.UTF8.GetBytes("initial "+x));
            RefreshIndex(data);
            foreach(var (p,b) in data){var path=Under(boot,p);Directory.CreateDirectory(Path.GetDirectoryName(path)!);File.WriteAllBytes(path,b);}
            var project=Path.Combine(lab,"project.txt");File.WriteAllText(project,"preserve");
            var e=new Engine(boot,upd,pin);
            var assets=new Dictionary<string,byte[]>();
            Manifest Build(long sequence,string app,string cat,Dictionary<string,byte[]> files) {
                var tag="v1.8."+sequence;
                var f=files.Select((v,i)=>{var asset="fixture-"+sequence+"-"+i+".bin"; assets[asset]=v.Value;return new FileSpec(v.Key,tag,asset,v.Value.Length,Sha(v.Value));}).ToArray();
                return new Manifest(1,sequence,DateTimeOffset.UtcNow.AddDays(5).ToString("yyyy-MM-dd'T'HH:mm:ss'Z'"),tag,app,cat,1,1,1,f);
            }
            var checks=new List<string>();
            void Pass(string name,bool ok){Ensure(ok,"TEST FAILED "+name);checks.Add(name);}
            void Reject(string name,Action a){try{a();}catch{checks.Add(name);return;}throw new Exception("TEST FAILED accepted "+name);}
            var t=new FixtureTransport(assets);
            var m1=Build(1,"1.8.9","cat1",data);
            var env1=Sign(m1,k);
            _=e.WithLock(()=>e.Apply(env1,t));Pass("disabled causes zero transfers",t.Calls==0&&e.ActivePath()==Full(boot));
            e.SetConsent(true);
            e.SetAuto(true);long fake=1700000000000;
            Pass("automatic startup claim",e.WithLock(()=>e.BeginCheck(true,fake)));
            Pass("cross session throttle persisted",!new Engine(boot,upd,pin).WithLock(()=>new Engine(boot,upd,pin).BeginCheck(true,fake+1000)));
            Pass("29 minutes not due",!e.BeginCheck(true,fake+29L*60000));
            Pass("30 minutes due",e.BeginCheck(true,fake+30L*60000));
            e.SetConsent(false);Pass("opt-out prevents check",!e.BeginCheck(true,fake+60L*60000));e.SetConsent(true);Pass("explicit auto opt-out preserved",!e.BeginCheck(true,fake+60L*60000));
            _=e.WithLock(()=>e.Apply(env1,t));Pass("bootstrap reuse zero downloads",t.Calls==0&&e.ActivePath()!=Full(boot));
            var prior=e.ActivePath();
            var d2=new Dictionary<string,byte[]>(data);d2["catalogue/append.bin"]=Encoding.UTF8.GetBytes("new appended pack");RefreshIndex(d2,"cat2");
            var env2=Sign(Build(2,"1.8.9","cat2",d2),k);
            var count=t.Calls;_=e.WithLock(()=>e.Apply(env2,t));Pass("catalogue-only update downloads index + changed pack",t.Calls-count==2);
            Pass("app bytes unchanged",ShaFile(Under(e.ActivePath(),"Decal-Labs.exe"))==Sha(data["Decal-Labs.exe"]));
            var active2=e.ActivePath();
            e.WithLock(()=>{e.Rollback();return 0;});Pass("rollback previous generation",e.ActivePath()==prior);
            Reject("replay after rollback",()=>e.WithLock(()=>e.Apply(env2,t)));
            var d3=new Dictionary<string,byte[]>(data);d3["Decal-Labs.exe"]=Encoding.UTF8.GetBytes("new application");
            var env3=Sign(Build(3,"1.8.10","cat1",d3),k);count=t.Calls;
            _=e.WithLock(()=>e.Apply(env3,t));Pass("app-only update one changed file",t.Calls-count==1&&ShaFile(Under(e.ActivePath(),"catalogue/base.bin"))==Sha(data["catalogue/base.bin"]));
            var active3=e.ActivePath();
            var m4=Build(4,"1.8.10","cat3",d2);var f4=m4.files.First(f=>f.path=="catalogue/append.bin");
            var d4=new Dictionary<string,byte[]>(d2);d4["catalogue/append.bin"]=Encoding.UTF8.GetBytes("different append");RefreshIndex(d4,"cat3");
            m4=Build(4,"1.8.10","cat3",d4);f4=m4.files.First(f=>f.path=="catalogue/append.bin");assets[f4.asset]=Encoding.UTF8.GetBytes("different appenx");
            var env4=Sign(m4,k);Reject("corrupt payload",()=>e.WithLock(()=>e.Apply(env4,t)));Pass("corruption retains prior",e.ActivePath()==active3);
            assets[f4.asset]=d4[f4.path][..^1];Reject("truncated payload",()=>e.WithLock(()=>e.Apply(env4,t)));
            assets[f4.asset]=d4[f4.path];Reject("interruption before state commit",()=>e.WithLock(()=>e.Apply(env4,t,()=>throw new IOException("simulated interruption"))));Pass("interruption retains prior",e.ActivePath()==active3);
            var badIndex=new Dictionary<string,byte[]>(d4);
            badIndex["catalogue/catalogue-index.json"]=Encoding.UTF8.GetBytes("{\"schema\":1,\"bankSize\":99,\"packs\":[],\"allow\":{}}");
            Reject("signed invalid index rejected",()=>e.WithLock(()=>e.Apply(Sign(Build(5,"1.8.10","cat5",badIndex),k),t)));
            Pass("invalid index retains prior",e.ActivePath()==active3);
            var bad=Parse<Envelope>(env4);bad=bad with{signature=Convert.ToBase64String(new byte[]{1,2})};Reject("bad signature",()=>e.ReadEnvelope(JsonSerializer.SerializeToUtf8Bytes(bad),true));
            var unsafeFile=m4.files[0] with{path="../project.txt"};Reject("path traversal",()=>e.ReadEnvelope(Sign(m4 with{files=new[]{unsafeFile}.Concat(m4.files.Skip(1)).ToArray()},k),true));
            Reject("incompatible catalogue schema",()=>e.ReadEnvelope(Sign(m4 with{catalogue_schema=2},k),true));
            Reject("expired manifest",()=>e.ReadEnvelope(Sign(m4 with{expires_utc="2000-01-01T00:00:00Z"},k),true));
            Pass("external redirects rejected",!GitHubTransport.PermittedRedirect(Repo+"v1.8.9/test",new Uri("https://example.com/a")));
            Pass("official CDN redirect accepted",GitHubTransport.PermittedRedirect(Repo+"v1.8.9/test",new Uri("https://release-assets.githubusercontent.com/a")));
            Pass("projects remain unchanged",File.ReadAllText(project)=="preserve");
            var noKey=new Engine(boot,Path.Combine(lab,"NoKey"),""); noKey.SetConsent(true);
            count=t.Calls;_=noKey.Apply(env4,t);Pass("no production pin = no network or data",!noKey.CanNetwork&&count==t.Calls);
            Print(new{status="PASS",checks=checks.Count,passed=checks,offline=true,fixtureOnly=true,fixtureRoot=lab});
        }finally{
            Ensure(Full(lab).StartsWith(Full(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar+"DecalLabs-updater-fixture-",StringComparison.OrdinalIgnoreCase),"Refus de nettoyage.");
            Directory.Delete(lab,true);
        }
    }
}
