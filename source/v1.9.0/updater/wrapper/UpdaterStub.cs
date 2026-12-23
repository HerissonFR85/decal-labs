using System;using System.IO;using System.Text;using System.Diagnostics;using System.Linq;using System.Web.Script.Serialization;
internal static class Stub {
 static string Quote(string s){
   var b=new StringBuilder("\"");int slash=0;
   foreach(char c in s){if(c=='\\'){slash++;continue;}if(c=='"'){b.Append('\\',slash*2+1);b.Append('"');slash=0;}else{b.Append('\\',slash);slash=0;b.Append(c);}}
   b.Append('\\',slash*2);b.Append('"');return b.ToString();
 }
 static int Main(string[] args){
  try{
   string root=AppDomain.CurrentDomain.BaseDirectory;string rt=Path.Combine(root,"UpdaterRuntime");string dotnet=Path.Combine(rt,"dotnet.exe");string dll=Path.Combine(root,"Decal-Labs-Updater-Core.dll");
   if(!File.Exists(dotnet)||!File.Exists(dll))throw new IOException("Composant de mise à jour local manquant.");
   var psi=new ProcessStartInfo(dotnet,Quote(dll)+" "+String.Join(" ",args.Select(Quote).ToArray())){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=root};
   psi.EnvironmentVariables["DOTNET_ROOT"]=rt;psi.EnvironmentVariables["DOTNET_MULTILEVEL_LOOKUP"]="0";psi.EnvironmentVariables["DOTNET_CLI_TELEMETRY_OPTOUT"]="1";psi.EnvironmentVariables["DOTNET_SKIP_FIRST_TIME_EXPERIENCE"]="1";psi.EnvironmentVariables["DOTNET_NOLOGO"]="1";psi.EnvironmentVariables.Remove("COREHOST_TRACE");psi.EnvironmentVariables.Remove("COREHOST_TRACEFILE");
   using(var p=new Process()){
    p.StartInfo=psi;var o=new StringBuilder();var e=new StringBuilder();
    p.OutputDataReceived+=(s,a)=>{if(a.Data!=null)lock(o)o.AppendLine(a.Data);};
    p.ErrorDataReceived+=(s,a)=>{if(a.Data!=null)lock(e)e.AppendLine(a.Data);};
    p.Start();p.BeginOutputReadLine();p.BeginErrorReadLine();p.WaitForExit();p.WaitForExit();
    if(o.Length>0)Console.Write(o.ToString());else Console.WriteLine("{\"status\":\"error\",\"message\":\"Le helper n'a retourné aucun résultat.\"}");
    if(e.Length>0)Console.Error.Write(e.ToString());return p.ExitCode;
   }
  }catch(Exception e){Console.WriteLine("{\"status\":\"error\",\"message\":"+new JavaScriptSerializer().Serialize(e.Message)+"}");return 1;}
 }
}
