using System;using System.IO;using System.Diagnostics;using System.Windows.Forms;using System.Text.RegularExpressions;
internal static class Launcher {
 [STAThread] static int Main(string[] a){
  bool qa=a.Length==2&&a[0]=="--qa"&&Regex.IsMatch(a[1],"^[a-f0-9]{16}$");
  try{
   if(a.Length>0&&!qa)throw new ArgumentException("Argument invalide.");
   string root=AppDomain.CurrentDomain.BaseDirectory, path=Path.Combine(root,"Decal-Labs-Updater.exe");
   if(!File.Exists(path))throw new IOException("Composant de mise à jour manquant.");
   var psi=new ProcessStartInfo(path,(qa?"--qa "+a[1]+" ":"")+"launch"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,WorkingDirectory=root};
   using(var p=Process.Start(psi)){string result=p.StandardOutput.ReadToEnd();p.WaitForExit();if(p.ExitCode!=0)throw new IOException("Décal Labs n'a pas démarré. "+result);return 0;}
  }catch(Exception e){if(!qa)MessageBox.Show(e.Message,"Décal Labs",MessageBoxButtons.OK,MessageBoxIcon.Error);return 1;}
 }
}
