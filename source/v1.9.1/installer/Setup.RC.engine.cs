using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing; using System.Net; using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

static partial class Setup {
 const string Label="Décal Labs 1.9.1";
 const string Folder="Decal Labs 1.9 RC";
 const string Publisher="La Fabrik Pixels";
 const string App="Decal-Labs.exe";
 const string Remove="Uninstall-Decal-Labs-1.9-RC.exe";
 const string Receipt=".decal-labs-190-rc-install";
 const string ArpBase=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\LaFabrikPixels.DecalLabs.RC190";
 static bool quiet, remove, noShortcuts, desktop, autoUpdates=true, existingUpdatePrefs; static string qa, bundle, own;
 class Manifest { public string version; public List<Archive> archives; }
 class Archive { public string name; public long size; public string sha256; public List<Part> entries; }
 class Part { public string path; public long size; public string sha256; }

 [STAThread] static int Main(string[] args) {
  try {
   string without=Application.ExecutablePath;
   string def=Path.GetDirectoryName(without);
   own=without;
   remove=Path.GetFileName(own).Equals(Remove,StringComparison.OrdinalIgnoreCase);
   foreach(string dummy in args) if(dummy=="--quiet") quiet=true;
   for(int i=0;i<args.Length;i++){
    string s=args[i];
    if(s=="--quiet")continue;
    if(s=="--uninstall"){remove=true;continue;}
    if(s=="--no-shortcuts"){noShortcuts=true;continue;}
    if(s=="--desktop"){desktop=true;continue;}
    if(s=="--no-auto-updates"){autoUpdates=false;continue;}
    if(s=="--qa"&&i+1<args.Length&&qa==null){qa=args[++i];if(!Regex.IsMatch(qa,"^[a-f0-9]{12,32}$"))throw new Exception("Identifiant QA invalide.");continue;}
    if(s=="--install-dir"&&i+1<args.Length&&explicitRoot==null){explicitRoot=args[++i];continue;}
    if(s=="--bundle"&&i+1<args.Length&&bundle==null){bundle=Path.GetFullPath(args[++i]);continue;}
    throw new Exception("Argument inconnu : "+s);
   }
   #if FIXTURE
   Need(qa!=null,"Private draft: isolated QA token required.");
#endif
   if(qa!=null)noShortcuts=true;
   if(bundle==null)bundle=def;
   Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
   Manifest mf=LoadManifest();
   string profile=CacheRoot(), target=InstallRoot(), arp=ArpBase+(qa==null?"":".QA."+qa);
   if(remove){
    target=RemoveRoot(arp,profile);Directory.SetCurrentDirectory(Path.GetTempPath());
    if(!quiet&&MessageBox.Show("Désinstaller cette version de test ? Les projets et exports personnels sont conservés.",Label,MessageBoxButtons.OKCancel,MessageBoxIcon.Question)!=DialogResult.OK)return 2;
    Uninstall(mf,target,profile,arp);
    if(!quiet)MessageBox.Show("Version candidate désinstallée. Vos projets et exports ont été conservés.",Label);
   }else{
    Need(String.IsNullOrEmpty(ReadRegistered(arp)),"Cette édition est déjà installée. Désinstalle-la avant de choisir un nouvel emplacement.");
    if(explicitRoot!=null){Need(qa!=null,"Utilise le sélecteur d’emplacement dans l’interface.");target=ValidateTarget(explicitRoot,profile);}
    ReadUpdateChoice(profile);
    if(!quiet&&ChooseOptions(mf,ref target,profile)!=DialogResult.OK)return 2;
    target=ValidateTarget(target,profile);CheckPrerequisites();
    Install(mf,target,profile,arp);
    if(!quiet)Notice(T("Installation terminée","Installation complete"),T("Tes projets et tes exports sont intacts.","Your projects and exports are unchanged.")+"\r\n\r\n"+target);
   }
   return 0;
  }catch(OperationCanceledException){return 2;}catch(Exception e){Console.Error.WriteLine(e.Message);if(!quiet)Notice(remove?T("Désinstallation interrompue","Uninstallation stopped"):T("Installation interrompue","Installation stopped"),e.Message);return 1;}finally{CleanDownload();}
 }

