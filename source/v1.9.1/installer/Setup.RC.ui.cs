using System;
using System.IO;
using System.Drawing;
using System.Net;
using System.Reflection;
using System.Globalization;
using System.Security.Cryptography;
using System.Diagnostics;
using System.Windows.Forms;
static partial class Setup {
 static readonly Color Bg=Color.FromArgb(15,16,19), PanelBg=Color.FromArgb(25,27,32), TextColor=Color.FromArgb(246,246,247), Muted=Color.FromArgb(167,171,180), Orange=Color.FromArgb(255,144,64);
 static bool English=!CultureInfo.CurrentUICulture.Name.StartsWith("fr", StringComparison.OrdinalIgnoreCase), cancelWork;
 static string fetched;
 const string RepoUrl="https://github.com/HerissonFR85/decal-labs/releases/download/v1.9.1/Decal-Labs-1.9.1-Catalogue.zip";
 static string T(string fr,string en){return English?en:fr;}
 sealed class Grid:TableLayoutPanel {
  public Grid(){DoubleBuffered=true;BackColor=PanelBg;}
  protected override void OnPaintBackground(PaintEventArgs e){
   base.OnPaintBackground(e);
   int step=ScaleBy(22);
   using(var p=new Pen(Color.FromArgb(39,42,49))){for(int i=0;i<Width;i+=step)e.Graphics.DrawLine(p,i,0,i,Height);for(int j=0;j<Height;j+=step)e.Graphics.DrawLine(p,0,j,Width,j);}
   using(var p=new Pen(Orange,2))e.Graphics.DrawLine(p,0,Height-2,Width,Height-2);
  }
 }
 static int layoutDpi; static Rectangle layoutWorkArea;
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern uint GetDpiForSystem();
 static int SystemDpi(){try{return Math.Max(96,(int)GetDpiForSystem());}catch(EntryPointNotFoundException){using(var g=Graphics.FromHwnd(IntPtr.Zero))return Math.Max(96,(int)Math.Round(g.DpiX));}}
 static int Dpi(){return layoutDpi==0?SystemDpi():layoutDpi;}
 static int ScaleBy(int x){return (int)Math.Round(x*Dpi()/96.0);}
 static Font Face(float points,bool bold=false){return new Font("Segoe UI",points*Dpi()/SystemDpi(),bold?FontStyle.Bold:FontStyle.Regular);}
 static Padding Pad(int l,int t,int r,int b){return new Padding(ScaleBy(l),ScaleBy(t),ScaleBy(r),ScaleBy(b));}
 static TableLayoutPanel Stack(int columns=1){var t=new TableLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=columns,RowCount=0,Margin=Padding.Empty,Padding=Padding.Empty,BackColor=Color.Transparent,GrowStyle=TableLayoutPanelGrowStyle.AddRows};return t;}
 static void Row(TableLayoutPanel t,Control c){int index=t.RowCount++;t.RowStyles.Add(new RowStyle(SizeType.AutoSize));t.Controls.Add(c,0,index);}
 static Label TextBlock(string text,Color color,float size,bool bold,int max){
  return new Label{Text=text,AutoSize=true,MaximumSize=new Size(max,0),ForeColor=color,BackColor=Color.Transparent,Font=Face(size,bold),UseMnemonic=false,Margin=Pad(0,0,0,8),Anchor=AnchorStyles.Left};
 }
 static Button ActionButton(string caption,bool primary=false){
  var b=new Button{Text=caption,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,MinimumSize=new Size(ScaleBy(100),ScaleBy(45)),Padding=Pad(12,5,12,5),FlatStyle=FlatStyle.Flat,Font=Face(10.5f,primary),BackColor=primary?Orange:PanelBg,ForeColor=primary?Color.FromArgb(16,17,19):TextColor,Margin=Pad(0,0,10,8),UseMnemonic=false};
  b.FlatAppearance.BorderColor=primary?Orange:Color.FromArgb(81,85,96);return b;
 }
 static CheckBox Option(string label,bool value){
  var font=Face(11f);int textWidth=TextRenderer.MeasureText(label,font,Size.Empty,TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.TextBoxControl).Width;return new CheckBox{Text=label,Checked=value,AutoSize=true,MinimumSize=new Size(textWidth+ScaleBy(29),ScaleBy(30)),Font=font,ForeColor=TextColor,Enabled=qa==null,Margin=Pad(0,2,0,2),UseMnemonic=false};
 }
 sealed class Frame:IDisposable {
  public Form Form;public Panel Scroll;public TableLayoutPanel Content;public FlowLayoutPanel Actions;public int Width;
  public void Dispose(){Form.Dispose();}
 }
 static Frame MakeFrame(string subtitle,int desiredHeight,bool addLang){
  var screen=layoutWorkArea.IsEmpty?Screen.FromPoint(Cursor.Position).WorkingArea:layoutWorkArea;
  // WinForms autoscaling is disabled here intentionally: one explicit DPI scale for spacing and the
  // client's visible work area; WinForms measures Segoe UI in points using the native DPI.
  int w=Math.Min(ScaleBy(780),Math.Max(ScaleBy(460),screen.Width-ScaleBy(48)));
  int h=Math.Min(ScaleBy(desiredHeight),Math.Max(ScaleBy(240),screen.Height-ScaleBy(65)));
  var f=new Form{Text="Décal Labs 1.9.1 RC",AutoScaleMode=AutoScaleMode.None,StartPosition=FormStartPosition.CenterScreen,FormBorderStyle=FormBorderStyle.Sizable,BackColor=Bg,ForeColor=TextColor,Font=Face(11f),ClientSize=new Size(w,h),MinimizeBox=false,MaximizeBox=true};
  f.MinimumSize=new Size(Math.Min(w,ScaleBy(515))+ScaleBy(16),Math.Min(h,ScaleBy(340))+ScaleBy(39));
  try{f.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);}catch{}
  var outer=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Margin=Padding.Empty,Padding=Padding.Empty,BackColor=Bg};
  outer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));outer.RowStyles.Add(new RowStyle(SizeType.Percent,100));outer.RowStyles.Add(new RowStyle(SizeType.AutoSize));f.Controls.Add(outer);
  var viewport=new Panel{AutoScroll=true,Dock=DockStyle.Fill,BackColor=Bg,Margin=Padding.Empty};
  outer.Controls.Add(viewport,0,0);
  var content=Stack();content.Dock=DockStyle.Top;content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
  content.MinimumSize=new Size(w,0);content.MaximumSize=new Size(w,0);viewport.Controls.Add(content);
  var head=new Grid{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=3,RowCount=1,Padding=Pad(24,16,24,17),Dock=DockStyle.Fill,Margin=Padding.Empty};
  head.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));head.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));head.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));head.RowStyles.Add(new RowStyle(SizeType.AutoSize));
  var logo=new PictureBox{Width=ScaleBy(70),Height=ScaleBy(70),BackColor=Color.Transparent,SizeMode=PictureBoxSizeMode.Zoom,Margin=Pad(0,0,18,0),Anchor=AnchorStyles.Left};
  using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("DL_BRAND_PNG"))if(s!=null)using(var a=Image.FromStream(s))logo.Image=new Bitmap(a);
  logo.Disposed+=delegate{if(logo.Image!=null)logo.Image.Dispose();};head.Controls.Add(logo,0,0);
  var words=Stack();words.Dock=DockStyle.Fill;words.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
  var word=TextBlock("DÉCAL LABS",TextColor,25,true,0);word.Margin=Pad(0,0,0,2);Row(words,word);Row(words,TextBlock(subtitle,Orange,10.5f,true,Math.Max(ScaleBy(180),w-ScaleBy(240))));head.Controls.Add(words,1,0);
  if(addLang){var lang=ActionButton(English?"FR · Français":"EN · English");lang.Margin=Pad(8,0,0,0);lang.AccessibleName=English?"Afficher en français":"Switch to English";lang.Anchor=AnchorStyles.Right;
   lang.Click+=delegate{English=!English;f.DialogResult=DialogResult.Retry;};head.Controls.Add(lang,2,0);}
  Row(content,head);
  var body=Stack();body.Dock=DockStyle.Fill;body.Padding=Pad(26,21,26,10);body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));Row(content,body);
  var actions=new FlowLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Dock=DockStyle.Fill,WrapContents=true,FlowDirection=FlowDirection.LeftToRight,Padding=Pad(26,12,16,10),Margin=Padding.Empty,BackColor=PanelBg};
  outer.Controls.Add(actions,0,1);
  // Preserve the vertical scroll path on short displays. Reflow text and the document width when
  // the user resizes the window, while the independent action bar stays reachable at the bottom.
  // ClientSize is already net of the native scroll bar; never reserve it twice.
  bool reflowing=false;
  Action reflow=delegate{
   if(reflowing||viewport.ClientSize.Width<=0)return;
   reflowing=true;
   try{
    // AutoScroll may change ClientSize while layout is in progress. Re-read it
    // after each pass; stop as soon as the measured client width is stable.
    for(int pass=0;pass<4;pass++){
     int usable=viewport.ClientSize.Width;
     if(usable<=0)break;
     if(content.MinimumSize.Width!=usable||content.MaximumSize.Width!=usable||content.Width!=usable){
      content.SuspendLayout();content.MaximumSize=Size.Empty;content.MinimumSize=new Size(usable,0);content.MaximumSize=new Size(usable,0);content.Width=usable;
      foreach(Control c in body.Controls)if(c is Label)c.MaximumSize=new Size(Math.Max(1,usable-body.Padding.Horizontal-c.Margin.Horizontal),0);
      content.ResumeLayout(true);
      viewport.PerformLayout();
     }
     if(viewport.ClientSize.Width==usable)break;
    }
   }finally{reflowing=false;}
  };
  viewport.SizeChanged+=delegate{reflow();};
  viewport.ClientSizeChanged+=delegate{reflow();};
  body.ControlAdded+=delegate(object sender,ControlEventArgs e){if(e.Control is Label)e.Control.MaximumSize=new Size(Math.Max(1,viewport.ClientSize.Width-body.Padding.Horizontal-e.Control.Margin.Horizontal),0);reflow();};
  reflow();
  return new Frame{Form=f,Scroll=viewport,Content=body,Actions=actions,Width=Math.Max(ScaleBy(300),w-ScaleBy(84))};
 }
 static Frame OptionsFrame(bool located,string target,out CheckBox start,out CheckBox desk,out Button browse,out Button install,out Button chooseTarget){
  var v=MakeFrame("INSTALLATION  /  1.9.1 RC",545,true);var f=v.Form;var body=v.Content;
  Row(body,TextBlock(T("Installer pour ce compte Windows","Install for this Windows account"),TextColor,16,true,v.Width));
  Row(body,TextBlock(T("Sans administrateur. Les projets et exports existants restent en place.","No administrator access required. Existing projects and exports stay in place."),Muted,11,false,v.Width));
  var pathLabel=TextBlock(T("Dossier d’installation","Installation folder"),Muted,10.5f,true,v.Width);pathLabel.Margin=Pad(0,6,0,5);Row(body,pathLabel);
  var destination=new TextBox{ReadOnly=true,Multiline=true,WordWrap=true,ScrollBars=ScrollBars.Vertical,Text=target,BackColor=PanelBg,ForeColor=TextColor,BorderStyle=BorderStyle.FixedSingle,Font=Face(10.5f),MinimumSize=new Size(0,ScaleBy(64)),Height=ScaleBy(64),Dock=DockStyle.Fill,Margin=Pad(0,0,0,10),AccessibleName=pathLabel.Text};Row(body,destination);
  chooseTarget=ActionButton(T("Choisir l’emplacement…","Choose installation location…"));
  chooseTarget.AccessibleName=T("Choisir le dossier où installer Décal Labs","Choose where to install Décal Labs");
  Row(body,chooseTarget);
  Row(body,TextBlock(T("Dossier vide : utilisé directement. Sinon, Décal Labs crée son propre sous-dossier.","An empty folder is used directly. Otherwise, Décal Labs creates its own subfolder."),Muted,9.5f,false,v.Width));
  start=Option(T("Raccourci dans Démarrer","Start menu shortcut"),!noShortcuts);Row(body,start);
  desk=Option(T("Raccourci sur le Bureau","Desktop shortcut"),desktop);Row(body,desk);
  var status=TextBlock(located?T("Catalogue local détecté. Aucun téléchargement nécessaire.","Local catalogue found. No download is needed."):T("Catalogue manquant. Choisis l’archive locale ou GitHub (environ 1 Go).","Catalogue not found. Choose the local archive or GitHub (about 1 GB)."),located?Orange:Muted,10.5f,true,v.Width);status.Margin=Pad(0,10,0,0);Row(body,status);
  var cancel=ActionButton(T("Annuler","Cancel"));cancel.DialogResult=DialogResult.Cancel;v.Actions.Controls.Add(cancel);f.CancelButton=cancel;
  browse=ActionButton(T("Choisir le dossier du catalogue…","Choose catalogue folder…"));v.Actions.Controls.Add(browse);
  install=ActionButton(located?T("Installer","Install"):T("Télécharger depuis GitHub","Download from GitHub"),true);v.Actions.Controls.Add(install);f.AcceptButton=install;
  return v;
 }
 static DialogResult ChooseOptions(Manifest m,ref string target,string profile){
  for(;;){
   bool located=AllBundles(m,bundle), browsed=false, network=false, newLocation=false;CheckBox start,desk;Button file,install,targetButton;
   using(var v=OptionsFrame(located,target,out start,out desk,out file,out install,out targetButton)){
    var f=v.Form;
    targetButton.Click+=delegate{newLocation=true;f.DialogResult=DialogResult.Retry;};
    file.Click+=delegate{browsed=true;f.DialogResult=DialogResult.Retry;};
    install.Click+=delegate{network=!located;f.DialogResult=DialogResult.OK;};
    var result=f.ShowDialog();noShortcuts=qa!=null||!start.Checked;desktop=qa==null&&desk.Checked;
    if(result==DialogResult.Retry){
     if(newLocation)using(var fd=new FolderBrowserDialog{Description=T("Choisis un dossier vide pour Décal Labs, ou un dossier parent où créer son sous-dossier.","Choose an empty directory for Décal Labs, or a parent folder for a new subfolder."),SelectedPath=Directory.Exists(target)?target:Path.GetDirectoryName(target),ShowNewFolderButton=true}){
      if(fd.ShowDialog(f)==DialogResult.OK){try{target=PickRoot(fd.SelectedPath,profile);}catch(Exception ex){Notice(T("Emplacement non utilisable","Location unavailable"),ex.Message);}}
     }
     if(browsed)using(var fd=new FolderBrowserDialog{Description=T("Sélectionne le dossier contenant le ZIP officiel du catalogue.","Select the folder containing the official catalogue ZIP."),SelectedPath=bundle})if(fd.ShowDialog(f)==DialogResult.OK)bundle=fd.SelectedPath;
     continue;
    }
    if(result!=DialogResult.OK)return result;
   }
   if(!network)return DialogResult.OK;
   if(qa!=null)throw new IOException(T("La recette QA ne télécharge rien.","QA mode does not download anything."));
   if(!ConfirmDownload())continue;
   FetchCatalogue(m,target);return DialogResult.OK;
  }
 }
 static Frame DownloadFrame(){
  var v=MakeFrame(T("CATALOGUE OFFICIEL","OFFICIAL CATALOGUE"),340,false);
  Row(v.Content,TextBlock(T("Autoriser un téléchargement d’environ 1 Go depuis GitHub ?\nL’archive est vérifiée avant installation.","Allow a download of about 1 GB from GitHub?\nThe archive is verified before installation."),TextColor,12,false,v.Width));
  var no=ActionButton(T("Retour","Back"));no.DialogResult=DialogResult.Cancel;v.Actions.Controls.Add(no);v.Form.CancelButton=no;v.Form.AcceptButton=no;
  var yes=ActionButton(T("Télécharger","Download"),true);yes.DialogResult=DialogResult.OK;v.Actions.Controls.Add(yes);return v;
 }
 static bool ConfirmDownload(){using(var v=DownloadFrame())return v.Form.ShowDialog()==DialogResult.OK;}
 static Frame ProgressFrame(string title,out Label info,out ProgressBar gauge){
  cancelWork=false;var v=MakeFrame(title.ToUpperInvariant(),345,false);var f=v.Form;
  info=TextBlock(T("Préparation…","Preparing…"),TextColor,11,false,v.Width);Row(v.Content,info);
  gauge=new ProgressBar{MinimumSize=new Size(0,ScaleBy(15)),Height=ScaleBy(15),Dock=DockStyle.Fill,Maximum=100,Style=ProgressBarStyle.Continuous,AccessibleName=T("Progression","Progress"),Margin=Pad(0,8,0,8)};Row(v.Content,gauge);
  var cancel=ActionButton(T("Annuler","Cancel"));v.Actions.Controls.Add(cancel);cancel.Click+=delegate{cancelWork=true;cancel.Enabled=false;};
  f.FormClosing+=delegate(object sender,FormClosingEventArgs e){if(!String.Equals(f.Tag as string,"done")){e.Cancel=true;cancelWork=true;cancel.Enabled=false;}};
  f.CancelButton=cancel;return v;
 }
 static Form CreateProgress(string title,out Label info,out ProgressBar gauge){var v=ProgressFrame(title,out info,out gauge);v.Form.Show();Application.DoEvents();return v.Form;}
 static Frame NoticeFrame(string title,string body){var v=MakeFrame(title.ToUpperInvariant(),385,false);Row(v.Content,TextBlock(body,TextColor,11,false,v.Width));var ok=ActionButton(T("Fermer","Close"),true);ok.DialogResult=DialogResult.OK;v.Actions.Controls.Add(ok);v.Form.AcceptButton=ok;v.Form.CancelButton=ok;return v;}
 static void Notice(string title,string body){using(var v=NoticeFrame(title,body))v.Form.ShowDialog();}

 static bool AllowedUri(Uri u){return u!=null&&u.IsAbsoluteUri&&u.Scheme=="https"&&u.IsDefaultPort&&u.UserInfo.Length==0&&(u.Host=="release-assets.githubusercontent.com" || u.Host=="objects.githubusercontent.com" || u.AbsoluteUri==RepoUrl);}
 static void FetchCatalogue(Manifest m,string target){
#if FIXTURE
  throw new IOException("Fixture: downloads disabled");
#else
  var a=m.archives.Find(x=>x.name=="Decal-Labs-1.9.1-Catalogue.zip");
  if(a==null||a.size<=0||a.size>=1300000000||!System.Text.RegularExpressions.Regex.IsMatch(a.sha256??"","^[0-9a-f]{64}$"))throw new IOException("Catalogue manifest invalid");
  long installed=0;foreach(var ar in m.archives)foreach(var entry in ar.entries)checked{installed+=entry.size;}
  string d=Path.Combine(Path.GetTempPath(),"DecalLabs-190RC-Download-"+Guid.NewGuid().ToString("N"));
  NoLinks(Path.GetTempPath());string stageRoot=Path.GetPathRoot(d), targetRoot=Path.GetPathRoot(target);
  long reserve=64*1024*1024;if(new DriveInfo(stageRoot).AvailableFreeSpace<a.size+reserve+(stageRoot.Equals(targetRoot,StringComparison.OrdinalIgnoreCase)?installed:0)||new DriveInfo(targetRoot).AvailableFreeSpace<installed+reserve)throw new IOException(T("Espace disque insuffisant.","Not enough free disk space."));
  Directory.CreateDirectory(d);fetched=Path.Combine(d,a.name);Label info;ProgressBar gauge;
  using(var f=CreateProgress(T("Téléchargement vérifié","Verified download"),out info,out gauge)){
   try{
    DownloadArchive(a,fetched,delegate(long done,long total){gauge.Value=(int)(done*100/total);info.Text=T("Téléchargement et vérification : ","Download and verification: ")+(done/1048576)+" / "+(total/1048576)+" Mio";Application.DoEvents();},delegate{Application.DoEvents();return cancelWork;});
    bundle=d;
   }finally{f.Tag="done";f.Close();}
  }
#endif
 }
 // Exact downloader shared by the installer and private verification. No URL parameter.
 static string DownloadFailure(WebException ex){
  var http=ex.Response as HttpWebResponse;int status=http==null?0:(int)http.StatusCode;if(http!=null)http.Dispose();
  if(ex.Status==WebExceptionStatus.SecureChannelFailure||ex.Status==WebExceptionStatus.TrustFailure)return T("Connexion HTTPS sécurisée impossible (TLS ou certificat). Vérifie Windows, l'heure et la connexion.","Secure HTTPS connection failed (TLS or certificate). Check Windows, date/time and connection.");
  if(ex.Status==WebExceptionStatus.Timeout)return T("Le serveur GitHub met trop de temps à répondre. Réessaie.","GitHub is taking too long to respond. Try again.");
  if(ex.Status==WebExceptionStatus.NameResolutionFailure||ex.Status==WebExceptionStatus.ProxyNameResolutionFailure||ex.Status==WebExceptionStatus.ConnectFailure)return T("Impossible de joindre GitHub. Vérifie la connexion Internet.","Cannot reach GitHub. Check the Internet connection.");
  if(status==404)return T("Le catalogue officiel est introuvable sur GitHub (HTTP 404). Utilise l’archive locale officielle.","Official catalogue not found on GitHub (HTTP 404). Use the official local archive.");
  if(status>0)return T("GitHub refuse temporairement l’accès au catalogue (HTTP ","GitHub could not deliver the catalogue (HTTP ")+status+T("). Réessaie ou utilise l’archive locale officielle.","). Retry or use the official local archive.");
  return T("La connexion au téléchargement GitHub a échoué. Réessaie.","The GitHub download connection failed. Try again.");
 }
 static void DownloadArchive(Archive a,string destination,Action<long,long> progress,Func<bool> cancelled){
  if(a==null||a.name!="Decal-Labs-1.9.1-Catalogue.zip"||a.size<=0||a.size>=1300000000||!System.Text.RegularExpressions.Regex.IsMatch(a.sha256??"","^[0-9a-f]{64}$"))throw new IOException("Catalogue manifest invalid");
  NoLinks(destination);
  // .NET Framework's legacy default may be Ssl3|Tls (TLS 1.0); require TLS 1.2 explicitly.
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
  Uri url=new Uri(RepoUrl);int hops=0;HttpWebResponse response;
  for(;;){
   if(cancelled())throw new OperationCanceledException();
   if(!AllowedUri(url)||hops>4)throw new IOException(T("Adresse GitHub inattendue.","Unexpected GitHub address."));
   var req=(HttpWebRequest)WebRequest.Create(url);req.AllowAutoRedirect=false;req.Timeout=15000;req.ReadWriteTimeout=12000;req.UserAgent="DecalLabs-RC-Setup/1.9.1";req.UseDefaultCredentials=false;
   try{response=(HttpWebResponse)req.GetResponse();}catch(WebException ex){throw new IOException(DownloadFailure(ex));}
   int status=(int)response.StatusCode;if(status==200)break;
   string location=response.Headers["Location"];response.Dispose();
   if((status!=301&&status!=302&&status!=303&&status!=307&&status!=308)||String.IsNullOrEmpty(location))throw new IOException(T("Réponse GitHub inattendue.","Unexpected GitHub response."));
   url=new Uri(url,location);hops++;
  }
  using(response)
  using(var input=response.GetResponseStream())
  using(var output=new FileStream(destination,FileMode.CreateNew,FileAccess.Write,FileShare.None))
  using(var hash=SHA256.Create()){
   if(response.ContentLength>=0&&response.ContentLength!=a.size)throw new IOException(T("Taille du catalogue inattendue.","Unexpected catalogue size."));
   var buffer=new byte[1048576];long done=0;int n;
   while((n=input.Read(buffer,0,buffer.Length))>0){if(cancelled())throw new OperationCanceledException();done+=n;if(done>a.size)throw new IOException(T("Archive trop grande.","Archive exceeds expected size."));hash.TransformBlock(buffer,0,n,buffer,0);output.Write(buffer,0,n);progress(done,a.size);}
   hash.TransformFinalBlock(new byte[0],0,0);
   if(done!=a.size||Hex(hash.Hash)!=a.sha256)throw new IOException(T("Vérification SHA-256 échouée.","SHA-256 verification failed."));
   output.Flush(true);
  }
 }
 static void CleanDownload(){if(fetched==null)return;try{if(File.Exists(fetched))File.Delete(fetched);EmptyDir(Path.GetDirectoryName(fetched));}catch{}}
 static bool GenerationRunning(string profile){
  string allowed=Path.GetFullPath(Path.Combine(profile,"Updates")).TrimEnd('\\')+"\\";
  foreach(var proc in Process.GetProcessesByName("Decal-Labs"))using(proc){try{if(Path.GetFullPath(proc.MainModule.FileName).StartsWith(allowed,StringComparison.OrdinalIgnoreCase))return true;}catch{}}
  return false;
 }
}