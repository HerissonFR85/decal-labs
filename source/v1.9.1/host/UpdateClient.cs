using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using Microsoft.Win32;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using D = System.Collections.Generic.Dictionary<string,object>;
namespace DecalLabsSplit {
 sealed class UpdateClient {
  readonly string root, profile; readonly Bank bank;
  const string AppVersion="1.9.1";
  public UpdateClient(string root,string profile,Bank bank){this.root=root;this.profile=profile;this.bank=bank;}
  static bool Eq(string a,string b){return String.Equals(a,b,StringComparison.OrdinalIgnoreCase);}
  static string Canonical(string path){
   if(String.IsNullOrEmpty(path)||!Regex.IsMatch(path,@"^[A-Za-z]:[\\/]")||path.Substring(2).Contains(":"))throw new InvalidDataException("Invalid install path.");
   string full=Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar);
   string drive=Path.GetPathRoot(full);
   if(new DriveInfo(drive).DriveType!=DriveType.Fixed||Eq(full,drive.TrimEnd(Path.DirectorySeparatorChar)))throw new InvalidDataException("Invalid install drive.");
   return full;
  }
  static bool Safe(string path){
   for(string p=Path.GetFullPath(path);!String.IsNullOrEmpty(p);){
    if((File.Exists(p)||Directory.Exists(p))&&(File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)return false;
    string parent=Path.GetDirectoryName(p);if(parent==null||parent==p)break;p=parent;
   }return true;
  }
  static string FileSha(string path){using(var f=File.OpenRead(path))using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(f)).Replace("-","").ToLowerInvariant();}
  string helperToken="";
  string Helper(){
   string name="Decal-Labs-Updater.exe";
   string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
   string token=Environment.GetEnvironmentVariable("DECALLABS_UPDATER_QA_TOKEN")??"";
   if(token.Length>0&&!Regex.IsMatch(token,"^[a-f0-9]{16}$"))return null;
   helperToken=token;
   string product="Decal Labs 1.9 RC"+(token.Length==0?"":" QA");
   string defaultRoot=Path.Combine(local,"Programs","La Fabrik Pixels",product);
   string updates=Path.Combine(local,"La Fabrik Pixels",product);
   if(token.Length>0){defaultRoot=Path.Combine(defaultRoot,token);updates=Path.Combine(updates,token);}
   string regName=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\LaFabrikPixels.DecalLabs.RC190"+(token.Length==0?"":".QA."+token);
   string registered;using(var reg=Registry.CurrentUser.OpenSubKey(regName,false)){registered=reg==null?null:reg.GetValue("InstallLocation") as string;}
   string install=Canonical(registered??defaultRoot);
   string helper=Path.Combine(install,name), configured=Environment.GetEnvironmentVariable("DECALLABS_UPDATER_EXE");
   if(!String.IsNullOrWhiteSpace(configured)&&!Eq(Path.GetFullPath(configured),helper))return null;
   if(!File.Exists(helper)||!Safe(helper))return null;
   string marker=Path.Combine(install,".decal-labs-190-rc-install"), uninstaller=Path.Combine(install,"Uninstall-Decal-Labs-1.9-RC.exe");
   bool isDefault=Eq(install,Canonical(defaultRoot));
   if(!isDefault||File.Exists(marker)){
    if(!File.Exists(marker)||new FileInfo(marker).Length>4096||!Safe(marker)||!File.Exists(uninstaller)||!Safe(uninstaller))return null;
    string[] lines=File.ReadAllLines(marker,Encoding.ASCII);
    if(!(lines.Length==3||(isDefault&&lines.Length==2))||lines[0]!=(token.Length==0?"rc190":token)||!Regex.IsMatch(lines[1],"^[a-f0-9]{64}$")||lines[1]!=FileSha(uninstaller))return null;
    if(lines.Length==3&&!Eq(Canonical(Encoding.UTF8.GetString(Convert.FromBase64String(lines[2]))),install))return null;
   }
   string running=Canonical(root), gens=Path.Combine(updates,"Updates","generations");
   if(!Eq(running,install)&&!(Eq(Path.GetDirectoryName(running),gens)&&Regex.IsMatch(Path.GetFileName(running),"^[a-f0-9]{64}$")&&Safe(running)))return null;
   return helper;
  }
  string RunningGeneration(){string leaf=new DirectoryInfo(root).Name;return Regex.IsMatch(leaf,"^[a-f0-9]{64}$")?leaf:"bootstrap";}
  D Enrich(D r){
   r["running_app_version"]=AppVersion;r["running_catalogue_version"]=bank.CatalogueVersion;r["running_generation"]=RunningGeneration();
   if(!r.ContainsKey("app_version"))r["app_version"]=AppVersion;
   if(!r.ContainsKey("catalogue_version"))r["catalogue_version"]=bank.CatalogueVersion;
   return r;
  }
  public D Run(string command,object arg){
   try{
    string input=command;
    switch(command){
     case "status":case "enable":case "disable":case "auto-on":case "auto-off":case "check":case "auto-check":case "rollback":J.Check(arg==null,"Invalid update argument.");break;
     case "apply":long seq=J.Long(arg);J.Check(seq>0,"Invalid update sequence.");input+=" "+seq.ToString(CultureInfo.InvariantCulture);break;
     case "restart":J.Check(arg==null,"Invalid restart argument.");input+=" "+Process.GetCurrentProcess().Id.ToString(CultureInfo.InvariantCulture);break;
     default:throw new InvalidDataException("Unknown update action.");
    }
    string helper=Helper();
    if(String.IsNullOrEmpty(helper))return Enrich(J.Obj("status","unavailable","enabled",false,"auto_check",false,"release_key_configured",false,"rollback_available",false));
    string helperDir=Path.GetDirectoryName(helper);
    if(helperToken.Length>0)input="--qa "+helperToken+" "+input;
    var psi=new ProcessStartInfo(helper,input){WorkingDirectory=helperDir,UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,RedirectStandardOutput=true,RedirectStandardError=true};
    using(var p=Process.Start(psi)){
     var stdout=p.StandardOutput.ReadToEndAsync();var stderr=p.StandardError.ReadToEndAsync();
     int limit=command=="apply"?1800000:command=="rollback"?120000:60000;
     if(!p.WaitForExit(limit)){try{p.Kill();p.WaitForExit();}catch{}return Enrich(J.Obj("status","error","message","Délai dépassé / Operation timed out."));}
     if(!Task.WaitAll(new Task[]{stdout,stderr},5000))return Enrich(J.Obj("status","error","message","Réponse de l’utilitaire incomplète / Incomplete updater response."));
     string response=stdout.Result.Trim();
     if(response.Length==0||response.Length>1024*1024)return Enrich(J.Obj("status",command=="status"?"unavailable":"error","message",stderr.Result.Length>0?stderr.Result.Substring(0,Math.Min(300,stderr.Result.Length)):"Invalid updater response."));
     D r=J.Dict(J.Serializer().DeserializeObject(response));
     if(p.ExitCode!=0&&J.Str(r,"status")!="error")return Enrich(J.Obj("status","error","message",J.Str(r,"message","Updater failed.")));
     return Enrich(r);
    }
   }catch(Exception e){return Enrich(J.Obj("status",command=="status"?"unavailable":"error","message",e.Message));}
  }
 }
}
