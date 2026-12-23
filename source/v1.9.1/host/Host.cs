using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Globalization;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using D = System.Collections.Generic.Dictionary<string,object>;
[assembly:System.Reflection.AssemblyTitle("Décal Labs 1.9.1")]
[assembly:System.Reflection.AssemblyVersion("1.9.1.0")]
[assembly:System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.7",FrameworkDisplayName=".NET Framework 4.7")]
[assembly:System.Reflection.AssemblyFileVersion("1.9.1.0")]
[assembly:System.Reflection.AssemblyCompany("La Fabrik Pixels")]
[assembly:System.Reflection.AssemblyProduct("Decal Labs 1.9 RC")]

namespace DecalLabsSplit {
 static class J {
  public static JavaScriptSerializer Serializer(){return new JavaScriptSerializer{MaxJsonLength=180*1024*1024,RecursionLimit=100};}
  public static D Obj(params object[] entries){var d=new D();for(int i=0;i<entries.Length;i+=2)d.Add((string)entries[i],entries[i+1]);return d;}
  public static D Dict(object o){var d=o as D;if(d==null)throw new InvalidDataException("Object expected / Objet attendu.");return d;}
  public static object Get(D d,string k){object o;return d.TryGetValue(k,out o)?o:null;}
  public static string Str(object o){var s=o as string;if(s==null)throw new InvalidDataException("Text expected / Texte attendu.");return s;}
  public static string Str(D d,string k,string def=""){return Get(d,k)==null?def:Str(d[k]);}
  public static bool Bool(object o){if(!(o is bool))throw new InvalidDataException("Boolean expected.");return (bool)o;}
  public static double Num(object o){if(o==null||o is bool||o is string)throw new InvalidDataException("Number expected.");double n=Convert.ToDouble(o,CultureInfo.InvariantCulture);if(Double.IsInfinity(n)||Double.IsNaN(n))throw new InvalidDataException("Invalid number.");return n;}
  public static double Num(D d,string k,double def=0){return Get(d,k)==null?def:Num(d[k]);}
  public static int Int(object o){double n=Num(o);if(n<Int32.MinValue||n>Int32.MaxValue||n!=Math.Truncate(n))throw new InvalidDataException("Integer expected.");return (int)n;}
  public static int Int(D d,string k,int def=0){return Get(d,k)==null?def:Int(d[k]);}
  public static long Long(object o){double n=Num(o);if(n<0||n>9007199254740991L||n!=Math.Truncate(n))throw new InvalidDataException("Invalid length.");return (long)n;}
  public static object[] Arr(object o){var a=o as object[];if(a==null)throw new InvalidDataException("Array expected.");return a;}
  public static void Check(bool ok,string message){if(!ok)throw new InvalidDataException(message);}
 }
 sealed class Pack : IDisposable {
  public long Start,Len;public string Sha,Path;public FileStream Stream;
  public void Dispose(){if(Stream!=null)Stream.Dispose();}
 }
 sealed class Span {public Pack Pack;public long Offset;public int Length;public string Mime;}
 sealed class Bank : IDisposable {
  readonly List<Pack> packs=new List<Pack>();readonly Dictionary<string,Span> spans=new Dictionary<string,Span>(StringComparer.Ordinal);
  public string RowsJson, CatalogueVersion, ActiveReleaseNotesJson; public long Size;public int Count {get{return spans.Count;}} public long ReadBytes,ReadCount;
  static readonly HashSet<string> Mimes=new HashSet<string>{"image/png","image/jpeg","image/webp","image/svg+xml","application/gzip"};
  static object ReleaseNotes(object raw,string version){
   var d=raw as D;if(d==null||d.Count!=3||!String.Equals(J.Get(d,"version") as string,version,StringComparison.Ordinal))return null;
   var fr=J.Get(d,"fr") as object[];var en=J.Get(d,"en") as object[];
   if(fr==null||en==null||fr.Length<1||fr.Length>10||en.Length<1||en.Length>10)return null;
   foreach(var list in new[]{fr,en})foreach(var value in list){var s=value as string;if(String.IsNullOrWhiteSpace(s)||s.Length>400||s.Any(Char.IsControl))return null;}
   return J.Obj("version",version,"fr",fr,"en",en);
  }
  static string SafeInlineJson(object value){return J.Serializer().Serialize(value).Replace("<","\\u003c").Replace(">","\\u003e").Replace("&","\\u0026").Replace("\u2028","\\u2028").Replace("\u2029","\\u2029");}
  public Bank(string root){
   try {
    var path=System.IO.Path.Combine(root,"catalogue","catalogue-index.json");
    J.Check(File.Exists(path)&&new FileInfo(path).Length<16*1024*1024,"Catalogue-index absent ou trop volumineux.");
    var meta=J.Dict(J.Serializer().DeserializeObject(File.ReadAllText(path,Encoding.UTF8)));
    J.Check(J.Int(meta,"schema")==1,"Catalogue incompatible.");CatalogueVersion=J.Str(meta,"catalogueVersion");J.Check(Regex.IsMatch(CatalogueVersion,"^[A-Za-z0-9][A-Za-z0-9._-]{0,59}$"),"Invalid catalogue version.");
    Size=J.Long(meta["bankSize"]);J.Check(Size>0&&Size<64L*1024*1024*1024,"Invalid bank size.");
    long pos=0;var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    foreach(var raw in J.Arr(meta["packs"])){
     var d=J.Dict(raw);string name=J.Str(d,"file"),sha=J.Str(d,"sha256");long len=J.Long(d["length"]),start=J.Long(d["start"]);
     J.Check(Regex.IsMatch(name,@"^[a-zA-Z0-9_-][a-zA-Z0-9._-]{0,100}\.bin$")&&seen.Add(name)&&Regex.IsMatch(sha,"^[a-f0-9]{64}$")&&start==pos&&len>0&&len<=2L*1024*1024*1024,"Invalid catalogue pack.");
     string p=System.IO.Path.Combine(root,"catalogue",name);J.Check(File.Exists(p)&&new FileInfo(p).Length==len&&(File.GetAttributes(p)&FileAttributes.ReparsePoint)==0,"Pack catalogue manquant ou incomplet : "+name);
     var x=new Pack{Start=start,Len=len,Sha=sha,Path=p,Stream=new FileStream(p,FileMode.Open,FileAccess.Read,FileShare.Read,4096,FileOptions.RandomAccess)};
     packs.Add(x);pos=checked(pos+len);
    }
    J.Check(pos==Size&&packs.Count>0&&packs.Count<=512,"Invalid catalogue size.");
    var allow=J.Dict(meta["allow"]);J.Check(allow.Count>0&&allow.Count<100000,"Invalid catalogue spans.");
    foreach(var kv in allow){
     var m=Regex.Match(kv.Key,@"^(0|[1-9]\d*)/([1-9]\d*)$");long off,len;string mime=J.Str(kv.Value);
     J.Check(m.Success&&Int64.TryParse(m.Groups[1].Value,out off)&&Int64.TryParse(m.Groups[2].Value,out len),"Invalid media key.");
     off=Int64.Parse(m.Groups[1].Value);len=Int64.Parse(m.Groups[2].Value);
     J.Check(Mimes.Contains(mime)&&len>0&&len<=32*1024*1024&&off<=Size-len,"Invalid media range.");
     var pack=packs.FirstOrDefault(x=>off>=x.Start&&off-x.Start<=x.Len-len);
     J.Check(pack!=null,"Span crosses catalogue packs.");
     spans.Add(kv.Key,new Span{Pack=pack,Offset=off-pack.Start,Length=(int)len,Mime=mime}); }
    var rows=J.Arr(meta["rows"]);J.Check(rows.Length>0&&rows.Length<=40000,"Invalid catalogue metadata.");
    var ids=new HashSet<string>(StringComparer.Ordinal);
    foreach(var item in rows){
     var row=J.Arr(item);J.Check(row.Length>=16&&row.Length<=32,"Invalid catalogue row.");string id=J.Str(row[0]);J.Check(id.Length>0&&id.Length<=180&&!id.Any(Char.IsControl)&&ids.Add(id),"Duplicate or invalid catalogue ID.");
     J.Check(J.Long(row[6])>0&&J.Long(row[7])>0,"Invalid image dimensions.");
     foreach(int i in new[]{9,11}){long off=J.Long(row[i]),len=J.Long(row[i+1]);Span s;J.Check(spans.TryGetValue(off.ToString(CultureInfo.InvariantCulture)+"/"+len.ToString(CultureInfo.InvariantCulture),out s),"Unregistered catalogue image.");}
    }
    ActiveReleaseNotesJson=SafeInlineJson(J.Obj("appVersion",typeof(Bank).Assembly.GetName().Version.ToString(3),"catalogueVersion",CatalogueVersion,"catalogueNotes",ReleaseNotes(J.Get(meta,"releaseNotes"),CatalogueVersion)));
    RowsJson=J.Serializer().Serialize(rows).Replace("<","\\u003c").Replace(">","\\u003e").Replace("&","\\u0026").Replace("\u2028","\\u2028").Replace("\u2029","\\u2029");
   }catch{Dispose();throw;}
  }
  public bool TryRead(string key,out byte[] bytes,out string mime){
   Span s;if(!spans.TryGetValue(key,out s)){bytes=null;mime=null;return false;}
   bytes=new byte[s.Length];mime=s.Mime;
   lock(s.Pack.Stream){s.Pack.Stream.Position=s.Offset;int n=0;while(n<bytes.Length){int a=s.Pack.Stream.Read(bytes,n,bytes.Length-n);if(a==0)throw new EndOfStreamException("Catalogue truncated.");n+=a;}}
   ReadBytes+=bytes.Length;ReadCount++;return true;
  }
  public bool VerifyAll(){
   using(var sha=SHA256.Create()){foreach(var pack in packs){lock(pack.Stream){pack.Stream.Position=0;var b=sha.ComputeHash(pack.Stream);if(BitConverter.ToString(b).Replace("-","").ToLowerInvariant()!=pack.Sha)return false;}}}
   return true;
  }
  public void Dispose(){foreach(var pack in packs)pack.Dispose();packs.Clear();}
 }
 static class Program {
  [DllImport("shell32.dll",CharSet=CharSet.Unicode)]
  static extern int SetCurrentProcessExplicitAppUserModelID(string appId);
  const string AppUserModelId="LaFabrikPixels.DecalLabs.RC190";
  [STAThread] static int Main(string[] args){
   string root=AppDomain.CurrentDomain.BaseDirectory;
   if(args.Length==1&&args[0]=="--verify-catalogue"){try{using(var bank=new Bank(root)){return bank.VerifyAll()?0:2;}}catch{return 3;}}
   string profile=Environment.GetEnvironmentVariable("DECALLABS_SPLIT_TEST_PROFILE");if(String.IsNullOrEmpty(profile))profile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"La Fabrik Pixels","Decal Labs 1.9 RC","Runtime");
   try{
    profile=Path.GetFullPath(profile);
    // Keep Taskbar grouping and icon consistent with the stable launcher shortcut.
    SetCurrentProcessExplicitAppUserModelID(AppUserModelId);
    Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
    using(var bank=new Bank(root))using(var host=new Window(root,profile,bank)){Application.Run(host);}
    return 0;
   }catch(Exception e){MessageBox.Show("Impossible d’ouvrir Decal Labs 1.9 RC.\r\n"+e.Message,"Décal Labs 1.9.1",MessageBoxButtons.OK,MessageBoxIcon.Error);return 1;}
  }
 }
 sealed class AtelierSplash : Control {
  readonly Bitmap logo;readonly System.Windows.Forms.Timer timer;readonly bool english;readonly Stopwatch clock=Stopwatch.StartNew();int phase;string error;float startFill=0f,targetFill=.08f;long stageAt;
  static readonly Color Bg=Color.FromArgb(21,21,23), Grid=Color.FromArgb(37,34,32), Card=Color.FromArgb(26,26,28), Edge=Color.FromArgb(69,51,43), Accent=Color.FromArgb(255,154,87), White=Color.FromArgb(246,239,231), Muted=Color.FromArgb(188,175,164);
  public AtelierSplash(Icon brand,bool en){english=en;DoubleBuffered=true;ResizeRedraw=true;BackColor=Bg;Dock=DockStyle.Fill;
   using(var stream=typeof(AtelierSplash).Assembly.GetManifestResourceStream("DecalLabs.SplashLogo")){if(stream!=null){using(var image=Image.FromStream(stream))logo=new Bitmap(image);}}
   AccessibleName=en?"Décal Labs loading":"Chargement de Décal Labs";SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true);
   timer=new System.Windows.Forms.Timer{Interval=33};timer.Tick+=(s,e)=>Invalidate();timer.Start();}
  float FillAt(long now){float t=Math.Max(0f,Math.Min(1f,(now-stageAt)/210f));return startFill+(targetFill-startFill)*t;}
  public void Stage(int step){long now=clock.ElapsedMilliseconds;startFill=FillAt(now);phase=step;float[] verified={.08f,.38f,.76f,1f};targetFill=verified[Math.Max(0,Math.Min(3,phase))];stageAt=now;Invalidate();}
  public void Finish(){timer.Stop();phase=3;startFill=targetFill=1f;}
  public void Fail(string detail){error=detail;timer.Stop();Invalidate();}
  protected override void Dispose(bool disposing){if(disposing){timer.Dispose();if(logo!=null)logo.Dispose();}base.Dispose(disposing);}
  static System.Drawing.Drawing2D.GraphicsPath Rounded(RectangleF r,float radius){var path=new System.Drawing.Drawing2D.GraphicsPath();float d=radius*2;path.AddArc(r.X,r.Y,d,d,180,90);path.AddArc(r.Right-d,r.Y,d,d,270,90);path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);path.AddArc(r.X,r.Bottom-d,d,d,90,90);path.CloseFigure();return path;}
  protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);Render(e.Graphics,Math.Max(1f,DeviceDpi/96f),ClientSize,FillAt(clock.ElapsedMilliseconds));}
  void Render(Graphics g,float dpi,Size client,float fill){
   g.Clear(Bg);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
   g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
   g.ScaleTransform(dpi,dpi);float w=client.Width/dpi,h=client.Height/dpi;if(w<=0||h<=0)return;
   using(var pen=new Pen(Grid,.65f)){for(float x=(w%28)/2;x<w;x+=28)g.DrawLine(pen,x,0,x,h);for(float y=(h%28)/2;y<h;y+=28)g.DrawLine(pen,0,y,w,y);}
   float blockScale=Math.Min(1f,Math.Min(w/570f,h/430f));g.TranslateTransform(w/2,h/2);g.ScaleTransform(blockScale,blockScale);
   var panel=new RectangleF(-255,-190,510,380);
   using(var shadow=new SolidBrush(Color.FromArgb(85,0,0,0)))using(var shadowPath=Rounded(new RectangleF(panel.X+2,panel.Y+5,panel.Width,panel.Height),22))g.FillPath(shadow,shadowPath);
   using(var card=new SolidBrush(Card))using(var border=new Pen(Edge,1.4f))using(var outline=Rounded(panel,22)){g.FillPath(card,outline);g.DrawPath(border,outline);}
   // DrawImage respects the DPI transform and exact destination rectangle; DrawIcon could overlap text at 225%.
   if(logo!=null)g.DrawImage(logo,new RectangleF(-50,-145,100,100));
   using(var center=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter})
   using(var small=new Font("Segoe UI",13,FontStyle.Bold,GraphicsUnit.Pixel))
   using(var title=new Font("Segoe UI Semibold",50,FontStyle.Bold,GraphicsUnit.Pixel))
   using(var subtitle=new Font("Segoe UI",18,FontStyle.Regular,GraphicsUnit.Pixel))
   using(var white=new SolidBrush(White))using(var muted=new SolidBrush(Muted))using(var orange=new SolidBrush(Accent))using(var track=new SolidBrush(Color.FromArgb(57,49,44))){
    g.DrawString("LA FABRIK PIXELS",small,orange,new RectangleF(-230,-28,460,24),center);
    g.DrawString("Décal Labs",title,white,new RectangleF(-230,-2,460,68),center);
    string status=english?"Loading the workshop…":"Chargement de l’atelier…";
    if(error!=null){g.DrawString(error,subtitle,muted,new RectangleF(-230,63,460,117),center);return;}
    g.DrawString(status,subtitle,muted,new RectangleF(-230,67,460,38),center);
    var bar=new RectangleF(-150,124,300,8);
    using(var path=Rounded(bar,4)){g.FillPath(track,path);var state=g.Save();g.SetClip(path);g.FillRectangle(orange,bar.X,bar.Y,bar.Width*Math.Max(0f,Math.Min(1f,fill)),bar.Height);g.Restore(state);}
   }
  }
 }

 sealed class Window : Form {
  const string Origin="https://decallabs-split.localhost";
  const string Editor=Origin+"/index.html";
  readonly string root,profile;readonly Bank bank;readonly WebView2 web=new WebView2();readonly NativeDisk disk;readonly UpdateClient updates;CoreWebView2 core;bool busy,updateBusy;readonly AtelierSplash splash;readonly Icon brandIcon;
  public Window(string r,string p,Bank b){
   root=r;profile=p;bank=b;
   AutoScaleDimensions=new SizeF(96F,96F);AutoScaleMode=AutoScaleMode.Dpi;
   Text="Décal Labs · 1.9.1";Width=1280;Height=900;MinimumSize=new Size(780,560);StartPosition=FormStartPosition.CenterScreen;
   using(var ico=typeof(Window).Assembly.GetManifestResourceStream("DecalLabs.AppIcon")){
    if(ico!=null){brandIcon=new Icon(ico);Icon=brandIcon;}
   }
   Load+=(sender,e)=>{
    // At 200–300% DPI a default 1280×900 DIP window can exceed the monitor.
    // Keep the frame inside the destination monitor without changing browser zoom.
    var a=Screen.FromControl(this).WorkingArea;
    var limit=new Size(Math.Max(1,a.Width-16),Math.Max(1,a.Height-16));
    double dpiScale=Math.Max(1.0,DeviceDpi/96.0);
    int w=Math.Min((int)Math.Round(1280*dpiScale),limit.Width);
    int h=Math.Min((int)Math.Round(900*dpiScale),limit.Height);
    MinimumSize=new Size(Math.Min((int)Math.Round(780*dpiScale),limit.Width),Math.Min((int)Math.Round(560*dpiScale),limit.Height));
    SetBounds(a.X+(a.Width-w)/2,a.Y+(a.Height-h)/2,w,h);
   };
   BackColor=Color.FromArgb(21,21,23);web.DefaultBackgroundColor=BackColor;web.Dock=DockStyle.Fill;web.Visible=false;Controls.Add(web);
   splash=new AtelierSplash(brandIcon,CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en");Controls.Add(splash);splash.BringToFront();
   disk=new NativeDisk(this,root,profile);updates=new UpdateClient(root,profile,bank);
   Shown+=async (sender,e)=>await Init();
  }
  async Task Init(){
   try{
    Directory.CreateDirectory(profile);
    var opt=new CoreWebView2EnvironmentOptions("--disable-background-networking --disable-component-update --disable-sync --no-pings --metrics-recording-only --disable-default-apps --disable-domain-reliability --host-resolver-rules=MAP * ~NOTFOUND");
    var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(profile,"WebView2"),opt);
    splash.Stage(1);await web.EnsureCoreWebView2Async(env);core=web.CoreWebView2;splash.Stage(2);
    core.Settings.AreDefaultContextMenusEnabled=false;core.Settings.AreDevToolsEnabled=Environment.GetEnvironmentVariable("DECALLABS_SPLIT_TEST_PROFILE")!=null;
    core.Settings.IsStatusBarEnabled=false;core.Settings.AreHostObjectsAllowed=false;core.Settings.IsWebMessageEnabled=true;
    core.Profile.IsPasswordAutosaveEnabled=false;core.Profile.IsGeneralAutofillEnabled=false;
    core.NavigationStarting+=(s,e)=>{if(e.Uri!=Editor)e.Cancel=true;};
    core.FrameNavigationStarting+=(s,e)=>{e.Cancel=true;};
    core.NewWindowRequested+=(s,e)=>{e.Handled=true;};
    core.PermissionRequested+=(s,e)=>{e.State=CoreWebView2PermissionState.Deny;};
    foreach(var pattern in new[]{"http://*","https://*","file://*"}){
     core.AddWebResourceRequestedFilter(pattern,CoreWebView2WebResourceContext.All,CoreWebView2WebResourceRequestSourceKinds.All);
    }
    core.WebResourceRequested+=Resource;
    core.WebMessageReceived+=Message;
    core.NavigationCompleted+=(s,e)=>{if(!e.IsSuccess){splash.Fail("Impossible d’ouvrir l’éditeur / Cannot open the editor: "+e.WebErrorStatus);return;}splash.Finish();web.Visible=true;web.BringToFront();splash.Visible=false;};
    await core.AddScriptToExecuteOnDocumentCreatedAsync(Bridge);
    core.Navigate(Editor);
   }catch(Exception ex){splash.Fail("Impossible d’ouvrir Décal Labs / Could not open Décal Labs.\r\n"+ex.Message+"\r\nWebView2 est requis / WebView2 is required.");}
  }
  void Resource(object sender,CoreWebView2WebResourceRequestedEventArgs e){
   try{
    Uri uri;byte[] data;string mime;
    if(e.Request.Method!="GET"||!Uri.TryCreate(e.Request.Uri,UriKind.Absolute,out uri)||uri.Scheme!="https"||uri.Host!="decallabs-split.localhost"||!uri.IsDefaultPort||!String.IsNullOrEmpty(uri.UserInfo)||!String.IsNullOrEmpty(uri.Query)){
     e.Response=core.Environment.CreateWebResourceResponse(new MemoryStream(),403,"Forbidden","Cache-Control: no-store");return;
    }
    if(uri.AbsolutePath=="/index.html"){string html=File.ReadAllText(Path.Combine(root,"editor.html"),Encoding.UTF8);const string marker="/*__CATALOGUE_ROWS__*/[]";J.Check(html.IndexOf(marker,StringComparison.Ordinal)>=0&&html.IndexOf(marker,StringComparison.Ordinal)==html.LastIndexOf(marker,StringComparison.Ordinal),"Editor/index mismatch.");const string notesMarker="/*__ACTIVE_RELEASE_NOTES__*/null";J.Check(html.IndexOf(notesMarker,StringComparison.Ordinal)>=0&&html.IndexOf(notesMarker,StringComparison.Ordinal)==html.LastIndexOf(notesMarker,StringComparison.Ordinal),"Editor/notes mismatch.");int ni=html.IndexOf(notesMarker,StringComparison.Ordinal),ri=html.IndexOf(marker,StringComparison.Ordinal);if(ni>ri){html=html.Remove(ni,notesMarker.Length).Insert(ni,bank.ActiveReleaseNotesJson);html=html.Remove(ri,marker.Length).Insert(ri,bank.RowsJson);}else{html=html.Remove(ri,marker.Length).Insert(ri,bank.RowsJson);html=html.Remove(ni,notesMarker.Length).Insert(ni,bank.ActiveReleaseNotesJson);}data=Encoding.UTF8.GetBytes(html);mime="text/html; charset=utf-8";}
    else if(Regex.IsMatch(uri.AbsolutePath,@"^/media/(0|[1-9]\d*)/[1-9]\d*$")&&bank.TryRead(uri.AbsolutePath.Substring(7),out data,out mime)){}
    else{e.Response=core.Environment.CreateWebResourceResponse(new MemoryStream(),404,"Not Found","Cache-Control: no-store");return;}
    e.Response=core.Environment.CreateWebResourceResponse(new MemoryStream(data,false),200,"OK","Content-Type: "+mime+"\r\nX-Content-Type-Options: nosniff\r\nCache-Control: no-store");
   }catch{e.Response=core.Environment.CreateWebResourceResponse(new MemoryStream(),500,"Catalogue error","Cache-Control: no-store");}
  }
  async void Message(object sender,CoreWebView2WebMessageReceivedEventArgs e){
   if(e.Source!=Editor)return;long id=0;
   try{
    string raw=e.TryGetWebMessageAsString();J.Check(raw.Length<130*1024*1024,"Message too large.");
    var d=J.Dict(J.Serializer().DeserializeObject(raw));J.Check(d.Count==3,"Invalid native message.");
    id=J.Long(d["id"]);J.Check(id>0,"Invalid message id.");
    string method=J.Str(d,"method");var args=J.Arr(d["args"]);
    object result;
    if(method=="studioOpenIssue"){
      J.Check(args.Length==1,"Invalid support arguments.");string locale=J.Str(args[0]);J.Check(locale=="fr"||locale=="en","Invalid support language.");
      bool en=locale=="en";string cat=bank.CatalogueVersion??"unknown";
      if(!Regex.IsMatch(cat,@"^[A-Za-z0-9._-]{1,48}$"))cat="unknown";
      string title=en?"Décal Labs 1.9.1 - issue":"Décal Labs 1.9.1 - problème";
      string body=(en?"Application: ":"Logiciel : ")+"1.9.1\n"+(en?"Catalogue: ":"Catalogue : ")+cat+"\n\n"+(en?"Describe the problem and steps to reproduce it. Attach screenshots manually if helpful. Do not include personal data or private files.":"Décris le problème et les étapes pour le reproduire. Ajoute toi-même des captures si utile. N’inclus pas de données personnelles ni de fichiers privés.");
      string url="https://github.com/HerissonFR85/decal-labs/issues/new?title="+Uri.EscapeDataString(title)+"&body="+Uri.EscapeDataString(body);
      if(Environment.GetEnvironmentVariable("DECALLABS_SPLIT_QA_NO_OPEN")!="1")Process.Start(new ProcessStartInfo(url){UseShellExecute=true});
      core.PostWebMessageAsJson(J.Serializer().Serialize(J.Obj("id",id,"ok",true,"value",J.Obj("status","ready","url",url))));return;
    }
    if(method=="studioUpdateCommand"){
      J.Check(args.Length==2,"Invalid update arguments.");string command=J.Str(args[0]);
      if(updateBusy)throw new InvalidOperationException("Update action already running.");
      updateBusy=true;
      try{
      if(command=="restart"||command=="rollback"){
        bool en=await core.ExecuteScriptAsync("document.documentElement.lang === 'en'")=="true";
        string text=command=="restart"?(en?"Save any open project first. Restart Décal Labs now?":"Enregistre tes projets ouverts. Redémarrer Décal Labs maintenant ?"):(en?"Select the previous verified version? Your open project remains in this session until restart.":"Sélectionner la version vérifiée précédente ? Le projet ouvert reste dans cette session jusqu’au redémarrage.");
        if(MessageBox.Show(this,text,"Décal Labs • "+(en?"Updates":"Mises à jour"),MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes){
          core.PostWebMessageAsJson(J.Serializer().Serialize(J.Obj("id",id,"ok",true,"value",J.Obj("status","cancelled"))));return;
        }
      }
      result=await Task.Run(()=>updates.Run(command,args[1]));
      core.PostWebMessageAsJson(J.Serializer().Serialize(J.Obj("id",id,"ok",true,"value",result)));
      if(command=="restart"&&J.Str(J.Dict(result),"status")=="restarting")BeginInvoke(new Action(()=>Close()));
      return;
      }finally{updateBusy=false;}
    }
    if(busy)throw new InvalidOperationException("Native request busy.");
    busy=true;
    try{
     if(method=="studioWriteEAI")result=await Task.Run(()=>disk.Dispatch(method,args));
     else result=disk.Dispatch(method,args);
    }finally{busy=false;}
    core.PostWebMessageAsJson(J.Serializer().Serialize(J.Obj("id",id,"ok",true,"value",result)));
   }catch(Exception ex){if(id>0)try{core.PostWebMessageAsJson(J.Serializer().Serialize(J.Obj("id",id,"ok",false,"value",ex.Message)));}catch{}}
  }
  const string Bridge=@"(()=>{'use strict';if(location.href!=='https://decallabs-split.localhost/index.html')return;
Object.defineProperty(window,'dlMediaBytes',{value:{local:true},writable:false});
const pending=new Map();let seq=0;
chrome.webview.addEventListener('message',e=>{const r=e.data,p=pending.get(r.id);if(!p)return;pending.delete(r.id);if(r.ok)p.resolve(r.value);else p.reject(new Error(String(r.value||'Native request failed')));});
for(const method of ['studioSetLanguage','studioGuideHidden','studioHideGuide','studioOpenGuide','studioOpenGuideSection','studioChooseExport','studioChooseExportPath','studioWriteEAI','studioFinishEAI','studioUpdateCommand','studioOpenIssue','studioGameFolders','studioOpenGameFolder'])Object.defineProperty(window,method,{value:(...args)=>new Promise((resolve,reject)=>{const id=++seq;pending.set(id,{resolve,reject});try{chrome.webview.postMessage(JSON.stringify({id,method,args}));}catch(e){pending.delete(id);reject(e)}}),writable:false});
})();";
  protected override void Dispose(bool disposing){if(disposing)web.Dispose();base.Dispose(disposing);if(disposing&&brandIcon!=null)brandIcon.Dispose();}
 }
 // Native EAI exports preserve existing frontend protocol. No network or arbitrary shell commands.
 sealed class NativeDisk {
  readonly Form owner;readonly string root,profile;bool en;string lastRoot,format,category,dest,lastAsset;int count;
  static readonly string[] Modern={"Alphabet","Beach","Flag","Graffiti","Ground","Industry","Leaf","Misc","Numbers","Parking","Puddles","Stains","Trash","WallDecor"};
  static readonly string[] Surfaces={"Brick","Concrete","Grass","Ground","Misc","Pavement","Rock","Sand","Tiles","Water","Wood"};
  static readonly string[] NetLanes={"Beach","Fence","Misc","RoadMarking","Roadway","Water"};
  public NativeDisk(Form f,string r,string p){owner=f;root=r;profile=p;}
  string Marker{get{return Path.Combine(profile,"hide-first-run-guide");}}
  string LocalDirectory(string raw){
   var s=raw.Trim().Trim('"');
   foreach(var token in new[]{"%USERPROFILE%","%LOCALAPPDATA%"})if(s.StartsWith(token,StringComparison.OrdinalIgnoreCase)&&(s.Length==token.Length||s[token.Length]=='\\'||s[token.Length]=='/')){s=Environment.GetEnvironmentVariable(token.Trim('%'))+s.Substring(token.Length);break;}
   J.Check(Regex.IsMatch(s,@"^[A-Za-z]:[\\/]" )&&!s.Substring(2).Contains(":"),"Choisis un dossier local absolu.");
   string full=Path.GetFullPath(s);J.Check(Directory.Exists(full),"Choisis un dossier existant.");
   for(var d=new DirectoryInfo(full);d!=null;d=d.Parent)J.Check((d.Attributes&FileAttributes.ReparsePoint)==0,"Dossier de destination redirigé.");
   return full.TrimEnd('\\')+(full.Length==3?"\\":"");
  }
  string Child(string parent,string name){string p=Path.Combine(parent,name);if(!Directory.Exists(p))Directory.CreateDirectory(p);return LocalDirectory(p);}
  static bool Eq(string a,string b){return String.Equals(a,b,StringComparison.OrdinalIgnoreCase);}
  string Kind(string f){if(f=="modern")return "Decals";if(f=="surface")return "Surfaces";if(f=="netlane")return "NetLanes";throw new InvalidDataException("Format EAI inconnu.");}
  string ValidateCategory(string f,string c){if(f=="png"){J.Check(String.IsNullOrEmpty(c),"Invalid PNG export category.");return "";}if(f=="modern"&&(c=="RoadAssets"||c=="RoadMarkings"))c="Ground";J.Check((f=="modern"?Modern:f=="surface"?Surfaces:f=="netlane"?NetLanes:new string[0]).Contains(c),"Catégorie EAI inconnue.");return c;}
  // The game-data root is fixed by the local account. Only this known root may
  // have redirected ancestors (e.g. a user-created LocalLow junction to D:).
  // Its descendants must stay inside the resolved tree without any reparse point.
  static readonly Dictionary<string,string> GameFolders=new Dictionary<string,string>(StringComparer.Ordinal){
   {"game-data",""},{"eai",@"ModsData\ExtraAssetsImporter"},{"decals",@"ModsData\ExtraAssetsImporter\Decals"},
   {"surfaces",@"ModsData\ExtraAssetsImporter\Surfaces"},{"netlanes",@"ModsData\ExtraAssetsImporter\NetLanes"},
   {"we",@"ModsData\.Klyte45Mods\WriteEverywhere"},{"we-atlases",@"ModsData\.Klyte45Mods\WriteEverywhere\imageAtlases"}
  };
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true,EntryPoint="CreateFileW")]
  static extern Microsoft.Win32.SafeHandles.SafeFileHandle GameDirectoryHandle(string name,uint access,uint share,IntPtr security,uint disposition,uint flags,IntPtr template);
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true,EntryPoint="GetFinalPathNameByHandleW")]
  static extern uint GameFinalPath(Microsoft.Win32.SafeHandles.SafeFileHandle h,StringBuilder name,uint size,uint flags);
  static bool WithinGamePath(string child,string parent,bool allowEqual=false){
   return (allowEqual&&Eq(child,parent))||child.StartsWith(parent.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase);
  }
  string GameError(string fr,string english){return en?english:fr;}
  string FixedAbsolute(string raw){
   J.Check(!String.IsNullOrEmpty(raw)&&Regex.IsMatch(raw,@"^[A-Za-z]:\\")&&!raw.Substring(2).Contains(":")&&!raw.Contains("/"),
    GameError("Chemin local du jeu invalide.","Invalid local game path."));
   string full=Path.GetFullPath(raw);
   J.Check(full.Length>3&&new DriveInfo(Path.GetPathRoot(full)).DriveType==DriveType.Fixed,
    GameError("Le dossier du jeu doit se trouver sur un lecteur local fixe.","Game folder must be on a fixed local drive."));
   return full.TrimEnd('\\');
  }
  string CanonicalGameDirectory(string raw){
   string full=FixedAbsolute(raw);
   J.Check(Directory.Exists(full),GameError("Dossier du jeu introuvable.","Game folder not found."));
   using(var handle=GameDirectoryHandle(full,0,7,IntPtr.Zero,3,0x02000000,IntPtr.Zero)){
    J.Check(!handle.IsInvalid,GameError("Impossible de vérifier le dossier du jeu.","Could not verify the game folder."));
    var buffer=new StringBuilder(32768);uint n=GameFinalPath(handle,buffer,(uint)buffer.Capacity,0);
    J.Check(n>0&&n<buffer.Capacity,GameError("Impossible de résoudre le dossier du jeu.","Could not resolve the game folder."));
    string final=buffer.ToString();
    // Never strip other device prefixes or UNC paths.
    J.Check(Regex.IsMatch(final,@"^\\\\\?\\[A-Za-z]:\\"),GameError("Redirection du jeu non locale.","Game folder redirect is not local."));
    return LocalDirectory(FixedAbsolute(final.Substring(4)));
   }
  }
  bool IsGameQa(){return Environment.GetEnvironmentVariable("DECALLABS_SPLIT_QA_NO_OPEN")=="1"&&!String.IsNullOrEmpty(Environment.GetEnvironmentVariable("DECALLABS_SPLIT_TEST_PROFILE"));}
  string GameDataRoot(){
   string overrideRoot=Environment.GetEnvironmentVariable("DECALLABS_SPLIT_QA_GAME_ROOT");
   if(!String.IsNullOrEmpty(overrideRoot)){
    string testProfile=Environment.GetEnvironmentVariable("DECALLABS_SPLIT_TEST_PROFILE")??"";
    string token=Environment.GetEnvironmentVariable("DECALLABS_UPDATER_QA_TOKEN")??"";
    J.Check(IsGameQa()&&Regex.IsMatch(token,@"^[a-f0-9]{16}$"),"Invalid isolated game QA configuration.");
    var fixtureParent=Directory.GetParent(FixedAbsolute(testProfile));
    J.Check(fixtureParent!=null&&Eq(FixedAbsolute(testProfile),FixedAbsolute(profile))&&Regex.IsMatch(fixtureParent.Name,@"^native-qa-[a-f0-9]{10}$"),"Invalid isolated game QA profile.");
    string qa=LocalDirectory(FixedAbsolute(fixtureParent.FullName));
    string fixture=FixedAbsolute(overrideRoot);
    J.Check(WithinGamePath(fixture,qa)&&!WithinGamePath(fixture,FixedAbsolute(profile),true),"Game QA fixture escapes isolated profile parent.");
    string resolved=CanonicalGameDirectory(fixture);
    J.Check(WithinGamePath(resolved,qa)&&!WithinGamePath(resolved,FixedAbsolute(profile),true),"Game QA target escapes isolated profile parent.");
    return resolved;
   }
   return CanonicalGameDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"AppData","LocalLow","Colossal Order","Cities Skylines II"));
  }
  // Existing chooser hint: preserve the logical path to the game, including legitimate
  // LocalLow junctions. Automatic mode below resolves it separately and securely.
  string GameRoot(){return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"AppData","LocalLow","Colossal Order","Cities Skylines II","ModsData","ExtraAssetsImporter");}
  string ResolveGameFolder(string id){
   string relative;
   J.Check(GameFolders.TryGetValue(id,out relative),GameError("Dossier du jeu inconnu.","Unknown game folder."));
   string root=GameDataRoot(),current=root;
   foreach(string segment in relative.Split(new[]{'\\'},StringSplitOptions.RemoveEmptyEntries)){
    current=Path.Combine(current,segment);
    J.Check(Directory.Exists(current),GameError("Dossier du jeu introuvable.","Game folder not found."));
    J.Check((File.GetAttributes(current)&FileAttributes.ReparsePoint)==0,
     GameError("Sous-dossier du jeu redirigé.","Game subfolder is redirected."));
   }
   string final=CanonicalGameDirectory(current);
   J.Check(WithinGamePath(final,root,true)&&Eq(final,current),GameError("Sous-dossier du jeu redirigé.","Game subfolder is redirected."));
   return final;
  }
  object ListGameFolders(){
   var list=new List<object>();
   foreach(var item in GameFolders){
    bool exists;try{ResolveGameFolder(item.Key);exists=true;}catch{exists=false;}
    list.Add(J.Obj("id",item.Key,"exists",exists));
   }
   return list.ToArray();
  }
  object OpenGameFolder(string id){
   string path=ResolveGameFolder(id);
   bool qa=Environment.GetEnvironmentVariable("DECALLABS_SPLIT_QA_NO_OPEN")=="1";
   if(!qa)OpenFolder(path);
   return J.Obj("status",qa?"ready":"opened","id",id,"path",path);
  }
  string AutoGameExportRoot(){
   // Never allow native QA to write into the real customer's game folder.
   if(IsGameQa())J.Check(!String.IsNullOrEmpty(Environment.GetEnvironmentVariable("DECALLABS_SPLIT_QA_GAME_ROOT")),"Isolated game export fixture required.");
   return ResolveGameFolder("eai");
  }
  object Assign(string raw,string f,string c){
   var local=LocalDirectory(raw);if(f=="png"){dest=local;format=f;category="";lastRoot=local;count=0;lastAsset=null;return J.Obj("path",dest);}var d=new DirectoryInfo(local);var parent=d.Parent==null?"":d.Parent.Name;var k=Kind(f);
   if(Eq(d.Name,"CustomDecals")||Eq(parent,"CustomDecals"))throw new InvalidDataException("CustomDecals est réservé à EAI historique.");
   foreach(var kind in new[]{"Decals","Surfaces","NetLanes"}){
    if(Eq(parent,kind)){J.Check(Eq(kind,k)&&Eq(d.Name,c),"Choisis le dossier de catégorie correspondant.");dest=local;goto done;}
    if(Eq(d.Name,kind)){J.Check(Eq(kind,k),"Dossier d’un autre type d’export.");dest=Child(local,c);goto done;}
   }
   dest=Child(Child(local,k),c);
   done:format=f;category=c;lastRoot=local;count=0;lastAsset=null;return J.Obj("path",dest);
  }
  object Choose(string c,bool reselect,string f){dest=null;c=ValidateCategory(f,c);if(!reselect&&!String.IsNullOrEmpty(lastRoot))try{return Assign(lastRoot,f,c);}catch{}
   using(var dlg=new FolderBrowserDialog{Description=f=="png"?(en?"Choose PNG output folder":"Choisis le dossier de sortie PNG"):(en?"Choose ExtraAssetsImporter or export folder":"Choisis le dossier ExtraAssetsImporter ou d’export"),ShowNewFolderButton=true}){
    dlg.SelectedPath=Directory.Exists(lastRoot)?lastRoot:Directory.Exists(GameRoot())?GameRoot():Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
    if(dlg.ShowDialog(owner)!=DialogResult.OK)return null;return Assign(dlg.SelectedPath,f,c);
   }
  }
  void OpenFolder(string p){p=LocalDirectory(p);if(Environment.GetEnvironmentVariable("DECALLABS_SPLIT_QA_NO_OPEN")=="1")return;Process.Start(new ProcessStartInfo(p){UseShellExecute=true});}
  object OpenGuide(string lang,string section){
   J.Check((lang=="fr"||lang=="en")&&Regex.IsMatch(section??"",@"^(|decal|editor|surface|surfaces|netlane|netlanes|export|we|write-everywhere|catalog|library|batch|assets|updates)$"),"Section du guide inconnue.");
   string guide=File.ReadAllText(Path.Combine(root,"guide.html"),Encoding.UTF8);
   const string marker="new URLSearchParams(''); // NATIVE_GUIDE_LAUNCH";
   string param="lang="+lang+(section.Length>0?"&section="+section:"");
   if(guide.Contains(marker))guide=guide.Replace(marker,"new URLSearchParams('"+param+"'); // NATIVE_GUIDE_LAUNCH");
   else guide=guide.Replace("new URLSearchParams(location.search)","new URLSearchParams('"+param+"')").Replace("new URLSearchParams(window.location.search)","new URLSearchParams('"+param+"')");
   var folder=Path.Combine(profile,"Guide");Directory.CreateDirectory(folder);
   var p=Path.Combine(folder,"Guide-Decal-Labs-"+lang+(section.Length>0?"-"+section:"")+".html");
   File.WriteAllText(p,guide,new UTF8Encoding(false));if(Environment.GetEnvironmentVariable("DECALLABS_SPLIT_QA_NO_OPEN")!="1")Process.Start(new ProcessStartInfo(p){UseShellExecute=true});return null;
  }
  public object Dispatch(string method,object[] a){
   switch(method){
    case "studioSetLanguage": J.Check(a.Length==1,"Invalid arguments.");en=J.Str(a[0])=="en";return null;
    case "studioGuideHidden":J.Check(a.Length==0,"Invalid arguments.");return File.Exists(Marker);
    case "studioHideGuide":J.Check(a.Length==1,"Invalid arguments.");if(J.Bool(a[0])){Directory.CreateDirectory(profile);File.WriteAllText(Marker,"1");}else if(File.Exists(Marker))File.Delete(Marker);return null;
    case "studioOpenGuide":J.Check(a.Length==0,"Invalid arguments.");return OpenGuide(en?"en":"fr","");
    case "studioOpenGuideSection":J.Check(a.Length==2,"Invalid arguments.");return OpenGuide(J.Str(a[0]),J.Str(a[1]));
    case "studioChooseExport":J.Check(a.Length==3,"Invalid arguments.");return Choose(J.Str(a[0]),J.Bool(a[1]),J.Str(a[2]));
    case "studioGameFolders":J.Check(a.Length==0,"Invalid arguments.");return ListGameFolders();
    case "studioOpenGameFolder":J.Check(a.Length==1,"Invalid arguments.");return OpenGameFolder(J.Str(a[0]));
    case "studioChooseExportPath":
     J.Check(a.Length==4,"Invalid arguments.");dest=null;var cat=J.Str(a[0]);var f=J.Str(a[1]);var mode=J.Str(a[3]);cat=ValidateCategory(f,cat);J.Check(mode=="path"||mode=="eai"||mode=="game","Mode de sélection inconnu.");
     J.Check(f!="png"||mode=="path","PNG export requires an explicit local folder.");return Assign(mode=="path"?J.Str(a[2]):AutoGameExportRoot(),f,cat);
    case "studioWriteEAI":J.Check(a.Length==1&&dest!=null&&count<1000,"Aucun dossier choisi ou lot trop volumineux.");J.Check(Eq(LocalDirectory(dest),dest),"Destination changed.");var outDir=Write(J.Dict(a[0]));lastAsset=outDir;count++;return J.Obj("name",Path.GetFileName(outDir));
    case "studioFinishEAI":J.Check(a.Length==0,"Invalid arguments.");var target=count==1&&format!="png"?lastAsset:dest;var n=count;dest=null;count=0;if(n>0&&target!=null)OpenFolder(target);return null;
    default:throw new InvalidDataException("Commande native inconnue.");
   }
  }
  static bool Range(double v,double lo,double hi){return !Double.IsNaN(v)&&!Double.IsInfinity(v)&&v>=lo&&v<=hi;}
  static bool ValidName(string s){return !String.IsNullOrWhiteSpace(s)&&s.Trim()==s&&s.Length<=512&&!s.Any(Char.IsControl);}
  static D Vector(double x,double y,double z,double w){return J.Obj("x",x,"y",y,"z",z,"w",w);}
  static D Vec2(D d){return J.Obj("x",J.Num(d,"x"),"y",J.Num(d,"y"));}
  static bool Has(D d,string key){return J.Get(d,key)!=null;}
  static D Map(D d,string key){return Has(d,key)?J.Dict(d[key]):new D();}
  static object[] Aliases(D r,D recipe){
   object v=J.Get(r,"prefabIdentifierInfos")??J.Get(recipe,"prefabIdentifierInfos");
   if(v==null)return new object[0];var a=J.Arr(v);J.Check(a.Length<=128,"Too many aliases.");
   return a.Select(x=>{var d=J.Dict(x);var name=J.Str(d,"m_Name");var type=J.Str(d,"m_Type");J.Check(ValidName(name)&&ValidName(type),"Invalid prefab aliases.");return (object)J.Obj("m_Name",name,"m_Type",type);}).ToArray();
  }
  static D Components(D r,D recipe){var c=new D();object p=J.Get(r,"uiPriority")??J.Get(recipe,"UiPriority");var floats=Map(recipe,"Float");if(p==null)p=J.Get(floats,"UiPriority");if(p!=null)c.Add("Game.Prefabs.UIObject",J.Obj("m_Priority",J.Int(p)));var a=Aliases(r,recipe);if(a.Length>0)c.Add("Game.Prefabs.ObsoleteIdentifiers",J.Obj("PrefabIdentifiers",a));return c;}
  static D Material(D r,D recipe,bool curve){
   int mask=J.Int(r,"mask"),order=J.Int(r,"order");J.Check(mask>=0&&mask<=63&&order>=-170&&order<=200,"Invalid projection.");if(!curve)mask&=~2;J.Check(mask>0,"Choisis un support de projection.");
   var fl=J.Obj("_Metallic",0,"_Smoothness",0,"_NormalOpacity",0,"_MetallicOpacity",0);var vec=new D();var f=Map(recipe,"Float");var v=Map(recipe,"Vector");
   J.Check(f.Count<=256&&v.Count<=256,"Too many recipe fields.");
   foreach(var kv in f){J.Check(ValidName(kv.Key),"Invalid recipe float.");fl[kv.Key]=J.Num(kv.Value);}
   foreach(var kv in v){J.Check(ValidName(kv.Key),"Invalid recipe vector.");var inner=J.Dict(kv.Value);J.Check(inner.Count>=1&&inner.Count<=4,"Invalid vector.");var a=new D();foreach(var z in inner){J.Check(new[]{"x","y","z","w"}.Contains(z.Key),"Invalid vector axis.");a[z.Key]=J.Num(z.Value);}vec[kv.Key]=a;}
   fl.Remove("UiPriority");fl.Remove("_DecalLayerMask");fl.Remove("_DrawOrder");fl["colossal_DecalLayerMask"]=mask;if(order!=0)fl["_DrawOrder"]=order;
   double x=J.Num(r,"metersX"),z0=J.Num(r,"metersZ"),depth=0.0025;var mesh=Map(vec,"colossal_MeshSize");if(Has(mesh,"y"))depth=J.Num(mesh,"y");if(Has(r,"metersY"))depth=J.Num(r,"metersY");
   bool realTerrain=!curve&&mask==1&&((Math.Abs(x-105)<0.000001&&Math.Abs(z0-68)<0.000001)||(Math.Abs(x-109.728)<0.000001&&Math.Abs(z0-48.768)<0.000001)||(Math.Abs(x-120)<0.000001&&Math.Abs(z0-70)<0.000001)||(Math.Abs(x-144)<0.000001&&Math.Abs(z0-144)<0.000001));
   J.Check(x>0&&z0>0&&((x<=100&&z0<=100)||realTerrain)&&depth>0&&depth<=100,"Invalid physical dimensions.");
   D uv=Has(r,"textureArea")?J.Dict(r["textureArea"]):Has(vec,"colossal_TextureArea")?J.Dict(vec["colossal_TextureArea"]):Vector(0,0,1,1);
   double a0=J.Num(uv,"x"),a1=J.Num(uv,"y"),a2=J.Num(uv,"z"),a3=J.Num(uv,"w");J.Check(Range(a0,0,1)&&Range(a1,0,1)&&Range(a2,0,1)&&Range(a3,0,1)&&a0<a2&&a1<a3,"Invalid texture UV.");
   vec["colossal_MeshSize"]=Vector(x,depth,z0,0);vec["colossal_TextureArea"]=Vector(a0,a1,a2,a3);
   var result=J.Obj("Float",fl,"Vector",vec);if(curve){result["MaterialName"]="CurvedDecal";fl["_Metallic"]=0;fl["_Smoothness"]=0;fl["_NormalOpacity"]=0;fl["_MetallicOpacity"]=0;}return result;
  }
  static D Surface(D s){
   string layer=J.Str(s,"layer"),tint=J.Str(s,"tint");J.Check(new[]{"Terrain","Roads","Buildings","Vehicles","Creatures","Other"}.Contains(layer),"Invalid surface layer.");
   var m=Regex.Match(tint,@"^RGBA\(([^,]+),([^,]+),([^,]+),([^,]+)\)$");J.Check(m.Success,"Invalid tint.");for(int i=1;i<=4;i++)J.Check(Range(Double.Parse(m.Groups[i].Value,CultureInfo.InvariantCulture),0,1),"Invalid tint.");
   double uv=J.Num(s,"uvScale"),lod=J.Num(s,"lodBias");J.Check(Range(uv,0.001,100)&&Range(lod,-10,10),"Invalid surface scale.");var d=J.Obj("m_UVScale",uv,"m_RendererPriority",J.Int(s,"priority"),"m_DecalLayerMask",layer,"m_BaseColor",tint,"m_LodBias",lod);
   foreach(var pair in new[]{"roundness:Roundness","metallic:Metallic","smoothness:Smoothness","normalOpacity:NormalOpacity","metallicOpacity:MetallicOpacity","edgeNormal:EdgeNormal"}){var t=pair.Split(':');var n=J.Num(s,t[0]);J.Check(Range(n,0,1),"Invalid surface value.");d["m_"+t[1]]=n;}
   foreach(var pair in new[]{"normalAlphaSource:NormalAlphaSource","metallicAlphaSource:MetallicAlphaSource"}){var t=pair.Split(':');var n=J.Int(s,t[0]);J.Check(n>=0&&n<=4,"Invalid alpha source.");d["m_"+t[1]]=n;}
   foreach(var pair in new[]{"edgeFadeRange:EdgeFadeRange","edgeNormalRange:EdgeNormalRange","edgeNoise:EdgeNoise"}){var t=pair.Split(':');var v=Vec2(J.Dict(s[t[0]]));J.Check(Range(J.Num(v,"x"),0,1)&&Range(J.Num(v,"y"),0,1),"Invalid edge parameter.");d["m_"+t[1]]=v;}return d;
  }
  static D Curve(D c){var d=new D();int count=J.Int(c,"tilingCount");J.Check(count>=0&&count<=1000,"Invalid tiling count.");d["TilingCount"]=count;foreach(var n in new[]{"overrideLength","smoothingDistance"}){double x=J.Num(c,n);J.Check(Range(x,0,1000),"Invalid curve value.");d[Char.ToUpperInvariant(n[0])+n.Substring(1)]=x;}foreach(var n in new[]{"geometryTiling","straightTiling","invertCurve","subFlow","hangingSwaying"})d[Char.ToUpperInvariant(n[0])+n.Substring(1)]=J.Bool(c[n]);return d;}
  static byte[] Json(object obj){return new UTF8Encoding(false).GetBytes(J.Serializer().Serialize(obj)+"\n");}
  static byte[] Png(D r,string key,int w,int h){
   string s=J.Str(r,key);J.Check(s.Length>0&&s.Length<=96*1024*1024,"PNG vide ou trop volumineux.");byte[] b=Convert.FromBase64String(s);
   J.Check(b.Length>24&&b.Take(8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}),"PNG signature invalide.");
   Func<int,int> be=i=>(b[i]<<24)|(b[i+1]<<16)|(b[i+2]<<8)|b[i+3];J.Check(be(16)==w&&be(20)==h,"Dimensions PNG invalides.");
   using(var stream=new MemoryStream(b,false))using(var image=Image.FromStream(stream,true,true)){J.Check(image.Width==w&&image.Height==h&&image.RawFormat.Guid==ImageFormat.Png.Guid,"Invalid PNG.");}
   return b;
  }
  static byte[] Icon(byte[] b,int w,int h){
   using(var stream=new MemoryStream(b,false))using(var src=new Bitmap(stream))using(var dst=new Bitmap(128,128,PixelFormat.Format32bppArgb)){
    int tw=w>=h?128:Math.Max(1,128*w/h),th=h>=w?128:Math.Max(1,128*h/w);
    for(int y=0;y<th;y++)for(int x=0;x<tw;x++)dst.SetPixel(x+(128-tw)/2,y+(128-th)/2,src.GetPixel(x*w/tw,y*h/th));
    using(var ms=new MemoryStream()){dst.Save(ms,ImageFormat.Png);return ms.ToArray();}
   }
  }
  static string SafeName(string raw){var b=new StringBuilder();foreach(char c in raw.Trim()){if(b.Length>=64)break;if(Char.IsLetterOrDigit(c)||" _-".Contains(c))b.Append(c);else if(Char.IsControl(c)||".<>:\"/\\|?*".Contains(c))b.Append('-');}string n=b.ToString().Trim(' ','-','_');if(n.Length==0)n="Decal";if(Regex.IsMatch(n,@"^(CON|PRN|AUX|NUL|CONIN|CONOUT|COM[0-9¹²³]|LPT[0-9¹²³])$",RegexOptions.IgnoreCase))n="Decal-"+n;return n;}
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool CreateDirectory(string p,IntPtr security);
  string Write(D r){
   int w=J.Int(r,"width"),h=J.Int(r,"height");
   if(format=="png"){
    J.Check(w>=1&&h>=1&&w<=4096&&h<=4096,"Dimensions PNG invalides : 1–4096.");
    var data=Png(r,"png",w,h);var name0=SafeName(J.Str(r,"name","Decal"));
    for(int i=1;i<=2000;i++){
     J.Check(Eq(LocalDirectory(dest),dest),"Destination changed.");
     var path=Path.Combine(dest,name0+(i==1?"":"-"+i.ToString("D2"))+".png");
     if(File.Exists(path)||Directory.Exists(path))continue;
     FileStream stream=null;
     try{stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None);}
     catch(IOException){if(File.Exists(path)||Directory.Exists(path))continue;throw;}
     try{using(stream){stream.Write(data,0,data.Length);stream.Flush(true);}return path;}
     catch{try{File.Delete(path);}catch{}throw;}
    }
    throw new IOException("Trop de fichiers portent ce nom.");
   }
   J.Check(w>=4&&h>=4&&w<=4096&&h<=4096&&w%4==0&&h%4==0,"Dimensions PNG : multiples de 4, maximum 4096.");
   byte[] b=Png(r,"png",w,h);var files=new Dictionary<string,byte[]>{{"_BaseColorMap.png",b},{"icon.png",Icon(b,w,h)}};var recipe=Map(r,"recipe");var components=Components(r,recipe);
   if(format=="modern"||format=="netlane"){
    J.Check(!Has(r,"surface")&&(format=="netlane"||!Has(r,"curve")),"Invalid format payload.");
    files["Material.json"]=Json(Material(r,recipe,format=="netlane"));
    if(format=="netlane")files["RenderPrefab.json"]=Json(J.Obj("Components",J.Obj("Game.Prefabs.CurveProperties",Curve(J.Dict(r["curve"])))));
   }else{
    J.Check(!Has(r,"curve"),"Invalid surface payload.");components["Game.Prefabs.RenderedArea"]=Surface(J.Dict(r["surface"]));
   }
   if(components.Count>0)files["Prefab.json"]=Json(J.Obj("Components",components));
   if(Has(r,"normalPNG"))files["_NormalMap.png"]=Png(r,"normalPNG",w,h);
   if(Has(r,"maskPNG"))files["_MaskMap.png"]=Png(r,"maskPNG",w,h);
   var name=SafeName(J.Str(r,"name","Decal"));string folder=null;
   for(int i=1;i<=2000;i++){var p=Path.Combine(dest,name+(i==1?"":"-"+i.ToString("D2")));if(CreateDirectory(p,IntPtr.Zero)){folder=p;break;}if(Marshal.GetLastWin32Error()!=183)throw new IOException("Impossible de créer le dossier d’export.");}
   J.Check(folder!=null,"Trop de dossiers portent ce nom.");var written=new List<string>();
   try{
    J.Check(Eq(LocalDirectory(folder),folder),"Destination redirected.");
    foreach(var kv in files){string p=Path.Combine(folder,kv.Key);using(var stream=new FileStream(p,FileMode.CreateNew,FileAccess.Write,FileShare.None)){written.Add(p);stream.Write(kv.Value,0,kv.Value.Length);stream.Flush(true);}}
    return folder;
   }catch{foreach(var p in written)try{File.Delete(p);}catch{}try{Directory.Delete(folder,false);}catch{}throw;}
  }
 }
}