 static string Local(){return Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);}
 static string InstallRoot(){
  string path=Path.Combine(Local(),"Programs",Publisher,Folder);
  return qa==null?path:Path.Combine(Local(),"Programs",Publisher,Folder+" QA",qa);
 }
 static string CacheRoot(){
  string p=Path.Combine(Local(),Publisher,Folder);
  return qa==null?p:Path.Combine(Local(),Publisher,Folder+" QA",qa);
 }
 static string GetToken(){return qa==null?"rc190":qa;}
 static Manifest LoadManifest(){
  using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("DL_INSTALL_MANIFEST"))
  using(var r=new StreamReader(s,Encoding.UTF8)){
   var j=new JavaScriptSerializer();j.MaxJsonLength=2*1024*1024;
   var m=j.Deserialize<Manifest>(r.ReadToEnd());
   Need(m!=null&&m.version=="1.9.1"&&m.archives!=null&&m.archives.Count==2,"Installateur invalide.");
   var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   var znames=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   foreach(var a in m.archives){
    Need(a.name!=null&&Regex.IsMatch(a.name,@"^Decal-Labs-1\.9\.1-(App|Catalogue)\.zip$")&&znames.Add(a.name),"Archive interne invalide.");
    Need(a.entries!=null&&a.entries.Count>0&&a.entries.Count<1024,"Liste de fichiers invalide.");
    foreach(var item in a.entries){
     Need(SafeRelative(item.path)&&names.Add(item.path)&&item.size>0&&item.size<1300000000L&&Regex.IsMatch(item.sha256??"","^[0-9a-f]{64}$"),"Fichier d’installation invalide.");
    }
   }
   foreach(string required in new[]{App,"editor.html","guide.html","catalogue/catalogue-index.json","catalogue/base.bin","catalogue/append.bin"})
    Need(names.Contains(required),"Un fichier d’installation est manquant : "+required);
   Need(!names.Contains(Receipt)&&!names.Contains(Remove),"Données d’installation réservées.");
   return m;
  }
 }
 static bool SafeRelative(string p){
  if(String.Equals(p,"UpdaterRuntime/shared/Microsoft.NETCore.App/10.0.16/.version",StringComparison.Ordinal))return true;
  if(p==null||p.Length>150)return false;
  foreach(string n in p.Split('/')) {
   if(!Regex.IsMatch(n,@"^[A-Za-z0-9][A-Za-z0-9._-]*$")||n=="."||n==".."||n.EndsWith(".",StringComparison.Ordinal)
    ||Regex.IsMatch(n,@"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(\.|$)",RegexOptions.IgnoreCase))return false;
  }
  return p.IndexOf('\\')<0;
 }
 static string Inside(string root,string relative) {
  Need(SafeRelative(relative),"Chemin interdit.");
  string r=Path.GetFullPath(root).TrimEnd('\\')+"\\";
  string p=Path.GetFullPath(Path.Combine(r,relative.Replace('/','\\')));
  Need(p.StartsWith(r,StringComparison.OrdinalIgnoreCase),"Chemin sortant du dossier de test.");
  return p;
 }
 static void Need(bool b,string e){if(!b)throw new InvalidOperationException(e);}
 static void NoLinks(string path){
  string p=Path.GetFullPath(path);
  while(p!=null){
   if(File.Exists(p)||Directory.Exists(p))
    Need((File.GetAttributes(p)&FileAttributes.ReparsePoint)==0,"Lien ou jonction non pris en charge : "+p);
   p=Path.GetDirectoryName(p);
  }
 }
 static bool AppEmbedded(Archive a){return a.name.EndsWith("-App.zip",StringComparison.Ordinal)&&Array.IndexOf(Assembly.GetExecutingAssembly().GetManifestResourceNames(),"DL_APP_PAYLOAD")>=0;}
 static bool AllBundles(Manifest m,string d){
  foreach(var x in m.archives)if(!AppEmbedded(x)&&!File.Exists(Path.Combine(d,x.name)))return false;
  return true;
 }
 static string Hex(byte[] b){return BitConverter.ToString(b).Replace("-","").ToLowerInvariant();}
 static string FileSha(string p){using(var i=new FileStream(p,FileMode.Open,FileAccess.Read,FileShare.Read))using(var h=SHA256.Create())return Hex(h.ComputeHash(i));}
 static string UpdateSettingsPath(string profile){return Inside(profile,"Updates/settings.json");}
 static void ReadUpdateChoice(string profile){string p=UpdateSettingsPath(profile);NoLinks(p);existingUpdatePrefs=File.Exists(p);if(!existingUpdatePrefs)return;try{var raw=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(File.ReadAllText(p));autoUpdates=raw.ContainsKey("enabled")&&raw["enabled"] is bool&&(bool)raw["enabled"]&&raw.ContainsKey("auto_check")&&raw["auto_check"] is bool&&(bool)raw["auto_check"];}catch{autoUpdates=false;}}
 static void Install(Manifest m,string target,string profile,string arp){
  Need(AllBundles(m,bundle),"Place l’archive du catalogue à côté du programme d’installation, puis relance.");
  Need(!File.Exists(target)&&(!Directory.Exists(target)||IsDirectoryEmpty(target)),"Le dossier d’installation existe et contient déjà des fichiers. Aucun écrasement.");
  keepRoot=Directory.Exists(target);
  string parent=Path.GetDirectoryName(target);
  NoLinks(parent);NoLinks(profile);
  long total=0;foreach(var a in m.archives)foreach(var x in a.entries)checked{total+=x.size;}
  Need(new DriveInfo(Path.GetPathRoot(parent)).AvailableFreeSpace>total+64*1024*1024L,"Espace libre insuffisant pour installer ce catalogue.");
  Directory.CreateDirectory(parent);
  string stage=Path.Combine(parent,".dl190-stage-"+Guid.NewGuid().ToString("N").Substring(0,12));Directory.CreateDirectory(stage);
  bool committed=false;string createdPrefs=null;
  Form progress=null;ProgressBar gauge=null; Label info=null;long done=0;
  if(!quiet) progress=CreateProgress(T("Installation locale","Local installation"),out info,out gauge);
  try{
   foreach(var a in m.archives){
    string src=Path.Combine(bundle,a.name);bool embedded=AppEmbedded(a);if(!embedded)NoLinks(src);
    using(var z=embedded?new ZipArchive(Assembly.GetExecutingAssembly().GetManifestResourceStream("DL_APP_PAYLOAD"),ZipArchiveMode.Read,false):ZipFile.OpenRead(src)){
     var entries=new Dictionary<string,ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
     foreach(var e in z.Entries){Need(SafeRelative(e.FullName)&&!entries.ContainsKey(e.FullName),"Archive non conforme.");entries.Add(e.FullName,e);}
     Need(entries.Count==a.entries.Count,"Nombre de fichiers inattendu.");
     foreach(var x in a.entries){
      ZipArchiveEntry entry;
      Need(entries.TryGetValue(x.path,out entry)&&entry.Length==x.size,"Fichier incorrect : "+x.path);
      if(info!=null){info.Text=T("Vérification et installation : ","Verification and installation: ")+Path.GetFileName(x.path);Application.DoEvents();}
      string output=Inside(stage,x.path);
      Directory.CreateDirectory(Path.GetDirectoryName(output));
      byte[] buf=new byte[1048576];long written=0;
      using(var read=entry.Open())using(var w=new FileStream(output,FileMode.CreateNew,FileAccess.Write,FileShare.None))using(var h=SHA256.Create()){
       int n;
       while((n=read.Read(buf,0,buf.Length))>0){if(cancelWork)throw new OperationCanceledException();written+=n;Need(written<=x.size,"Le fichier dépasse la taille attendue.");h.TransformBlock(buf,0,n,buf,0);w.Write(buf,0,n);done+=n;if(gauge!=null){int v=(int)(done*100/total);if(v!=gauge.Value){gauge.Value=v;Application.DoEvents();}}}
       h.TransformFinalBlock(new byte[0],0,0);
       Need(written==x.size&&Hex(h.Hash)==x.sha256,"Vérification d’intégrité échouée : "+x.path);
       w.Flush(true);
      }
     }
    }
   }
   File.Copy(own,Inside(stage,Remove),false);
   File.WriteAllText(Path.Combine(stage,Receipt),GetToken()+"\r\n"+FileSha(Inside(stage,Remove))+"\r\n"+ReceiptPathLine(target)+"\r\n",Encoding.ASCII);
   if(keepRoot)File.WriteAllText(Path.Combine(stage,KeepRoot),"existing-empty\r\n",Encoding.ASCII);
   CommitStage(stage,target);committed=true;
   using(var k=Registry.CurrentUser.CreateSubKey(arp)){
    k.SetValue("DisplayName",Label+(qa==null?"":" QA "+qa));k.SetValue("DisplayVersion","1.9.1");
    k.SetValue("Publisher",Publisher);k.SetValue("InstallLocation",target);
    k.SetValue("DisplayIcon",Inside(target,App));
    k.SetValue("UninstallString",Quote(Inside(target,Remove))+" --uninstall"+QaArg());
    k.SetValue("QuietUninstallString",Quote(Inside(target,Remove))+" --uninstall --quiet"+QaArg());
    k.SetValue("NoModify",1);k.SetValue("NoRepair",1);
    k.SetValue("EstimatedSize",(int)Math.Min(int.MaxValue,(total+1023)/1024));
   }
   if(!noShortcuts)MakeShortcut(Environment.GetFolderPath(Environment.SpecialFolder.Programs),target);
   if(desktop&&qa==null)MakeShortcut(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),target);
   string settings=UpdateSettingsPath(profile);NoLinks(settings);
   if(!File.Exists(settings)){Directory.CreateDirectory(Path.GetDirectoryName(settings));string data=autoUpdates?"{\"enabled\":true,\"auto_check\":true,\"last_check_utc\":0}":"{\"enabled\":false,\"auto_check\":false,\"last_check_utc\":0}";
    using(var settingsFile=new FileStream(settings,FileMode.CreateNew,FileAccess.Write,FileShare.None)){createdPrefs=settings;byte[] bytes=Encoding.UTF8.GetBytes(data);settingsFile.Write(bytes,0,bytes.Length);settingsFile.Flush(true);}}
   Console.WriteLine(target);
  }catch{
   if(createdPrefs!=null)try{File.Delete(createdPrefs);EmptyDir(Path.GetDirectoryName(createdPrefs));EmptyDir(profile);}catch{}
   if(!committed){try{DeleteTree(stage,stage);}catch{}}
   else{
    if(qa==null){try{RemoveShortcut(Environment.GetFolderPath(Environment.SpecialFolder.Programs),target);RemoveShortcut(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),target);}catch{}}
    try{UndoCommitted(m,target);}catch{}
    try{Registry.CurrentUser.DeleteSubKeyTree(arp,false);}catch{}
   }
   throw;
  }finally{if(progress!=null){progress.Tag="done";progress.Close();progress.Dispose();}}
 }
 static string QaArg(){return qa==null?"":" --qa "+qa;}
 static string Quote(string s){return "\""+s+"\"";}
 static bool ProcAt(string p){
  string n=Path.GetFileNameWithoutExtension(p);
  foreach(var proc in Process.GetProcessesByName(n))using(proc){
   try{if(proc.MainModule.FileName.Equals(p,StringComparison.OrdinalIgnoreCase))return true;}catch{}
  }
  return false;
 }
 static string Shortcut(string folder){return Path.Combine(folder,"Décal Labs 1.9 RC.lnk");}
 static void MakeShortcut(string folder,string target){
  if(String.IsNullOrEmpty(folder))return;
  string path=Shortcut(folder);NoLinks(folder);
  if(File.Exists(path))return;
  object shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
  object lnk=shell.GetType().InvokeMember("CreateShortcut",BindingFlags.InvokeMethod,null,shell,new object[]{path});
  string launcher=Inside(target,"Decal-Labs-Launcher.exe");Need(File.Exists(launcher),"Le lanceur Décal Labs est absent.");Set(lnk,"TargetPath",launcher);
  Set(lnk,"WorkingDirectory",target);
  Set(lnk,"IconLocation",launcher+",0");
  lnk.GetType().InvokeMember("Save",BindingFlags.InvokeMethod,null,lnk,null);
  Marshal.FinalReleaseComObject(lnk);Marshal.FinalReleaseComObject(shell);
  AddShortcutIdentity(path);
 }
 static void Set(object o,string k,string v){o.GetType().InvokeMember(k,BindingFlags.SetProperty,null,o,new object[]{v});}
 static void RemoveShortcut(string folder,string target){
  if(String.IsNullOrEmpty(folder))return;
  string p=Shortcut(folder);
  if(!File.Exists(p))return;
  NoLinks(p);
  object shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
  object lnk=shell.GetType().InvokeMember("CreateShortcut",BindingFlags.InvokeMethod,null,shell,new object[]{p});
  string found=(string)lnk.GetType().InvokeMember("TargetPath",BindingFlags.GetProperty,null,lnk,null);
  Marshal.FinalReleaseComObject(lnk);Marshal.FinalReleaseComObject(shell);
  if(String.Equals(found,Inside(target,App),StringComparison.OrdinalIgnoreCase)||String.Equals(found,Inside(target,"Decal-Labs-Launcher.exe"),StringComparison.OrdinalIgnoreCase))File.Delete(p);
 }
 static void Uninstall(Manifest m,string root,string profile,string arp){
  NoLinks(root);NoLinks(profile);
  string marker=Path.Combine(root,Receipt);
  Need(File.Exists(marker)&&new FileInfo(marker).Length<=4096,"Aucune installation de test compatible à cet emplacement.");
  string[] rec=File.ReadAllLines(marker);
  CheckReceipt(rec,root);
  string keepMarker=Path.Combine(root,KeepRoot);NoLinks(keepMarker);
  bool preserveRoot=File.Exists(keepMarker);
  if(preserveRoot)Need(new FileInfo(keepMarker).Length==16&&File.ReadAllText(keepMarker,Encoding.ASCII)=="existing-empty\r\n","Marqueur de dossier invalide.");
  Need(!ProcAt(Inside(root,App))&&!ProcAt(Inside(root,"Decal-Labs-Updater.exe"))&&!ProcAt(Inside(root,"Decal-Labs-Launcher.exe"))&&!GenerationRunning(profile),"Ferme Décal Labs 1.9 RC puis relance la désinstallation.");
  var managed=new List<string>();
  foreach(var a in m.archives)foreach(var x in a.entries){string p=Inside(root,x.path);NoLinks(p);managed.Add(p);}
  string uninstaller=Inside(root,Remove);
  NoLinks(uninstaller);
  foreach(string k in new[]{"Runtime","Updates"}){string p=Inside(profile,k);NoLinks(p);}
  if(qa==null){
   RemoveShortcut(Environment.GetFolderPath(Environment.SpecialFolder.Programs),root);
   RemoveShortcut(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),root);
  }
  foreach(var p in managed)if(File.Exists(p))File.Delete(p);
  foreach(string k in new[]{"Runtime","Updates"}){string p=Inside(profile,k);if(Directory.Exists(p))DeleteTree(p,p);}
  foreach(var p in managed){
   string q=Path.GetDirectoryName(p);
   while(!String.Equals(q,root,StringComparison.OrdinalIgnoreCase)){EmptyDir(q);q=Path.GetDirectoryName(q);}
  }
  EmptyDir(profile);
  Registry.CurrentUser.DeleteSubKeyTree(arp,false);
  File.Delete(marker);if(preserveRoot)File.Delete(keepMarker);
  if(File.Exists(uninstaller)&&FileSha(uninstaller)==rec[1]){
   if(String.Equals(own,uninstaller,StringComparison.OrdinalIgnoreCase)){
     string path=uninstaller;
     string disposal=Path.Combine(Path.GetTempPath(),"DecalLabs-190RC-Uninstaller-"+Guid.NewGuid().ToString("N")+".exe");
     try{File.Move(uninstaller,disposal);path=disposal;}catch(IOException){}catch(UnauthorizedAccessException){}
     DeferredRemoveOwn(path,root,rec[1],!preserveRoot);
   }
   else File.Delete(uninstaller);
  }
  if(!preserveRoot)TryEmptyInstallRoot(root);Console.WriteLine("Uninstalled "+root);
 }
 static void UndoCommitted(Manifest m,string destination){
  NoLinks(destination);
  foreach(var a in m.archives)foreach(var x in a.entries){var p=Inside(destination,x.path);if(File.Exists(p))File.Delete(p);EmptyDir(Path.GetDirectoryName(p));}
  File.Delete(Inside(destination,Remove));File.Delete(Path.Combine(destination,Receipt));File.Delete(Path.Combine(destination,KeepRoot));if(!keepRoot)EmptyDir(destination);
 }
 static void TryEmptyInstallRoot(string p){try{EmptyDir(p);}catch(IOException){}catch(UnauthorizedAccessException){}}
 static void EmptyDir(string p){if(Directory.Exists(p)&&Directory.GetFileSystemEntries(p).Length==0)Directory.Delete(p,false);}
 static void DeleteTree(string path,string owned){
  string root=Path.GetFullPath(owned).TrimEnd('\\');
  string x=Path.GetFullPath(path).TrimEnd('\\');
  Need(x.Equals(root,StringComparison.OrdinalIgnoreCase)||x.StartsWith(root+"\\",StringComparison.OrdinalIgnoreCase),"Nettoyage hors périmètre.");
  NoLinks(x);
  foreach(string p in Directory.GetFiles(x)){NoLinks(p);File.Delete(p);}
  foreach(string child in Directory.GetDirectories(x))DeleteTree(child,root);
  Directory.Delete(x,false);
 }
 static string Ps(string x){return "'"+x.Replace("'","''")+"'";}
 static void DeferredRemoveOwn(string self,string root,string hash,bool removeRoot){
  string body="$ErrorActionPreference='Stop'; $p="+Ps(self)+"; $d="+Ps(root)+"; $expected="+Ps(hash)+"; "+
   "$pidOwner="+Process.GetCurrentProcess().Id+"; "+
   "try{ $bytes=[IO.File]::ReadAllBytes($p); $sha=[Security.Cryptography.SHA256]::Create();$actual=([BitConverter]::ToString($sha.ComputeHash($bytes))).Replace('-','').ToLowerInvariant();$sha.Dispose(); "+
   "if($actual -ne $expected){exit 7}; try{$parent=[Diagnostics.Process]::GetProcessById($pidOwner);[void]$parent.WaitForExit(30000);$parent.Dispose()}catch{}; "+
   "for($n=0; $n -lt 60; $n++){try{[IO.File]::Delete($p);if(![IO.File]::Exists($p)){break}}catch{};[Threading.Thread]::Sleep(500)}; "+
   (removeRoot?"if([IO.Directory]::Exists($d) -and [IO.Directory]::GetFileSystemEntries($d).Length -eq 0){[IO.Directory]::Delete($d,$false)}; ":"")+
   "if([IO.File]::Exists($p)){[IO.File]::WriteAllText($p+'.cleanup-error.txt','Windows file still locked')} "+
   "}catch{[IO.File]::WriteAllText($p+'.cleanup-error.txt',$_.Exception.Message); exit 1}";
  string encoded=Convert.ToBase64String(Encoding.Unicode.GetBytes(body));
  var psi=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"WindowsPowerShell","v1.0","powershell.exe"),"-NoProfile -NonInteractive -WindowStyle Hidden -EncodedCommand "+encoded);
  psi.UseShellExecute=false;psi.CreateNoWindow=true;psi.WindowStyle=ProcessWindowStyle.Hidden;psi.WorkingDirectory=Path.GetTempPath();
  Process.Start(psi);
 }
}
