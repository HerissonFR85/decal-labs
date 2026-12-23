using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

static partial class Setup {
 const string KeepRoot=".decal-labs-190-rc-keep-root";
 const string Aumid="LaFabrikPixels.DecalLabs.RC190";
 static string explicitRoot;
 static bool keepRoot;
 static string Norm(string p){string f=Path.GetFullPath(p);return String.Equals(f,Path.GetPathRoot(f),StringComparison.OrdinalIgnoreCase)?f:f.TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);}
 static bool Same(string a,string b){return String.Equals(Norm(a),Norm(b),StringComparison.OrdinalIgnoreCase);}
 static bool Under(string p,string root){return Norm(p).StartsWith(Norm(root)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase);}
 static void CheckPrerequisites(){
  Need(Environment.Is64BitOperatingSystem&&Environment.OSVersion.Version.Major>=10,T("Ce programme nécessite Windows 10 ou 11 en 64 bits.","This app requires Windows 10 or Windows 11 64-bit."));
  using(var k=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full")){
   int n=k==null?0:Convert.ToInt32(k.GetValue("Release",0));
   Need(n>=460798,T("Le composant .NET Framework 4.7 ou ultérieur est requis. Aucun prérequis n’est installé automatiquement.",".NET Framework 4.7 or later is required. No prerequisite is installed automatically."));
  }
 }
 static string ReadRegistered(string arp){using(var k=Registry.CurrentUser.OpenSubKey(arp)){return k==null?null:k.GetValue("InstallLocation") as string;}}
 static bool IsDirectoryEmpty(string p){return Directory.Exists(p)&&!Directory.EnumerateFileSystemEntries(p).Any();}
 static string VerifyLocal(string raw){
  Need(!String.IsNullOrWhiteSpace(raw)&&System.Text.RegularExpressions.Regex.IsMatch(raw,@"^[A-Za-z]:[\\/]")&&raw.Substring(2).IndexOf(':')<0,"Emplacement local absolu requis.");
  string p=Norm(raw), drive=Path.GetPathRoot(p);
  Need(!String.IsNullOrWhiteSpace(drive)&&!Same(p,drive)&&new DriveInfo(drive).DriveType==DriveType.Fixed,"Sélectionne un dossier sur un disque local fixe.");
  // Room for the longest app-local runtime path and .NET Framework's ordinary MAX_PATH APIs.
  Need(p.Length<=124,"Le chemin sélectionné est trop long. Choisis un dossier plus près de la racine.");
  NoLinks(p);
  return p;
 }
 static string ValidateTarget(string raw,string profile){
  string p=VerifyLocal(raw);
  Need(!Same(p,profile)&&!Under(p,profile)&&!Under(profile,p),"Choisis un dossier séparé du cache de Décal Labs.");
  string win=Environment.GetFolderPath(Environment.SpecialFolder.Windows);
  if(!String.IsNullOrEmpty(win))Need(!Same(p,win)&&!Under(p,win),"Impossible d’installer dans le dossier système Windows.");
  for(string q=Path.GetDirectoryName(p);!String.IsNullOrEmpty(q);q=Path.GetDirectoryName(q))
    Need(!File.Exists(Path.Combine(q,Receipt)),"Ne sélectionne pas un sous-dossier d’une autre installation Décal Labs.");
  if(qa!=null&&!Same(p,InstallRoot()))Need(Path.GetFileName(p).IndexOf(qa,StringComparison.OrdinalIgnoreCase)>=0,"Le dossier personnalisé de recette doit contenir son jeton unique.");
  return p;
 }
 static string PickRoot(string selected,string profile){
  string d=VerifyLocal(selected);
  string basename=qa==null?Folder:Folder+" QA "+qa;
  string candidate=IsDirectoryEmpty(d)?d:Path.Combine(d,basename);
  return ValidateTarget(candidate,profile);
 }
 static string RemoveRoot(string arp,string profile){
  string registered=ReadRegistered(arp);
  Need(!String.IsNullOrEmpty(registered),"Aucune installation Décal Labs 1.9 RC inscrite pour ce compte.");
  string target=ValidateTarget(registered,profile);
  var installed=Inside(target,Remove);
  Need(Same(own,installed),"Lance le désinstallateur depuis le dossier installé ou depuis les Paramètres Windows.");
  return target;
 }
 static string ReceiptPathLine(string target){return Convert.ToBase64String(Encoding.UTF8.GetBytes(Norm(target)));}
 static void CheckReceipt(string[] rec,string target){
  Need((rec.Length==3||(rec.Length==2&&Same(target,InstallRoot())))&&rec[0]==GetToken()&&System.Text.RegularExpressions.Regex.IsMatch(rec[1],"^[0-9a-f]{64}$"),"Reçu d’installation invalide.");
  if(rec.Length==3)Need(Same(Encoding.UTF8.GetString(Convert.FromBase64String(rec[2])),target),"Reçu d’installation associé à un autre dossier.");
  Need(File.Exists(Inside(target,Remove))&&FileSha(Inside(target,Remove))==rec[1],"Désinstallateur modifié. Aucun fichier supprimé.");
 }
 static void CommitStage(string stage,string target){
  if(!keepRoot){Directory.Move(stage,target);return;}
  NoLinks(target);
  Need(IsDirectoryEmpty(target),"Le dossier choisi n’est plus vide. Aucun fichier existant n’a été remplacé.");
  Directory.Delete(target,false);
  try{Directory.Move(stage,target);}catch{if(!Directory.Exists(target)&&!File.Exists(target))Directory.CreateDirectory(target);throw;}
 }
 static void AddShortcutIdentity(string link){
  IPropertyStore store;
  Guid iid=typeof(IPropertyStore).GUID;
  Marshal.ThrowExceptionForHR(SHGetPropertyStoreFromParsingName(link,IntPtr.Zero,2,ref iid,out store));
  var key=new PropertyKey{fmtid=new Guid("9f4c2855-9f79-4b39-a8d0-e1d42de1d5f3"),pid=5};
  var v=new PropVariant{vt=31,p=Marshal.StringToCoTaskMemUni(Aumid)};
  try{Marshal.ThrowExceptionForHR(store.SetValue(ref key,ref v));Marshal.ThrowExceptionForHR(store.Commit());}
  finally{PropVariantClear(ref v);Marshal.FinalReleaseComObject(store);}
 }
 [StructLayout(LayoutKind.Sequential)] struct PropertyKey{public Guid fmtid;public uint pid;}
 [StructLayout(LayoutKind.Explicit,Size=24)] struct PropVariant{[FieldOffset(0)]public ushort vt;[FieldOffset(8)]public IntPtr p;}
 [ComImport,Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IPropertyStore{
  [PreserveSig]int GetCount(out uint n);
  [PreserveSig]int GetAt(uint n,out PropertyKey k);
  [PreserveSig]int GetValue(ref PropertyKey k,out PropVariant v);
  [PreserveSig]int SetValue(ref PropertyKey k,ref PropVariant v);
  [PreserveSig]int Commit();
 }
 [DllImport("shell32.dll",CharSet=CharSet.Unicode,PreserveSig=true)]static extern int SHGetPropertyStoreFromParsingName(string path,IntPtr ctx,uint flags,ref Guid iid,out IPropertyStore store);
 [DllImport("ole32.dll",PreserveSig=true)]static extern int PropVariantClear(ref PropVariant pv);
}
