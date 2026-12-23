using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Linq;
internal static class Signer {
 [StructLayout(LayoutKind.Sequential)] struct Blob { public int cbData; public IntPtr pbData; }
 [DllImport("Crypt32.dll",CharSet=CharSet.Unicode,SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)] static extern bool CryptProtectData(ref Blob input,string descr,IntPtr entropy,IntPtr reserved,IntPtr prompt,int flags,out Blob output);
 [DllImport("Crypt32.dll",SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)] static extern bool CryptUnprotectData(ref Blob input,IntPtr descr,IntPtr entropy,IntPtr reserved,IntPtr prompt,int flags,out Blob output);
 [DllImport("Kernel32.dll")] static extern IntPtr LocalFree(IntPtr p);
 static string OwnerDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"La Fabrik Pixels","Decal Labs Signing");
 static string Secret => Path.Combine(OwnerDir,"release-signing-key.dpapi");
 static string Public => Path.Combine(OwnerDir,"release-public-key.pem");
 static void Ensure(bool c,string m){if(!c)throw new InvalidDataException(m);}
 static void Safe(string p){for(var x=Path.GetFullPath(p);!string.IsNullOrEmpty(x);){if(File.Exists(x)||Directory.Exists(x))Ensure((File.GetAttributes(x)&FileAttributes.ReparsePoint)==0,"Chemin avec lien ou jonction refusé.");var a=Path.GetDirectoryName(x);if(a==null||a==x)break;x=a;}}
 static byte[] Protect(byte[] bytes,bool encrypt) {
  var input=new Blob{cbData=bytes.Length,pbData=Marshal.AllocHGlobal(bytes.Length)}; Blob output=default;
  try {Marshal.Copy(bytes,0,input.pbData,bytes.Length);
   bool ok=encrypt?CryptProtectData(ref input,"Decal Labs release signing key",IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,1,out output):CryptUnprotectData(ref input,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,1,out output);
   if(!ok)throw new InvalidOperationException("Protection DPAPI utilisateur indisponible.",new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error()));
   var b=new byte[output.cbData];Marshal.Copy(output.pbData,b,0,b.Length);return b;
  }finally{if(input.pbData!=IntPtr.Zero){for(int i=0;i<input.cbData;i++)Marshal.WriteByte(input.pbData,i,0);Marshal.FreeHGlobal(input.pbData);}if(output.pbData!=IntPtr.Zero){if(!encrypt)for(int i=0;i<output.cbData;i++)Marshal.WriteByte(output.pbData,i,0);LocalFree(output.pbData);}}
 }
 static void NewFile(string path,byte[] b){Safe(path);using var f=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None);f.Write(b);f.Flush(true);}
 static ECDsa Load() {
  Safe(Secret);var protectedBytes=File.ReadAllBytes(Secret);var raw=Protect(protectedBytes,false);
  try{var key=ECDsa.Create();key.ImportPkcs8PrivateKey(raw,out int used);Ensure(used==raw.Length&&key.KeySize==256,"Clé P-256 invalide.");return key;}finally{CryptographicOperations.ZeroMemory(raw);}
 }
 static void CreateOrVerify(){
  Safe(OwnerDir);Directory.CreateDirectory(OwnerDir);
  if(!File.Exists(Secret)){
   Ensure(!File.Exists(Public),"Clé publique existe sans clé privée : ne pas recréer.");
   using var k=ECDsa.Create(ECCurve.NamedCurves.nistP256);var raw=k.ExportPkcs8PrivateKey();
   try{var sealedBytes=Protect(raw,true);NewFile(Secret,sealedBytes);}finally{CryptographicOperations.ZeroMemory(raw);}
  }
  using var key=Load();var pub=key.ExportSubjectPublicKeyInfoPem();
  if(!File.Exists(Public))NewFile(Public,Encoding.UTF8.GetBytes(pub));
  else Ensure(File.ReadAllText(Public).Trim()==pub.Trim(),"Clé publique ne correspond pas au secret.");
  byte[] challenge=RandomNumberGenerator.GetBytes(32);var sig=key.SignData(challenge,HashAlgorithmName.SHA256,DSASignatureFormat.Rfc3279DerSequence);
  using var verifier=ECDsa.Create();verifier.ImportFromPem(File.ReadAllText(Public));Ensure(verifier.VerifyData(challenge,sig,HashAlgorithmName.SHA256,DSASignatureFormat.Rfc3279DerSequence),"Auto-vérification de la paire échouée.");
  Console.WriteLine(JsonSerializer.Serialize(new{status="owner-key-ready",public_key_path=Public,public_pin_sha256=Convert.ToHexString(SHA256.HashData(verifier.ExportSubjectPublicKeyInfo())).ToLowerInvariant(),dpapi_scope="CurrentUser",private_key_exported=false}));
 }
 static void Sign(string input,string output){
  // Deliberate local release tool only. No network, no arbitrary auto-signing.
  string stage=Path.Combine(Path.GetTempPath(),"dl190-rc-updater-private");
  input=Path.GetFullPath(input);output=Path.GetFullPath(output);
  string prefix=Path.GetFullPath(stage).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
  Ensure(input.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)&&output.StartsWith(prefix,StringComparison.OrdinalIgnoreCase),"Signer réservé au staging RC dédié.");
  Safe(input);Safe(output);Ensure(!File.Exists(output),"Ne pas écraser un manifeste signé existant.");
  var b=File.ReadAllBytes(input);Ensure(b.Length<=1024*1024,"Manifeste trop gros.");
  using var doc=JsonDocument.Parse(b);var m=doc.RootElement;
  Ensure(m.GetProperty("schema").GetInt32()==1&&m.GetProperty("sequence").GetInt64()>0,"Version de manifeste invalide.");
  Ensure(System.Text.RegularExpressions.Regex.IsMatch(m.GetProperty("release").GetString()??"",@"^v[0-9]+\.[0-9]+\.[0-9]+$"),"Tag invalide.");
  var files=m.GetProperty("files");Ensure(files.ValueKind==JsonValueKind.Array&&files.GetArrayLength()>=8,"Fichiers manquants.");
  using var key=Load();var sig=key.SignData(b,HashAlgorithmName.SHA256,DSASignatureFormat.Rfc3279DerSequence);
  using var verifier=ECDsa.Create();verifier.ImportFromPem(File.ReadAllText(Public));Ensure(verifier.VerifyData(b,sig,HashAlgorithmName.SHA256,DSASignatureFormat.Rfc3279DerSequence),"Clé publique incompatible.");
  NewFile(output,JsonSerializer.SerializeToUtf8Bytes(new{payload=Convert.ToBase64String(b),signature=Convert.ToBase64String(sig)}));
  Console.WriteLine(JsonSerializer.Serialize(new{status="signed-locally",release=m.GetProperty("release").GetString(),sequence=m.GetProperty("sequence").GetInt64(),files=files.GetArrayLength(),envelope_sha256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(output))).ToLowerInvariant()}));
 }
 static int Main(string[] a){try{if(a.Length==1&&a[0]=="create-or-verify"){CreateOrVerify();return 0;}if(a.Length==3&&a[0]=="sign"){Sign(a[1],a[2]);return 0;}throw new InvalidDataException("Commandes: create-or-verify | sign <payload> <envelope>");}catch(Exception e){Console.Error.WriteLine("Échec du signataire local : "+e.Message);return 1;}}
}
