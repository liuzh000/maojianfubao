using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace DesktopShibas {
public class Settings {
 public double Size = 1.0;
 public double BlackRatio = 1.12;
 public bool Quiet = false;
 public bool FollowMouse = false;
 public bool AutoLife = true;
}
public class Dog {
 public string Id, Name, State="idle";
 public double X, Y, TargetX, TargetY, Facing=1, Time, Remaining=5, Hunger=10, Energy=90;
 public bool Dragging, Petted;
 public double Factor;
 public Dog(string id,string name,double factor) {Id=id;Name=name;Factor=factor;}
 public double Width(Settings s) {return 208*s.Size*Factor;}
 public double Height(Settings s) {return 192*s.Size*Factor;}
 public void Act(string state,double seconds) {State=state;Time=0;Remaining=seconds;Petted=false;}
}
public class Life {
 public Settings Settings;
 public Dog[] Dogs;
 public Random Random;
 public double Width, Height, DuoTime, Elapsed, BallX, BallY;
 public bool Paused, BallVisible;
 public string Duo="";
 public int StoryStage=-1;
 public double StageRemaining, StorySide=1, StoryAnchorX, StoryGround, StoryLocalTime;
 public Action<int> StageChanged;
 public Life(Settings settings,int seed,double width,double height) {
  Settings=settings;Random=new Random(seed);Width=width;Height=height;
  Dogs=new[]{new Dog("black","黑柴",settings.BlackRatio),new Dog("red","黄柴",1)};
  Dogs[0].X=width*.60;Dogs[1].X=width*.76;
  foreach(var d in Dogs) {d.Y=height-d.Height(settings)-4;d.TargetX=d.X;d.TargetY=d.Y;Clamp(d);}
 }
 public void Clamp(Dog d) {
  d.X=Math.Max(0,Math.Min(Math.Max(0,Width-d.Width(Settings)),d.X));
  d.Y=Math.Max(0,Math.Min(Math.Max(0,Height-d.Height(Settings)),d.Y));
  d.TargetX=Math.Max(0,Math.Min(Math.Max(0,Width-d.Width(Settings)),d.TargetX));
  d.TargetY=Math.Max(0,Math.Min(Math.Max(0,Height-d.Height(Settings)),d.TargetY));
 }
 public void StopDuo() {bool story=Duo=="story";Duo="";DuoTime=0;BallVisible=false;StoryStage=-1;if(story)foreach(var d in Dogs)d.Act("idle",4);}
 public void Both(string state,double seconds) {StopDuo();foreach(var d in Dogs)d.Act(state,seconds);}
 public void Feed() {StopDuo();foreach(var d in Dogs){d.Hunger=0;d.Act("eat",14+Random.Next(4));}}
 public void Pet(Dog d) {StopDuo();d.Act("sit",5);d.Petted=true;d.Energy=Math.Min(100,d.Energy+5);}
 public void StartDuo(string mode) {
  if(mode=="story"){StartStory(false);return;}
  StopDuo();Duo=mode;DuoTime=mode=="chase"?18:24;Elapsed=0;
  BallX=Width*.50;BallY=Height-30;BallVisible=mode=="ball";
  foreach(var d in Dogs){d.Act("run",DuoTime);d.Energy=Math.Max(10,d.Energy-3);}
 }
 public void BellySleep(){StopDuo();Dogs[0].Act("belly",80);}
 public void StartStory(bool alreadyAwake){
  StopDuo();Duo="story";Elapsed=0;DuoTime=0;StoryGround=Dogs[0].Y+Dogs[0].Height(Settings);
  StorySide=Dogs[0].X<Width-Dogs[0].Width(Settings)-Dogs[1].Width(Settings)*.65?1:-1;
  EnterStage(alreadyAwake?1:0);
 }
 void EnterStage(int stage){
  StoryStage=stage;StoryLocalTime=0;var black=Dogs[0];var red=Dogs[1];
  black.Facing=StorySide;red.Facing=-StorySide;
  switch(stage){
   case 0:StageRemaining=8;black.Act("belly",8);red.Act("belly",8);break;
   case 1:StageRemaining=2.4;black.Act("belly",3);red.Act("sit",3);break;
   case 2:
    red.TargetX=black.X+(StorySide>0?black.Width(Settings)*.53:-red.Width(Settings)*.53);
    red.TargetY=StoryGround-red.Height(Settings);Clamp(red);
    StageRemaining=45;black.Act("belly",45);red.Act("walk",45);break;
   case 3:StageRemaining=4.2;black.Act("tease",5);red.Act("tease",5);break;
   case 4:StageRemaining=1.9;black.Act("mockbite",2);red.Act("mockbite",2);red.TargetX=red.X+StorySide*70*Settings.Size;red.TargetY=red.Y;Clamp(red);break;
   case 5:StageRemaining=12;StoryAnchorX=(black.X+black.Width(Settings)/2+red.X+red.Width(Settings)/2)/2;black.Act("tussle",12);red.Act("tussle",12);break;
   case 6:StageRemaining=4.5;black.Act("sit",5);red.Act("sit",5);break;
   default:StopDuo();black.Act("sit",10);red.Act("sit",10);break;
  }
  if(StageChanged!=null)StageChanged(StoryStage);
 }
 void UpdateStory(double dt){
  StageRemaining-=dt;StoryLocalTime+=dt;Elapsed+=dt;
  var black=Dogs[0];var red=Dogs[1];
  if(StoryStage==2){
   double distance=Math.Abs(red.X-red.TargetX)+Math.Abs(red.Y-red.TargetY);
   red.State=distance>270?"run":"walk";Move(red,dt,distance>270?145:75);
   black.Facing=StorySide;
   if(distance<4){EnterStage(3);return;}
  }else if(StoryStage==3||StoryStage==4){
   if(StoryStage==4)Move(red,dt,85);
   black.Facing=StorySide;red.Facing=-StorySide;
  }else if(StoryStage==5){
   double t=StoryLocalTime;
   foreach(var d in Dogs){
    double side=d.Id=="black"?-StorySide:StorySide;
    if(t<7){
     d.State="tussle";d.TargetX=StoryAnchorX-d.Width(Settings)/2+side*57+Math.Sin(t*1.8)*22;
     d.TargetY=StoryGround-d.Height(Settings)-Math.Abs(Math.Sin(t*3+(d.Id=="black"?0:1)))*6;
     Move(d,dt,90);d.Facing=-side;
    }else if(t<10.5){
     double phase=(t-7)*1.7+(d.Id=="black"?0:-.65);
     d.State="run";d.TargetX=StoryAnchorX-d.Width(Settings)/2+Math.Sin(phase)*120;
     d.TargetY=StoryGround-d.Height(Settings)-Math.Max(0,Math.Cos(phase))*25;Move(d,dt,150);
    }else{if(d.State!="play")d.Act("play",2);d.Facing=-side;}
   }
  }
  if(StageRemaining<=0)EnterStage(StoryStage+1);
 }
 void Choose(Dog d) {
  if(d.Hunger>78){d.Hunger=0;d.Act("eat",14+Random.Next(8));return;}
  if(d.Energy<25){d.Act(d.Id=="black"&&Random.Next(3)!=0?"belly":"sleep",35+Random.Next(25));return;}
  int v=Random.Next(Settings.Quiet?70:100);
  if(v<26)d.Act("idle",5+Random.Next(8));
  else if(v<42)d.Act("sit",7+Random.Next(10));
  else if(v<50)d.Act(d.Id=="black"&&Random.Next(2)==0?"belly":"sleep",18+Random.Next(20));
  else if(v<76){d.Act("walk",8+Random.Next(8));SetDestination(d,250);}
  else if(v<89){d.Act("run",5+Random.Next(6));SetDestination(d,460);}
  else d.Act("play",5+Random.Next(4));
 }
 void SetDestination(Dog d,double reach) {
  d.TargetX=d.X+(Random.NextDouble()-.5)*reach*2;
  d.TargetY=d.Y+(Random.NextDouble()-.5)*90;
  Clamp(d);
 }
 void Move(Dog d,double dt,double speed) {
  double dx=d.TargetX-d.X,dy=d.TargetY-d.Y,dist=Math.Sqrt(dx*dx+dy*dy);
  if(Math.Abs(dx)>1)d.Facing=dx>=0?1:-1;
  double step=Math.Min(dist,speed*Settings.Size*dt);
  if(dist>0){d.X+=dx/dist*step;d.Y+=dy/dist*step;}
  Clamp(d);
 }
 public void Update(double dt,double mouseX,double mouseY) {
  if(Paused)return;
  dt=Math.Min(.1,Math.Max(0,dt));
  if(Duo=="story"){
   foreach(var d in Dogs){d.Time+=dt;d.Remaining-=dt;d.Hunger=Math.Min(100,d.Hunger+dt*.035);d.Energy=Math.Max(0,Math.Min(100,d.Energy+dt*(d.State=="belly"?.8:-.05)));}
   UpdateStory(dt);return;
  }
  if(DuoTime>0){DuoTime-=dt;Elapsed+=dt;
   if(DuoTime<=0){StopDuo();foreach(var d in Dogs)d.Act("idle",4);}
  }
  if(Duo=="ball"){
   BallX=Width*.5+Math.Sin(Elapsed*.72)*Math.Min(Width*.3,380);
   BallY=Height-26-Math.Abs(Math.Sin(Elapsed*1.8))*65;
  }
  foreach(var d in Dogs) {
   if(d.Dragging)continue;
   d.Time+=dt;d.Remaining-=dt;
   d.Hunger=Math.Min(100,d.Hunger+dt*.035);
   d.Energy=Math.Max(0,Math.Min(100,d.Energy+dt*((d.State=="sleep"||d.State=="belly")?.8:(d.State=="run"?-.6:.03))));
   if(Duo!="") {
    if(Duo=="chase"){
     double phase=Elapsed*.64+(d.Id=="black"?0:-.55);
     d.TargetX=Width*.5+Math.Sin(phase)*Math.Min(Width*.32,430)-d.Width(Settings)/2;
     d.TargetY=Height-d.Height(Settings)-12-Math.Max(0,Math.Cos(phase))*90;
     d.State="run";Move(d,dt,200);
    }else{
     d.TargetX=BallX-d.Width(Settings)/2+(d.Id=="black"?-25:25);
     d.TargetY=Height-d.Height(Settings)-8;
     double dist=Math.Abs(d.X-d.TargetX);
     d.State=dist<48?"play":"run";Move(d,dt,155);
    }
   } else if(Settings.FollowMouse && d.State!="eat" && d.State!="sleep" && d.State!="belly" && !Settings.Quiet) {
    d.TargetX=mouseX-d.Width(Settings)/2;d.TargetY=mouseY-d.Height(Settings)+12;Clamp(d);
    if(Math.Abs(d.X-d.TargetX)+Math.Abs(d.Y-d.TargetY)>35){d.State="walk";Move(d,dt,75);}
    else {if(d.State=="walk"){d.Act("idle",6);}}
   } else {
    if(d.Remaining<=0){
     if(Settings.AutoLife&&d.Id=="red"&&(d.State=="sleep"||d.State=="belly")&&Dogs[0].State=="belly"&&!Settings.Quiet){StartStory(true);return;}
     if(Settings.AutoLife)Choose(d);else d.Act("idle",8);
    }
    if(d.State=="walk"||d.State=="run"){
     Move(d,dt,d.State=="run"?150:55);
     if(Math.Abs(d.X-d.TargetX)+Math.Abs(d.Y-d.TargetY)<2)d.Act("idle",3);
    }
   }
  }
  if(Duo==""&&Settings.AutoLife&&!Settings.Quiet&&!Settings.FollowMouse && Random.NextDouble()<dt/110 && Dogs.All(d=>!d.Dragging&&d.State!="sleep"&&d.State!="belly"&&d.State!="eat"))StartDuo(new[]{"chase","ball","story"}[Random.Next(3)]);
 }
}
public class Art {
 public static string[] States={"idle","walk","run","play","eat","sit","sleep","belly","tease","mockbite","tussle"};
 public Dictionary<string,List<BitmapSource>> Frames=new Dictionary<string,List<BitmapSource>>();
 public Art(string root,string dog) {
  foreach(string state in States) {
   var list=new List<BitmapSource>();string dir=Path.Combine(root,"assets",dog,state);
   if(Directory.Exists(dir))foreach(string file in Directory.GetFiles(dir,"*.png").OrderBy(x=>x)){
    var bmp=new BitmapImage();bmp.BeginInit();bmp.CacheOption=BitmapCacheOption.OnLoad;bmp.UriSource=new Uri(file);bmp.EndInit();bmp.Freeze();list.Add(bmp);
   }
   if(list.Count>0)Frames[state]=list;
  }
  if(!Frames.ContainsKey("idle"))throw new FileNotFoundException("缺少"+dog+"的待机素材。请保留 assets 文件夹。");
 }
 public BitmapSource Frame(Dog d) {
  var list=Frames.ContainsKey(d.State)?Frames[d.State]:Frames["idle"];
  return list[FrameIndex(d,list.Count)];
 }
 public static int FrameIndex(Dog d,int count){
  double fps=d.State=="run"?10:d.State=="walk"?6:d.State=="sleep"||d.State=="belly"?1.5:d.State=="eat"||d.State=="tussle"?5:d.State=="mockbite"?2.4:3;
  return d.State=="mockbite"?Math.Min(count-1,(int)(d.Time*fps)):(int)(d.Time*fps)%count;
 }
}
public class PetWindow:Window {
 public Dog Dog;public Life Life;public Art Art;Image Sprite;TextBlock Tip;
 public double OriginX,OriginY;Point DragStart;double StartX,StartY;bool DragMoved;
 BitmapSource Shown;double ShownFacing;
 [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int n);
 [DllImport("user32.dll")]static extern int SetWindowLong(IntPtr h,int n,int v);
 public PetWindow(Dog dog,Life life,Art art,Action<PetWindow> menu) {
  Dog=dog;Life=life;Art=art;WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;Background=Brushes.Transparent;Topmost=true;ShowInTaskbar=false;ShowActivated=false;
  var grid=new Grid();Sprite=new Image{Stretch=Stretch.Fill};grid.Children.Add(Sprite);
  Tip=new TextBlock{Foreground=Brushes.White,Background=new SolidColorBrush(Color.FromArgb(190,49,42,34)),FontSize=12,Padding=new Thickness(8,4,8,4),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Top,Visibility=Visibility.Collapsed};grid.Children.Add(Tip);Content=grid;
  SourceInitialized+=(s,e)=>{var src=(HwndSource)PresentationSource.FromVisual(this);int styles=GetWindowLong(src.Handle,-20);SetWindowLong(src.Handle,-20,styles|0x08000000|0x80);src.AddHook(Hook);};
  MouseLeftButtonDown+=(s,e)=>{
   if(e.ClickCount==2){Life.Pet(Dog);return;}
   Life.StopDuo();Dog.Dragging=true;DragStart=PointToScreen(e.GetPosition(this));StartX=Dog.X;StartY=Dog.Y;DragMoved=false;CaptureMouse();
  };
  MouseMove+=(s,e)=>{
   if(Dog.Dragging){Point p=PointToScreen(e.GetPosition(this));var src=PresentationSource.FromVisual(this);double factor=src.CompositionTarget.TransformFromDevice.M11;
    Dog.X=StartX+(p.X-DragStart.X)*factor;Dog.Y=StartY+(p.Y-DragStart.Y)*factor;Life.Clamp(Dog);DragMoved|=Math.Abs(Dog.X-StartX)+Math.Abs(Dog.Y-StartY)>4;Draw();
   }
  };
  MouseLeftButtonUp+=(s,e)=>{if(Dog.Dragging){Dog.Dragging=false;ReleaseMouseCapture();if(!DragMoved)Life.Pet(Dog);else Dog.Act("idle",5);}};
  LostMouseCapture+=(s,e)=>{Dog.Dragging=false;};
  MouseRightButtonUp+=(s,e)=>menu(this);
 }
 IntPtr Hook(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool handled) {
  if(msg==0x84 && !Dog.Dragging && Shown!=null){
   long v=l.ToInt64();var p=PointFromScreen(new Point((short)(v&65535),(short)((v>>16)&65535)));
   int x=(int)(p.X/Width*Shown.PixelWidth),y=(int)(p.Y/Height*Shown.PixelHeight);
   if(ShownFacing<0)x=Shown.PixelWidth-1-x;
   if(x<0||y<0||x>=Shown.PixelWidth||y>=Shown.PixelHeight){handled=true;return new IntPtr(-1);}
   byte[] pixel=new byte[4];try{Shown.CopyPixels(new Int32Rect(x,y,1,1),pixel,4,0);if(pixel[3]<20){handled=true;return new IntPtr(-1);}}catch{}
  }
  return IntPtr.Zero;
 }
 public void Draw() {
  Width=Dog.Width(Life.Settings);Height=Dog.Height(Life.Settings);
  double hop=(Dog.State=="run"?Math.Abs(Math.Sin(Dog.Time*12))*3:0);
  Left=OriginX+Dog.X;Top=OriginY+Math.Max(0,Dog.Y-hop);
  var frame=Art.Frame(Dog);
  if(frame!=Shown||ShownFacing!=Dog.Facing){Shown=frame;ShownFacing=Dog.Facing;Sprite.Source=frame;Sprite.RenderTransformOrigin=new Point(.5,.5);Sprite.RenderTransform=new ScaleTransform(Dog.Facing,1);}
  Tip.Text=Dog.Petted?"舒服～":Dog.Hunger>78?"想吃点东西…":"";
  Tip.Visibility=Dog.Petted||Dog.Hunger>78?Visibility.Visible:Visibility.Collapsed;
 }
}
public class BallWindow:Window {
 public BallWindow() {
  Width=26;Height=26;WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;Background=Brushes.Transparent;Topmost=true;ShowInTaskbar=false;ShowActivated=false;IsHitTestVisible=false;
  Content=new System.Windows.Shapes.Ellipse{Fill=new RadialGradientBrush(Color.FromRgb(255,227,119),Color.FromRgb(233,139,51)),Stroke=new SolidColorBrush(Color.FromRgb(171,92,29)),StrokeThickness=1.5,Margin=new Thickness(2)};
  SourceInitialized+=(s,e)=>{var src=(HwndSource)PresentationSource.FromVisual(this);SetWindowLong(src.Handle,-20,GetWindowLong(src.Handle,-20)|0x08000000|0x20|0x80);};
 }
 [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int n);
 [DllImport("user32.dll")]static extern int SetWindowLong(IntPtr h,int n,int v);
}
public class Program {
 static string Root=AppDomain.CurrentDomain.BaseDirectory;
 static Application App;static Life Life;static Settings Settings;static PetWindow[] Windows;static BallWindow Ball;
 static Forms.NotifyIcon Tray;static DispatcherTimer Timer;static EventWaitHandle StopSignal;static DateTime Last;
 static JavaScriptSerializer Json=new JavaScriptSerializer();static Mutex Instance;
 static void Log(string s){try{Directory.CreateDirectory(Path.Combine(Root,"logs"));File.AppendAllText(Path.Combine(Root,"logs","desktop.log"),DateTime.Now.ToString("s")+" "+s+Environment.NewLine);}catch{}}
 [STAThread] public static int Main(string[] args) {
  if(args.Contains("--stop")){try{EventWaitHandle.OpenExisting("Local\\DesktopShibasStop").Set();return 0;}catch{return 0;}}
  if(args.Contains("--self-test"))return SelfTest();
  if(args.Contains("--core-test"))return SelfTest(false);
  if(args.Contains("--export-story"))return ExportStory();
  bool created;Instance=new Mutex(true,"Local\\DesktopShibasInstance",out created);if(!created)return 0;
  StopSignal=new EventWaitHandle(false,EventResetMode.AutoReset,"Local\\DesktopShibasStop");
  try{
   Settings=new Settings();string file=Path.Combine(Root,"settings.json");if(File.Exists(file))try{Settings=Json.Deserialize<Settings>(File.ReadAllText(file));}catch{Log("invalid settings; defaults restored");}
   Settings.Size=Math.Max(.55,Math.Min(1.7,Settings.Size));Settings.BlackRatio=Math.Max(1,Math.Min(1.3,Settings.BlackRatio));
   App=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};App.DispatcherUnhandledException+=(s,e)=>{Log(e.Exception.ToString());e.Handled=true;Shutdown();};
   Rect bounds=SystemParameters.WorkArea;Life=new Life(Settings,Environment.TickCount,bounds.Width,bounds.Height);
   Windows=Life.Dogs.Select(d=>new PetWindow(d,Life,new Art(Root,d.Id),ShowMenu){OriginX=bounds.X,OriginY=bounds.Y}).ToArray();
   Life.StageChanged=stage=>{Log("story_stage="+stage+" black="+Life.Dogs[0].State+" golden="+Life.Dogs[1].State);if(args.Contains("--qa-story"))App.Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(Snapshot));};
   Ball=new BallWindow();foreach(var window in Windows){window.Draw();window.Show();}
   Tray=new Forms.NotifyIcon{Icon=File.Exists(Path.Combine(Root,"shibas.ico"))?new System.Drawing.Icon(Path.Combine(Root,"shibas.ico")):System.Drawing.SystemIcons.Application,Text="双柴 · 右键喂食、玩耍或退出",Visible=true};
   Tray.ContextMenuStrip=TrayMenu();Tray.DoubleClick+=(s,e)=>App.Dispatcher.Invoke(new Action(()=>Life.StartDuo("ball")));
   Tray.BalloonTipTitle="两只柴犬来桌面啦";Tray.BalloonTipText="拖动可移动；点击摸摸；右键狗狗或托盘可喂食、玩球、追逐和退出。";Tray.ShowBalloonTip(4500);
   Timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(33)};Last=DateTime.UtcNow;Timer.Tick+=(s,e)=>Tick();Timer.Start();
   App.Exit+=(s,e)=>{Save();if(Tray!=null){Tray.Visible=false;Tray.Dispose();}StopSignal.Dispose();Instance.Dispose();};
   Log("START assets="+String.Join(",",Windows.Select(w=>w.Dog.Id+":"+w.Art.Frames.Count))+" workarea="+bounds.ToString()+" blackRatio="+Settings.BlackRatio);
   App.Run();return 0;
  }catch(Exception ex){Log(ex.ToString());Forms.MessageBox.Show("双柴暂时没有启动成功：\n"+ex.Message+"\n\n请保留程序旁边的 assets 文件夹。","双柴桌面宠物");return 1;}
 }
 static void Tick() {
  if(StopSignal.WaitOne(0)){Shutdown();return;}
  double dt=(DateTime.UtcNow-Last).TotalSeconds;Last=DateTime.UtcNow;
  var p=Forms.Cursor.Position;var src=PresentationSource.FromVisual(Windows[0]);double k=src.CompositionTarget.TransformFromDevice.M11;
  Life.Update(dt,p.X*k-Windows[0].OriginX,p.Y*k-Windows[0].OriginY);
  foreach(var w in Windows)w.Draw();
  if(Life.BallVisible){Ball.Left=Windows[0].OriginX+Life.BallX;Ball.Top=Windows[0].OriginY+Life.BallY;if(!Ball.IsVisible)Ball.Show();}else if(Ball.IsVisible)Ball.Hide();
  string request=Path.Combine(Root,"qa-action.txt");
  if(File.Exists(request))try{string action=File.ReadAllText(request).Trim();File.Delete(request);
   if(action=="eat")Life.Feed();else if(action=="chase"||action=="ball"||action=="story")Life.StartDuo(action);
   else if(action=="belly")Life.BellySleep();
   else if(action=="pause")Life.Paused=true;else if(action=="resume")Life.Paused=false;
   else if(action=="snapshot")Snapshot();else if(new[]{"idle","sit","sleep","play"}.Contains(action))Life.Both(action,30);
   Log("action="+action);
  }catch(Exception e){Log("action error "+e.Message);}
 }
 static void Snapshot(){
  string dir=Path.Combine(Root,"qa","native-render");Directory.CreateDirectory(dir);
  var results=new List<object>();
  foreach(var w in Windows){var bmp=new RenderTargetBitmap((int)w.Width,(int)w.Height,96,96,PixelFormats.Pbgra32);bmp.Render(w);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));string suffix=Life.Duo=="story"?"-story-"+Life.StoryStage:"";using(var f=File.Create(Path.Combine(dir,w.Dog.Id+"-"+w.Dog.State+suffix+".png")))enc.Save(f);
   byte[] pixels=new byte[bmp.PixelWidth*bmp.PixelHeight*4];bmp.CopyPixels(pixels,bmp.PixelWidth*4,0);int opaque=-1;
   for(int yy=4;yy<bmp.PixelHeight-4&&opaque<0;yy++)for(int xx=4;xx<bmp.PixelWidth-4;xx++){
    bool solidCore=true;for(int dy=-3;dy<=3&&solidCore;dy++)for(int dx=-3;dx<=3;dx++)if(pixels[((yy+dy)*bmp.PixelWidth+xx+dx)*4+3]<230){solidCore=false;break;}
    if(solidCore){opaque=yy*bmp.PixelWidth+xx;break;}
   }
   Point clear=w.PointToScreen(new Point(1,1));Point solid=w.PointToScreen(new Point(opaque%bmp.PixelWidth+.5,opaque/bmp.PixelWidth+.5));
   IntPtr handle=new WindowInteropHelper(w).Handle;int emptyHit=NativeHit(handle,clear),solidHit=NativeHit(handle,solid);
   results.Add(new{dog=w.Dog.Id,state=w.Dog.State,story_stage=Life.StoryStage,visible=w.IsVisible,topmost=w.Topmost,taskbar=w.ShowInTaskbar,width=w.Width,height=w.Height,blank_hit=emptyHit,opaque_hit=solidHit,pixel_format=w.Art.Frame(w.Dog).Format.ToString()});
  }
  File.WriteAllText(Path.Combine(dir,"window-check-"+(Life.Duo=="story"?"story-"+Life.StoryStage:Windows[0].Dog.State)+".json"),Json.Serialize(results));
 }
 [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
 static int NativeHit(IntPtr h,Point p){long value=((long)(ushort)(int)p.Y)*65536+(ushort)(int)p.X;return SendMessage(h,0x84,IntPtr.Zero,new IntPtr(value)).ToInt32();}
 static void Save(){try{File.WriteAllText(Path.Combine(Root,"settings.json"),Json.Serialize(Settings),new System.Text.UTF8Encoding(false));}catch(Exception e){Log(e.Message);}}
 static void Shutdown(){Log("STOP");if(Timer!=null)Timer.Stop();if(App!=null)App.Shutdown();}
 static void Size(double size){Settings.Size=size;foreach(var d in Life.Dogs){Life.Clamp(d);}Save();}
 static Forms.ToolStripMenuItem Item(string text,Action action){var i=new Forms.ToolStripMenuItem(text);i.Click+=(s,e)=>App.Dispatcher.Invoke(action);return i;}
 static Forms.ContextMenuStrip TrayMenu(){
  var m=new Forms.ContextMenuStrip();m.Items.Add(Item("喂两只狗吃饭",()=>Life.Feed()));m.Items.Add(Item("一起追逐",()=>Life.StartDuo("chase")));m.Items.Add(Item("玩球",()=>Life.StartDuo("ball")));m.Items.Add(Item("一起坐下",()=>Life.Both("sit",20)));m.Items.Add(Item("睡觉",()=>Life.Both("sleep",120)));
  m.Items.Add(Item("黑柴翻肚皮睡觉",()=>Life.BellySleep()));m.Items.Add(Item("黄柴招惹黑柴 · 完整小剧场",()=>Life.StartStory(false)));
  m.Items.Add(new Forms.ToolStripSeparator());m.Items.Add(Item("暂停 / 继续",()=>{Life.Paused=!Life.Paused;Log("paused="+Life.Paused);}));
  var quiet=Item("安静模式",()=>{Settings.Quiet=!Settings.Quiet;Life.Both("idle",8);Save();});quiet.CheckOnClick=true;quiet.Checked=Settings.Quiet;m.Items.Add(quiet);
  var follow=Item("跟随鼠标",()=>{Settings.FollowMouse=!Settings.FollowMouse;Save();});follow.CheckOnClick=true;follow.Checked=Settings.FollowMouse;m.Items.Add(follow);
  var auto=Item("自动生活",()=>{Settings.AutoLife=!Settings.AutoLife;Save();});auto.CheckOnClick=true;auto.Checked=Settings.AutoLife;m.Items.Add(auto);
  var sizes=new Forms.ToolStripMenuItem("宠物大小");sizes.DropDownItems.Add(Item("小",()=>Size(.75)));sizes.DropDownItems.Add(Item("中",()=>Size(1)));sizes.DropDownItems.Add(Item("大",()=>Size(1.3)));m.Items.Add(sizes);
  m.Items.Add(Item("回到屏幕底部",()=>{Life.StopDuo();for(int n=0;n<2;n++){var d=Life.Dogs[n];d.X=Life.Width*(.60+n*.16);d.Y=Life.Height-d.Height(Settings)-4;Life.Clamp(d);d.Act("idle",6);}}));
  m.Items.Add(Item("打开使用说明",()=>System.Diagnostics.Process.Start(Path.Combine(Root,"使用说明.html"))));m.Items.Add(new Forms.ToolStripSeparator());m.Items.Add(Item("退出双柴",()=>Shutdown()));return m;
 }
 static MenuItem WpfItem(string text,Action action){var i=new MenuItem{Header=text};i.Click+=(s,e)=>action();return i;}
 static void ShowMenu(PetWindow w){
  var d=w.Dog;var m=new ContextMenu();m.Items.Add(new MenuItem{Header=d.Name,IsEnabled=false});
  m.Items.Add(WpfItem("摸摸",()=>Life.Pet(d)));m.Items.Add(WpfItem("喂食",()=>{Life.StopDuo();d.Hunger=0;d.Act("eat",16);}));
  m.Items.Add(WpfItem("坐下",()=>{Life.StopDuo();d.Act("sit",20);}));m.Items.Add(WpfItem("睡一会儿",()=>{Life.StopDuo();d.Act("sleep",120);}));
  if(d.Id=="black")m.Items.Add(WpfItem("翻肚皮睡觉",()=>Life.BellySleep()));
  m.Items.Add(WpfItem("黄柴招惹黑柴 · 完整小剧场",()=>Life.StartStory(false)));
  m.Items.Add(new Separator());m.Items.Add(WpfItem("两只一起追逐",()=>Life.StartDuo("chase")));m.Items.Add(WpfItem("两只一起玩球",()=>Life.StartDuo("ball")));m.Items.Add(WpfItem("两只一起吃饭",()=>Life.Feed()));
  m.Items.Add(WpfItem("暂停 / 继续",()=>Life.Paused=!Life.Paused));m.Items.Add(WpfItem("退出双柴",()=>Shutdown()));w.ContextMenu=m;m.IsOpen=true;
 }
 static int SelfTest(bool includeArt=true){
  var checks=new List<string>();Action<bool,string> check=(v,n)=>{if(!v)throw new Exception(n);checks.Add(n);};
  try{
   var s=new Settings();var l=new Life(s,42,1920,1040);check(l.Dogs[0].Width(s)>l.Dogs[1].Width(s),"black is 12 percent larger");
   var states=new HashSet<string>();for(int i=0;i<180000;i++){l.Update(.05,960,600);foreach(var d in l.Dogs){states.Add(d.State);checkFinite(d);if(d.X<0||d.X+d.Width(s)>l.Width+.001||d.Y<0||d.Y+d.Height(s)>l.Height+.001)throw new Exception("boundary failure");}}
   check(states.Contains("walk")&&states.Contains("run")&&states.Contains("sleep")&&states.Contains("play"),"autonomous states exercised");check(true,"9000 seconds simulation stays inside work area");
   l.Feed();check(l.Dogs.All(d=>d.State=="eat"&&d.Hunger==0),"feeding both dogs");l.StartDuo("chase");double x=l.Dogs[0].X;for(int i=0;i<100;i++)l.Update(.05,0,0);check(Math.Abs(l.Dogs[0].X-x)>1,"chase actually moves");
   l.StartDuo("ball");check(l.BallVisible,"play has visible ball");l.Both("sleep",20);check(!l.BallVisible&&l.Duo=="","sleep cancels coordinated play");
   l.Paused=true;double t=l.Dogs[0].Time,energy=l.Dogs[0].Energy;for(int i=0;i<100;i++)l.Update(.05,0,0);check(l.Dogs[0].Time==t&&l.Dogs[0].Energy==energy,"pause freezes time movement and needs");
   l.Paused=false;s.Size=1.7;l.Width=800;l.Height=600;foreach(var d in l.Dogs){d.X=99999;d.Y=-20;l.Clamp(d);}check(l.Dogs.All(d=>d.X+d.Width(s)<=800&&d.Y>=0),"resize clamps pets to area");
   check(Json.Deserialize<Settings>(Json.Serialize(s)).BlackRatio==1.12,"settings round trip");
   var story=new Life(new Settings(),18,1920,1040);story.StartStory(false);var stages=new List<int>();
   for(int i=0;i<2500&&story.Duo=="story";i++){if(stages.Count==0||stages.Last()!=story.StoryStage)stages.Add(story.StoryStage);story.Update(.05,0,0);foreach(var d in story.Dogs){checkFinite(d);if(d.X<0||d.X+d.Width(story.Settings)>1920.01||d.Y<0||d.Y+d.Height(story.Settings)>1040.01)throw new Exception("story boundary failure");}}
   check(String.Join(",",stages)=="0,1,2,3,4,5,6"&&story.Duo=="","story sleep wake approach tease mock bite tussle settle order");
   story.StartStory(false);story.Paused=true;double stageTime=story.StageRemaining;story.Update(.1,0,0);check(story.StageRemaining==stageTime,"pause freezes story stage");story.Paused=false;story.Pet(story.Dogs[1]);check(story.Duo==""&&story.Dogs[0].State=="idle","petting interrupts story without leaving partner biting");
   story.Dogs[0].Act("belly",30);story.Dogs[1].Act("sleep",.01);story.Update(.05,0,0);check(story.Duo=="story"&&story.StoryStage==1,"golden dog waking triggers tease when black sleeps belly up");
   if(includeArt)foreach(var dog in new[]{"black","red"}){var art=new Art(Root,dog);check(art.Frames.Count==Art.States.Length&&art.Frames.All(k=>k.Value.Count==4),dog+" has all 11 states and 4 frames each");}
   string report=Json.Serialize(new{ok=true,checks=checks,states=states.ToArray()});Directory.CreateDirectory(Path.Combine(Root,"qa"));File.WriteAllText(Path.Combine(Root,"qa",includeArt?"runtime-tests.json":"core-tests.json"),report);Console.WriteLine(report);return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}
 }
 static void checkFinite(Dog d){if(Double.IsNaN(d.X)||Double.IsInfinity(d.X)||Double.IsNaN(d.Y)||Double.IsInfinity(d.Y))throw new Exception("non-finite position");}
 static int ExportStory(){
  var life=new Life(new Settings{AutoLife=false},42,1000,420);life.Dogs[0].X=100;life.Dogs[1].X=730;life.StartStory(false);
  var records=new List<object>();double time=0;
  for(int n=0;n<900;n++){
   records.Add(new{time=time,stage=life.StoryStage,dogs=life.Dogs.Select(d=>new{id=d.Id,state=d.State,x=d.X,y=d.Y,width=d.Width(life.Settings),height=d.Height(life.Settings),facing=d.Facing,frame=Art.FrameIndex(d,4)}).ToArray()});
   if(life.Duo==""&&n>30)break;life.Update(.1,0,0);time+=.1;
  }
  Directory.CreateDirectory(Path.Combine(Root,"qa"));File.WriteAllText(Path.Combine(Root,"qa","story-timeline.json"),Json.Serialize(new{width=1000,height=420,frame_ms=100,records=records}));return 0;
 }
}
}
