using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using XiaoheiDesktop;
public static class UiSmokeTests {
 static int count;
 static void Check(bool b,string m){count++;if(!b)throw new Exception(m);}
 static void Pump(){var f=new DispatcherFrame();Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background,new Action(delegate{f.Continue=false;}));Dispatcher.PushFrame(f);}
 static object Get(PetWindow pet,string name){return typeof(PetWindow).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(pet);}
 static void Set(PetWindow pet,string name,object value){typeof(PetWindow).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(pet,value);}
 static PocketWindow LocalTestPocket(PetWindow pet) {
  var result = new PocketWindow(pet);
  Func<System.Threading.Tasks.Task<WeatherArea>> fake = delegate { throw new LocationUnavailable("测试设备未开启定位"); };
  typeof(PocketWindow).GetField("readWeatherArea",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(result,fake);
  return result;
 }
 static void Animate(PetWindow pet){typeof(PetWindow).GetMethod("Animate",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(pet,new object[]{null,EventArgs.Empty});}
 static void CheckDragStride(PetWindow pet) {
  const BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic;
  var begin=typeof(PetWindow).GetMethod("BeginPetDrag",fields);
  var move=typeof(PetWindow).GetMethod("MovePetDrag",fields);
  var end=typeof(PetWindow).GetMethod("EndPetDrag",fields);
  var frame=typeof(PetWindow).GetMethod("AnimateAt",fields);
  var gestures=(PetGestureController)Get(pet,"gestures");
  var art=pet.Art;
  var yaw=typeof(PetArt).GetField("headYaw",fields);
  var phase=typeof(PetArt).GetField("walkPhase",fields);
  var hop=typeof(PetArt).GetField("HopLift",fields);
  var transforms=((TransformGroup)art.RenderTransform).Children;
  bool rabbit=!art.HumanForm&&SpriteAtlas.Current.BoundsInHops;
  string form=art.HumanForm?"human":rabbit?"rabbit":"cat";
  double left=pet.Left,top=pet.Top,start=(double)Get(pet,"lastFrame"),now=start;
  const double dpi=1.5;
  var origin=new Point(-1330,100);
  Action<double,double> drag=(x,y)=>{
   move.Invoke(pet,new object[]{origin+new Vector(x*dpi,y*dpi),dpi});
   frame.Invoke(pet,new object[]{now+=.04});
  };
  try {
   gestures.Down(now,false,false,art.HumanForm);
   begin.Invoke(pet,new object[]{origin});
   drag(4,0);
   Check(!(bool)Get(pet,"dragging")&&Math.Abs(pet.Left-left)<.01,"Small motion preserves tap for "+form);
   drag(1,-16);
   Check(pet.ActiveAnimation=="waiting"&&!art.Walking&&transforms.OfType<TranslateTransform>().Single().Y<0,"Vertical pickup for "+form);
   double x=1;
   foreach(int sign in new[]{1,-1}){
    double peak=0,firstPhase=(double)phase.GetValue(art);
    for(int i=0;i<20;i++){
     x+=4*sign;drag(x,-16);
     peak=Math.Max(peak,(double)hop.GetValue(art));
    }
    Check(pet.ActiveAnimation==(sign>0?"running-right":"running-left")&&art.Walking&&art.AnimationElapsed>.7,
      "Sustained directional drag and reversal for "+form);
    Check(Math.Abs(pet.Left-left-x)<1&&Math.Abs(pet.Top-top+16)<1&&transforms.OfType<RotateTransform>().Single().Angle==0,
      "Pointer owns window position with no carried wobble for "+form);
    if(art.HumanForm)Check(sign*(double)yaw.GetValue(art)>.9&&Math.Abs((double)phase.GetValue(art)-firstPhase)>.001,"Human eyes and strides follow the drag");
    Check(rabbit?peak>.05:peak==0,"Only the rabbit bounds while dragging "+form);
   }
   drag(x+1,-16);
   Check(pet.ActiveAnimation=="running-left","One-pixel jitter cannot flip "+form);
   frame.Invoke(pet,new object[]{now+=.18});
   Check(!art.Walking&&pet.ActiveAnimation=="waiting"&&(double)hop.GetValue(art)==0,"Paused drag returns to pickup for "+form);
   drag(x+20,-16);
   Check(gestures.Up(now).Kind==PetGestureKind.None,"Dragging does not fire a tap for "+form);
   end.Invoke(pet,null);
   frame.Invoke(pet,new object[]{now+=.04});
   Check(!art.Walking&&!pet.ActiveAnimation.StartsWith("running-")&&(double)hop.GetValue(art)==0,"Release ends directional drag for "+form);
  }finally{
   gestures.Cancel();end.Invoke(pet,null);
   pet.Left=left;pet.Top=top;
   Set(pet,"lastFrame",start);Set(pet,"landedAt",Double.NegativeInfinity);
   art.Clock=start;
  }
 }
 static Rect PaintedBounds(PetWindow pet){
  var content=(Grid)pet.Content;
  var overlays=content.Children.Cast<UIElement>().Where(c=>c!=pet.Art).ToDictionary(c=>c,c=>c.Visibility);
  try{
   foreach(var item in overlays)item.Key.Visibility=Visibility.Collapsed;
   pet.Art.InvalidateVisual();pet.UpdateLayout();
   int w=(int)Math.Ceiling(content.ActualWidth),h=(int)Math.Ceiling(content.ActualHeight);
   var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
   bitmap.Render(content);byte[] pixels=new byte[w*h*4];bitmap.CopyPixels(pixels,w*4,0);
   int left=w,right=-1,top=h,bottom=-1;
   for(int y=0;y<h;y++)for(int x=0;x<w;x++){
    if(pixels[4*(y*w+x)+3]<96)continue;
    left=Math.Min(left,x);right=Math.Max(right,x);top=Math.Min(top,y);bottom=Math.Max(bottom,y);
   }
   if(right<left)throw new Exception("No visible pet pixels in the desktop window");
   return new Rect(left,top,right+1-left,bottom+1-top);
  }finally{foreach(var item in overlays)item.Key.Visibility=item.Value;}
 }
 static void CheckHumanStride(PetWindow pet,Rect standing,double scale){
  var art=pet.Art;
  var fields=BindingFlags.Instance|BindingFlags.NonPublic;
  var update=typeof(PetArt).GetMethod("UpdateHumanMotion",fields);
  var phase=typeof(PetArt).GetField("walkPhase",fields);
  var yaw=typeof(PetArt).GetField("headYaw",fields);
  var lead=typeof(PetArt).GetField("lookAhead",fields);
  art.TrackGaze=false;
  double h=art.SpriteBounds().Height;
  foreach(double speed in new[]{.42,-.95}) {
   bool bounds=true,cycle=true;
   art.Animation=speed>0?"running-right":"running-left";
   for(int n=0;n<45;n++){
    double last=(double)phase.GetValue(art);
    update.Invoke(art,new object[]{h*speed/30,1d/30,false,true,Math.Sign(speed)*1d,0d});
    if(n==0)Check(Math.Sign(speed)*(double)lead.GetValue(art)>.9&&Math.Abs((double)yaw.GetValue(art))<.9,
     "Eyes lead the head at start and on reversal at "+scale);
    var pose=PaintedBounds(pet);
    bounds &= pose.Left>0 && pose.Right<pet.Width && pose.Top>0 && pose.Bottom<pet.Height
       && Math.Abs(pose.Bottom-standing.Bottom)<h*.042+1 && pose.Height>standing.Height*.94;
    double step=((double)phase.GetValue(art)-last+1)%1;
    if(n>0)cycle &= step>0 && step<=1.921/30;
   }
   Check(bounds,"Walking and chasing stay inside the viewport near the floor at "+scale+" speed "+speed);
   Check(cycle,"Both strides track movement with bounded cadence at "+scale+" speed "+speed);
   var preview=new PetArt();preview.CopyStateFrom(art);
   Check((double)phase.GetValue(preview)==(double)phase.GetValue(art),"Preview matches feet of live pet");
   Check(Math.Sign(speed)*(double)yaw.GetValue(art)>.97&&
    (double)yaw.GetValue(preview)==(double)yaw.GetValue(art)&&
    (double)lead.GetValue(preview)==(double)lead.GetValue(art),"Head faces the walk direction in both views at "+scale);
  }
  for(int n=0;n<10;n++)update.Invoke(art,new object[]{0d,1d/30,false,false,0d,0d});
  art.Animation="idle";
  Check(Math.Abs(PaintedBounds(pet).Height-standing.Height)<2,"Walk settles back into idle");
  art.TrackGaze=true;
  foreach(double x in new[]{.34,-.34}){
   art.GazeX=x;
   for(int n=0;n<16;n++)update.Invoke(art,new object[]{0d,1d/30,false,false,0d,0d});
   double angle=Math.Sign(x)*(double)yaw.GetValue(art);
   Check(angle>.70&&angle<.8,"Hover follows both sides without a full walking turn at "+scale);
  }
  art.TrackGaze=false;art.GazeX=0;
  for(int n=0;n<20;n++)update.Invoke(art,new object[]{0d,1d/30,false,false,0d,0d});
  Check((double)yaw.GetValue(art)==0&&(double)lead.GetValue(art)==0,"Head returns to center after hover at "+scale);
 }
 // The two solid ovals must remain distinct even when the far eye narrows.
 // Use the live WPF visual so this also checks layer order and occlusion.
 static void CheckInkEyes(){
  var p=new PetArt{Width=384,Height=416,Clock=.4,Animation="idle",TrackGaze=true};
  p.SetHumanForm(true,false);
  p.Measure(new Size(384,416));p.Arrange(new Rect(0,0,384,416));
  var fields=BindingFlags.Instance|BindingFlags.NonPublic;
  var yaw=typeof(PetArt).GetField("headYaw",fields);
  var lead=typeof(PetArt).GetField("lookAhead",fields);
  foreach(double turn in new[]{-1d,-.72,-.33,0,.33,.72,1d}){
   yaw.SetValue(p,turn);lead.SetValue(p,turn);
   foreach(int blink in new[]{0,1}){
    p.Blink=blink;p.InvalidateVisual();p.UpdateLayout();
    var image=new System.Windows.Media.Imaging.RenderTargetBitmap(384,416,96,96,PixelFormats.Pbgra32);
    image.Render(p);
    var buffer=new byte[384*160*4];
    image.CopyPixels(new Int32Rect(0,0,384,160),buffer,384*4,0);
    int runs=0;bool last=false;
    for(int x=0;x<384;x++){
     int dark=0;
     for(int y=0;y<160;y++){
      int n=4*(y*384+x);
      if(buffer[n+3]>240&&buffer[n+2]<18&&buffer[n+1]<14&&buffer[n]<18)dark++;
     }
     if(dark>3&&!last)runs++;
     last=dark>3;
    }
    Check(runs==(blink==1?0:2),"Distinct black eyes and closed lids at yaw "+turn+", blink "+blink+", visible "+runs);
   }
  }
 }
 static void CheckFormScale(PetWindow pet){
  CheckInkEyes();
  var art=pet.Art;
  foreach(double scale in new[]{.28,.36,1.0}){
   pet.SetScale(scale);pet.UpdateLayout();
   art.Animation="idle";art.AnimationElapsed=0;art.TrackGaze=false;
   var cat=PaintedBounds(pet);
   double baseline=pet.PawBaseline,center=pet.Left+pet.Width/2,catHeight=pet.Height;
   double catBottom=pet.Top+cat.Bottom;
   pet.ToggleForm();Thread.Sleep(720);Animate(pet);
   art.Animation="idle";art.AnimationElapsed=0;
   var human=PaintedBounds(pet);
   Check(human.Height/cat.Height>1.48&&human.Height/cat.Height<1.61,"Visible human is one and a half cats tall at scale "+scale);
   Check(Math.Abs(pet.Top+human.Bottom-catBottom)<=2&&Math.Abs(pet.PawBaseline-baseline)<2,"Visible feet align across forms at scale "+scale);
   Check(Math.Abs(pet.Left+pet.Width/2-center)<2&&Math.Abs(Store.Load().Scale-scale)<.001,"Changing form keeps the center and chosen size at "+scale);
   Point face=new Point(human.X+human.Width*.5,human.Y+human.Height*.18);
   Check(pet.InputHitTest(face) is PetArt,"The enlarged boy's face receives desktop mouse input");
   CheckHumanStride(pet,human,scale);
   if(scale==.36)CheckDragStride(pet);
   art.Animation="jumping";art.AnimationElapsed=.39;var jump=PaintedBounds(pet);
   Check(jump.Top>=80&&jump.Bottom<pet.ActualHeight,"A full jump clears the toolbar and fits the actual window");
   art.BeginTail();art.Clock+=2.7;art.Animation="idle";var split=PaintedBounds(pet);
   Check(split.Left>0&&split.Right<pet.ActualWidth&&split.Bottom<pet.ActualHeight,"Human tail companions stay inside the desktop at scale "+scale);
   art.CancelTail();Animate(pet);pet.ToggleForm();
   double savedTop=Store.Load().Y;
   Thread.Sleep(720);Animate(pet);pet.UpdateLayout();
   Check(Math.Abs(pet.Height-catHeight)<1&&Math.Abs(pet.Top-savedTop)<2&&Math.Abs(pet.PawBaseline-baseline)<2,"Returning to cat restores and saves the compact window at scale "+scale);
  }
 }
 static void CheckRabbitFetch(PetWindow pet,string sample) {
  double originalLeft=pet.Left;
  var previous=pet.Profile;
  var update=typeof(PetWindow).GetMethod("UpdateDesktopPlay",BindingFlags.Instance|BindingFlags.NonPublic);
  var lift=typeof(PetArt).GetField("HopLift",BindingFlags.Instance|BindingFlags.NonPublic);
  try{
   PetPack.Open(sample).Install(previous);
   CheckDragStride(pet);
   pet.TossBall();
   double start=(double)Get(pet,"gameStarted"),duration=(double)Get(pet,"outboundDuration");
   int hops=(int)Get(pet,"fetchHops");
   Check(hops>=1,"Rabbit fetch should plan a whole number of hops.");
   double period=duration/hops,launch=start+.30;
   update.Invoke(pet,new object[]{launch+.12*period,.04});
   Check(Math.Abs(pet.Left-originalLeft)<.1 && (double)lift.GetValue(pet.Art)==0,"Rabbit feet must stay put while crouching.");
   update.Invoke(pet,new object[]{launch+.46*period,.04});
   double mid=pet.Left;
   Check(Math.Abs(mid-originalLeft)>1 && (double)lift.GetValue(pet.Art)>.05,"Rabbit should move forward above the ground mid-hop.");
   update.Invoke(pet,new object[]{launch+.81*period,.04});
   double landed=pet.Left;
   update.Invoke(pet,new object[]{launch+.96*period,.04});
   Check(Math.Abs(landed-originalLeft)>Math.Abs(mid-originalLeft) && Math.Abs(pet.Left-landed)<.75 && (double)lift.GetValue(pet.Art)==0,"A rabbit should settle on its feet before its next hop. Origin/air/land/settled/lift: "+originalLeft+"/"+mid+"/"+landed+"/"+pet.Left+"/"+lift.GetValue(pet.Art));
   update.Invoke(pet,new object[]{start+20,.04});
   Check(Math.Abs(pet.Left-originalLeft)<1,"Rabbit fetch should finish back at home.");
  }finally{SpriteAtlas.Reset();pet.Left=originalLeft;pet.Save();}
 }
 static void Gesture(PetWindow pet,PetGestureKind kind){typeof(PetWindow).GetMethod("HandleGesture",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(pet,new object[]{new PetGesture(kind,false)});}
 static void Pointer(PetArt art,bool down,int clicks){
  var e=new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice,Environment.TickCount,System.Windows.Input.MouseButton.Left);
  typeof(System.Windows.Input.MouseButtonEventArgs).GetProperty("ClickCount").GetSetMethod(true).Invoke(e,new object[]{clicks});
  e.RoutedEvent=down?UIElement.MouseLeftButtonDownEvent:UIElement.MouseLeftButtonUpEvent;
  art.RaiseEvent(e);
 }
 static void CheckHumanControls(PetWindow pet,Button[] toolbar){
  var art=pet.Art;
  toolbar[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Check(pet.Pref.HumanForm && (string)toolbar[1].Tag=="御金" && (string)toolbar[2].Tag=="师父","Human toolbar exposes practice and master immediately");
  var controller=(PetGestureController)Get(pet,"gestures");
  Pointer(art,true,1);
  Check(controller.Pressed&&!(bool)Get(pet,"dragging"),"Taking mouse capture must keep a stationary press below the dragging threshold");
  Pointer(art,false,1);
  Thread.Sleep(System.Windows.Forms.SystemInformation.DoubleClickTime+65);Animate(pet);
  Check(art.HumanGreetingActive && (string)Get(pet,"pendingSound")=="human-hello","A real routed single click greets and schedules the personal introduction");
  Pointer(art,true,1);Pointer(art,false,1);Pointer(art,true,2);
  Check(!art.MetalPracticeActive,"Training does not start on the second press");
  Pointer(art,false,2);
  Check(art.MetalPracticeActive&&!art.HumanGreetingActive && Get(pet,"pendingSound")==null,"The second release replaces the wave with silent metal practice");
  art.GazeX=2;art.GazeY=-2;Animate(pet);
  Check(art.MetalPracticeActive&&art.GazeX<2&&art.GazeY> -2,"The live pointer continues to update both gaze coordinates during metal practice");
  var preview=new PetArt();preview.CopyStateFrom(art);
  Check(preview.MetalPracticeActive,"The pocket preview carries the training pose");
  art.Clock+=PetArt.MetalDuration+.05;Check(!art.HumanGestureActive,"Metal practice finishes without another click");
  Animate(pet);
  var menu=(ContextMenu)typeof(PetWindow).GetMethod("BuildContext",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(pet,null);
  menu.Items.OfType<MenuItem>().Single(i=>Equals(i.Header,"打招呼")).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
  Check(art.HumanGreetingActive,"Right-click greeting works independently of click timing");
  toolbar[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Check(art.MetalPracticeActive,"Training icon starts its named action");
  toolbar[2].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Gesture(pet,PetGestureKind.SingleTap);
  Check(art.MasterActive&&!art.HumanGestureActive && (string)Get(pet,"pendingSound")=="human-master","An incidental tap preserves the active scene with Master Wuxian");
  pet.PracticeMetal();
  toolbar[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Check(!art.HumanForm&&!art.HumanGestureActive&&!art.MasterActive&&(string)toolbar[1].Tag=="分身"&&(string)toolbar[2].Tag=="皇受","Transform returns cleanly to the original cat toolbar and pose");
  pet.PracticeMetal();Check(!art.HumanGestureActive,"A stale menu selection cannot start human actions on a cat");
  Thread.Sleep(720);Animate(pet);
  Check(pet.Height<240,"The normal cat-sized window returns after the switch animation");
 }
 static void CheckDesktopGames(PetWindow pet,ContextMenu menu){
  var update=typeof(PetWindow).GetMethod("UpdateDesktopPlay",BindingFlags.Instance|BindingFlags.NonPublic);
  var wheelEvent=new System.Windows.Input.MouseWheelEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0,120){RoutedEvent=UIElement.MouseWheelEvent};
  pet.Art.RaiseEvent(wheelEvent);
  Check(wheelEvent.Handled&&pet.OwnedWindows.Cast<Window>().Count(w=>w.Title=="桌宠的小球"&&w.IsVisible)==1,"Wheel up launches one visible toy ball");
  double start=(double)Get(pet,"gameStarted"),outbound=(double)Get(pet,"outboundDuration"),origin=pet.Left;
  string chase=(string)update.Invoke(pet,new object[]{start+.30+outbound*.80,.04});
  double atCatch=pet.Left;
  string back=(string)update.Invoke(pet,new object[]{start+.70+outbound*1.6,.04});
  Check(Math.Abs(atCatch-origin)>Math.Abs(pet.Left-origin)&&chase!=back&&chase.StartsWith("running-")&&back.StartsWith("running-"),"Pet runs toward the ball and reverses to carry it home");
  update.Invoke(pet,new object[]{start+12,.04});
  Check(Math.Abs(pet.Left-origin)<1&&!pet.OwnedWindows.Cast<Window>().Any(w=>w.Title=="桌宠的小球"),"Completed fetch returns to the original spot and removes the toy");
  menu.Items.OfType<MenuItem>().First(i=>Equals(i.Header,"跟着鼠标走")).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
  start=(double)Get(pet,"gameStarted");
  double top=pet.Top;
  Check(update.Invoke(pet,new object[]{start+4,.04})!=null&&Math.Abs(pet.Top-top)<.1&&update.Invoke(pet,new object[]{start+8.1,.04})==null,"Follow moves on a horizontal line and stops automatically after eight seconds");
  pet.TossBall();pet.StartFocus(5);
  Check(!pet.OwnedWindows.Cast<Window>().Any(w=>w.Title=="桌宠的小球"),"Starting focus dismisses the ball immediately");
  pet.TossBall();
  Check(!pet.OwnedWindows.Cast<Window>().Any(w=>w.Title=="桌宠的小球"),"A focus timer blocks a new game");
  pet.EndFocus();
 }
 static void Click(PocketWindow p,string name){var b=Find<Button>(p).First(x=>x.Content is string&&(string)x.Content==name);b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));p.UpdateLayout();Pump();}
 static System.Collections.Generic.IEnumerable<T> Find<T>(DependencyObject p) where T:DependencyObject {for(int i=0;i<VisualTreeHelper.GetChildrenCount(p);i++){var c=VisualTreeHelper.GetChild(p,i);if(c is T)yield return (T)c;foreach(var item in Find<T>(c))yield return item;}}
 [STAThread] public static void Main(string[] a){try{Run(a);}catch(Exception error){Console.Error.WriteLine("FAIL: "+error.Message);Console.Error.WriteLine(error.StackTrace);Environment.Exit(1);}}
 static void Run(string[] a){
  Environment.SetEnvironmentVariable("XIAOHEI_DATA_DIR",Path.GetFullPath(a[0]));
  Check(Path.GetFullPath(Store.Dir)==Path.GetFullPath(a[0]),"Tests use isolated data directory");
  var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};bool mutexCreated;var ipcMutex=new Mutex(true,"Local\\XiaoheiCompanionV3-"+ActionCommand.InstanceKey,out mutexCreated);Check(mutexCreated,"IPC test owns an isolated instance namespace");var signal=new EventWaitHandle(false,EventResetMode.AutoReset,"Local\\XiaoheiCompanionShowV3-"+ActionCommand.InstanceKey);var actionSignal=new EventWaitHandle(false,EventResetMode.AutoReset,"Local\\XiaoheiCompanionActionV3-"+ActionCommand.InstanceKey);
  var pet=new PetWindow(signal,actionSignal);pet.Show();Pump();pet.UpdateLayout();
  Check(pet.Pref.SoundEnabled&&Math.Abs(pet.Pref.SoundVolume-.30)<.001,"An existing settings file without sound fields gets gentle default audio");pet.SetSoundEnabled(false);
  Check(pet.IsVisible,"Pet visible");Check(!Double.IsNaN(pet.Left),"Finite location");
  var character=Find<PetArt>(pet).Single();var bounds=character.SpriteBounds();var face=character.TransformToAncestor(pet).Transform(new Point(bounds.Left+bounds.Width*.5,bounds.Top+bounds.Height*.4));var hit=pet.InputHitTest(face);Check(hit is PetArt,"Cat face must receive mouse input at small size");
  pet.SetScale(.36);pet.UpdateLayout();Check(pet.Width==190&&pet.Height<230&&Math.Abs(character.SpriteBounds().Height-320*.36)<1,"Room for quick controls retains the original small sprite height within WPF pixel rounding");
  var toolbar=(StackPanel)Get(pet,"toolbar");var visibility=(QuickToolbarVisibility)Get(pet,"toolbarVisibility");visibility.Enter();Animate(pet);pet.UpdateLayout();var quickButtons=toolbar.Children.Cast<Button>().ToArray();
  Check(quickButtons.Length==5&&quickButtons.All(x=>x.ActualWidth>=28&&x.ActualHeight>=28&&x.FontSize>=12),"Five readable quick actions have at least 28px click targets at default scale");
  Check(quickButtons.Select(x=>(string)x.Tag).SequenceEqual(new[]{"变身","分身","皇受","比丢","工具"}),"The core stories are each a single click from the floating pet");
  foreach(double scale in new[]{.28,.36,1.0}){pet.SetScale(scale);pet.UpdateLayout();bool fits=true;foreach(Button b in quickButtons){Point center=b.TransformToAncestor(pet).Transform(new Point(b.ActualWidth/2,b.ActualHeight/2));if(center.X<0||center.X>pet.ActualWidth||center.Y<0||center.Y>pet.ActualHeight||pet.InputHitTest(center)==null)fits=false;}Check(fits&&toolbar.ActualWidth<=pet.ActualWidth,"All quick buttons remain on screen and hit-testable at scale "+scale);}
  Check(quickButtons.All(x=>x.Content is Canvas)&&toolbar.VerticalAlignment==VerticalAlignment.Top,"The hover strip contains icons above the pet, with no foot labels");
  pet.SetDocked(true);var area=pet.WorkArea();Check(Math.Abs(pet.PawBaseline-area.Bottom)<=2,"Feet dock immediately above the work area edge");
  double anchor=pet.Left+pet.Width/2;pet.SetScale(.58);Check(Math.Abs(pet.PawBaseline-area.Bottom)<=2&&Math.Abs(pet.Left+pet.Width/2-anchor)<2,"Resize holds feet on taskbar and preserves center");
  pet.Top-=65;pet.FinishPetDrag();Check(!pet.Pref.DockToTaskbar,"Dragging away releases the pet");
  pet.Top=area.Bottom-pet.Height-8;pet.FinishPetDrag();Check(pet.Pref.DockToTaskbar,"Dragging near the edge snaps the pet back");
  var ctx=(ContextMenu)typeof(PetWindow).GetMethod("BuildContext",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(pet,null);
  var translateEntry=ctx.Items.OfType<MenuItem>().First();
  Check(Equals(translateEntry.Header,"随手翻译")&&!pet.TranslationShortcutActive,"Translation opens directly; global shortcut is opt-in");
  translateEntry.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));Pump();
  var translator=(TranslationWindow)Get(pet,"translator");var workArea=pet.WorkArea();
  Check(translator.IsVisible && workArea.Contains(new Rect(translator.Left,translator.Top,translator.Width,translator.Height)),"Float inside work area");
  pet.OpenTranslation();Pump();
  Check(ReferenceEquals(translator,Get(pet,"translator")),"Only one translation window");
  translator.Close();Pump();Check(Get(pet,"translator")==null,"Closing releases the editor");
  CheckDesktopGames(pet,ctx);
  CheckDragStride(pet);
  CheckRabbitFetch(pet,a[1]);
  var sizeItem=ctx.Items.OfType<MenuItem>().Single(i=>Equals(i.Header,"桌宠大小"));var box=(StackPanel)((MenuItem)sizeItem.Items[0]).Header;
  var scaleSlider=box.Children.OfType<Slider>().Single();scaleSlider.Value=.4;Check(Math.Abs(pet.Pref.Scale-.4)<.001,"Context slider resizes the actual pet");
  CheckFormScale(pet);
  pet.SetScale(.36);int initialPets=pet.Companion.Pets;Gesture(pet,PetGestureKind.SingleTap);string firstTap=pet.ActiveAnimation;Gesture(pet,PetGestureKind.SingleTap);Check(firstTap!=pet.ActiveAnimation&&pet.Companion.Pets==initialPets+1,"Direct single taps vary their response while preserving existing affection and counter cooldowns");
  Gesture(pet,PetGestureKind.DoubleTap);Check(pet.ActiveAnimation=="jumping","Double click starts the genuine jump without opening a pocket");Gesture(pet,PetGestureKind.Hold);Check(pet.ActiveAnimation=="waiting","A stationary hold gives a gentle waiting response");
  var controller=(PetGestureController)Get(pet,"gestures");controller.Down(0,false,false);controller.Up(.01);pet.PlayAnimation("review",null);Check(controller.Tick(100).Kind==PetGestureKind.None,"Explicit animation calls cancel delayed single taps before they can overwrite the requested state");
  quickButtons[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Check(pet.Pref.HumanForm&&Store.Load().HumanForm,"One click switches form and stores the choice");
  quickButtons[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Check(!pet.Pref.HumanForm,"A second click restores the cat");
  CheckHumanControls(pet,quickButtons);
  quickButtons[3].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump();Check(pet.OwnedWindows.OfType<GuestPlayWindow>().Any(w=>w.Title.Contains("比丢")),"Bidiu arrives from the floating pet");pet.StopGuestPlay();
  pet.QuickRun();Check(pet.ActiveAnimation=="running-left"||pet.ActiveAnimation=="running-right","Run starts the actual directional animation");
  visibility.Leave(-2);Set(pet,"hovered",false);Set(pet,"animationUntil",-1.0);Set(pet,"nextExpression",-1.0);DateTime lastHuman=DateTime.UtcNow.AddMinutes(-1);Set(pet,"lastInteraction",lastHuman);pet.Pref.AutoExpressions=true;pet.Pref.Quiet=false;Animate(pet);string ambient=pet.ActiveAnimation;
  Check(ambient!="idle"&&(DateTime)Get(pet,"lastInteraction")==lastHuman,"Idle variation starts by itself without falsely resetting the human inactivity clock");
  Check(Math.Abs((double)Get(pet,"animationUntil")-(double)Get(pet,"stateStarted")-SpriteTimeline.DurationMs(ambient)/1000.0/pet.Profile.animationSpeed)<.01,"An automatic response lasts exactly one native cycle before returning to idle");
  Set(pet,"animationUntil",-1.0);Set(pet,"nextExpression",-1.0);Animate(pet);Check(pet.ActiveAnimation!=ambient,"Consecutive automatic responses choose different friendly animations");
  pet.Pref.Quiet=true;Set(pet,"animationUntil",-1.0);Set(pet,"nextExpression",-1.0);Animate(pet);Check(pet.ActiveAnimation=="idle","Quiet mode suppresses automatic reactions");pet.Pref.Quiet=false;
  pet.Timer.Start(DateTime.UtcNow);Animate(pet);Check(pet.ActiveAnimation=="running","A running focus timer automatically uses the genuine working animation");Set(pet,"lastInteraction",DateTime.UtcNow.AddMinutes(-10));typeof(PetWindow).GetMethod("Tick",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(pet,new object[]{null,EventArgs.Empty});Check(!pet.Companion.Sleeping,"A focus session cannot fall asleep because of the inactivity timer");pet.Timer.Reset(25);
  pet.Sleep();Set(pet,"nextExpression",-1.0);Animate(pet);Check(pet.Companion.Sleeping&&pet.ActiveAnimation=="idle","Rest overrides ambient actions");
  pet.Sleep();Check(!pet.Companion.Sleeping,"The rest action can wake the pet");
  pet.Companion.Sleeping=true;Set(pet,"autoSleeping",true);Animate(pet);pet.Sleep();Check(!pet.Companion.Sleeping&&!(bool)Get(pet,"autoSleeping"),"The wake action wakes an automatic idle nap on its first click");
  Check(Find<TextBlock>(pet).First().FontSize>=12,"Small pet retains readable bubble text");
  var preview=new PetArt{Width=400,Height=320,Clock=1.5};preview.Measure(new Size(400,320));preview.Arrange(new Rect(0,0,400,320));preview.UpdateLayout();
  var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap(400,320,96,96,PixelFormats.Pbgra32);bitmap.Render(preview);byte[] px=new byte[400*320*4];bitmap.CopyPixels(px,400*4,0);
  Check(SpriteAtlas.Current!=null,"Embedded genuine AI sprite atlas loads without external asset files");
  int opaque=0;for(int pixel=3;pixel<px.Length;pixel+=4)if(px[pixel]>250)opaque++;Check(opaque>18000,"Native sprite renders with a substantial intact silhouette");
  var spriteBounds=preview.SpriteBounds();Check(preview.IsHeyxiu(new Point(spriteBounds.Right-15,spriteBounds.Bottom-15))&&!preview.IsHeyxiu(new Point(200,130)),"Sprite buddy retains its own interaction target");
  typeof(PetWindow).GetMethod("HandleGesture",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(pet,new object[]{new PetGesture(PetGestureKind.SingleTap,true)});
  Check(pet.Art.HeadNapActive&&pet.OwnedWindows.OfType<GuestPlayWindow>().Count()==0,"A direct tap on the foot buddy starts the head nap");
  double napStart=pet.Art.Clock;pet.Art.Clock=napStart+2;
  var napBounds=pet.Art.SpriteBounds();
  Check(pet.Art.IsHeyxiu(new Point(napBounds.X+napBounds.Width*.52,napBounds.Y+napBounds.Height*.08))&&!pet.Art.IsHeyxiu(new Point(napBounds.Right-8,napBounds.Bottom-8)),"A perched buddy has moved its tap target away from the foot");
  var napPaint=PaintedBounds(pet);Check(napPaint.Top>79 && napPaint.Bottom<=pet.Height,"The head-riding buddy fits below the toolbar");
  preview.CopyStateFrom(pet.Art);Check(preview.HeadNapActive,"The pocket preview copies the nap phase");
  pet.HeadNap();pet.Art.Clock+=1.5;Check(!pet.Art.HeadNapActive,"A second tap on the perched buddy wakes it and shortens the nap");
  pet.HeadNap();pet.StartFocus(1);Check(!pet.Art.HeadNapActive,"Starting focus cancels a nap before work begins");pet.EndFocus();pet.Timer.Reset(25);
  pet.HeadNap();pet.SplitTail();Check(pet.Art.TailActive&&!pet.Art.HeadNapActive,"Tail splitting replaces the head nap cleanly");pet.Art.CancelTail();
  preview.Clock+=8;Check(!preview.HeadNapActive,"The buddy returns without a second click");
  Animate(pet);
  foreach(string state in SpriteTimeline.States){preview.Animation=state;preview.AnimationElapsed=.4;preview.InvalidateVisual();preview.UpdateLayout();bitmap.Render(preview);}Check(true,"All nine genuine animation states render safely");
  pet.Pref.Roaming=true;typeof(PetWindow).GetField("hovered",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(pet,false);pet.PlayAnimation("waving",null);typeof(PetWindow).GetMethod("Animate",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(pet,new object[]{null,EventArgs.Empty});Check(pet.Art.Animation=="waving","Explicit actions take priority over automatic roaming while the pocket is closed");pet.Pref.Roaming=false;
  pet.OpenPocket();
  var roamPocket=(PocketWindow)Get(pet,"pocket");
  var launch=Find<Button>(roamPocket).Single(b=>System.Windows.Automation.AutomationProperties.GetName(b)=="随手翻译");
  launch.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump();
  var fromPocket=(TranslationWindow)Get(pet,"translator");
  Check(fromPocket.IsVisible && !ReferenceEquals(fromPocket,translator),"New pocket entry opens a fresh editor");
  fromPocket.Close();
  pet.ToggleForm();Pump();
  Check(Find<Button>(roamPocket).Any(b=>System.Windows.Automation.AutomationProperties.GetName(b)=="御金练习"),"Switching in the pocket reveals human actions");
  pet.ToggleForm();Pump();
  Check(!Find<Button>(roamPocket).Any(b=>System.Windows.Automation.AutomationProperties.GetName(b)=="御金练习"),"Switching back updates the pocket");
  pet.Art.Clock+=1.0;pet.Art.SetHumanForm(false,false);
  Set(pet,"roamTime",15.0);Set(pet,"animationUntil",-1.0);
  pet.ToggleRoam();
  Check(!roamPocket.IsVisible && (double)Get(pet,"roamTime")==0,"Enabling walks closes the saved pocket and starts a fresh walk");
  Set(pet,"hovered",true);Animate(pet);
  Check(!pet.Art.Walking && (double)Get(pet,"roamTime")==0,"Time spent hovering does not consume the first walk");
  Set(pet,"hovered",false);Animate(pet);
  Check(pet.Art.Walking,"Moving the pointer away starts the first walk immediately");
  pet.ToggleRoam();Animate(pet);Check(!pet.Art.Walking,"Turning walks off stops the pet in place");
  pet.OpenPocket();
  Check(Find<CheckBox>(roamPocket).Single(c=>(string)c.Content=="让小黑在附近散步").IsChecked==false,"Stopping from the context menu is reflected in the re-opened pocket");
  roamPocket.Close();
  typeof(PetWindow).GetField("dragging",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(pet,true);typeof(PetWindow).GetField("pressing",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(pet,true);pet.Art.RaiseEvent(new System.Windows.Input.MouseEventArgs(System.Windows.Input.Mouse.PrimaryDevice,Environment.TickCount){RoutedEvent=System.Windows.Input.Mouse.LostMouseCaptureEvent});Check(!(bool)typeof(PetWindow).GetField("dragging",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(pet),"Losing mouse capture clears drag animation instead of leaving the pet running forever");
  var p=LocalTestPocket(pet);p.Show();p.UpdateLayout();Pump();
  var allMoves=Find<Expander>(p).Single();Check(!allMoves.IsExpanded,"Extra animations start folded away");allMoves.IsExpanded=true;p.UpdateLayout();Pump();Click(p,"向右跑");Check(pet.ActiveAnimation=="running-right","Expanded running button selects the real directional atlas state");
  var pocketArt=Find<PetArt>(p).Single();p.RefreshAnimation(pet.Art);Check(pocketArt.Animation==pet.Art.Animation,"Workbench previews the live animation state");
  ActionCommand.FromArguments(new[]{"--action","jumping","--message","外部调用"}).Enqueue();Check(pet.ProcessPendingCommands()==1&&pet.ActiveAnimation=="jumping","A queued external action reaches the running WPF pet");
  var invocation=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo{FileName=typeof(PetWindow).Assembly.Location,Arguments="--action waving --message IPC-test",UseShellExecute=false,CreateNoWindow=true});Check(invocation.WaitForExit(3000)&&invocation.ExitCode==0,"A second executable invocation attaches to the isolated running instance and exits");invocation.Dispose();Check(actionSignal.WaitOne(500),"The second invocation signals the live named IPC event");Check(pet.ProcessPendingCommands()==1&&pet.ActiveAnimation=="waving","Cross-process CLI invocation changes the existing pet animation");
  for(int n=0;n<33;n++)ActionCommand.FromArguments(new[]{"--action",n==32?"waiting":"waving"}).Enqueue();actionSignal.Set();var timerTick=typeof(PetWindow).GetMethod("Tick",BindingFlags.Instance|BindingFlags.NonPublic);timerTick.Invoke(pet,new object[]{null,EventArgs.Empty});Check(ActionCommand.HasPending,"A burst retains the request beyond the bounded 32-command batch");timerTick.Invoke(pet,new object[]{null,EventArgs.Empty});Check(!ActionCommand.HasPending&&pet.ActiveAnimation=="waiting","A subsequent tick drains the rest even when IPC signals coalesce");
  pet.SetWater(12,false);Click(p,"小工具");Check(Find<TextBlock>(p).Any(x=>x.Text=="25:00"),"Tools displayed");Check(Find<ComboBox>(p).Any(x=>x.SelectedItem is string&&(string)x.SelectedItem=="每 12 分钟"),"Imported non-preset water intervals display truthfully rather than showing off");
  Click(p,"45 分钟");Check(pet.Timer.Display=="45:00","Preset actually sets timer");
  var minutesBox=Find<TextBox>(p).Single(x=>System.Windows.Automation.AutomationProperties.GetName(x)=="自定义专注分钟");
  minutesBox.Text="181";Click(p,"开始陪伴");Check(!pet.Timer.Running,"Custom minutes outside the range cannot start focus");
  minutesBox.Text="17";Click(p,"开始陪伴");var focusBadge=(Button)Get(pet,"focusBadge");
  Check(pet.Timer.Running&&pet.Timer.SelectedMinutes==17&&focusBadge.Visibility==Visibility.Visible&&focusBadge.Content.ToString().Contains("17:00"),"A custom session starts immediately and renders on the desktop pet");
  Check(Store.Load().FocusDeadlineTicks==pet.Timer.Deadline.Value.Ticks,"Session deadline is durable at start");
  Click(p,"暂停");Check(pet.FocusPaused&&Store.Load().FocusPausedTicks>0&&focusBadge.Content.ToString().Contains("暂停"),"Pause persists exact remaining time and updates the badge");
  Click(p,"继续陪伴");Check(pet.Timer.Running&&!pet.FocusPaused,"Resume starts the remaining duration");Click(p,"结束本轮");Check(!pet.Timer.Running&&!pet.FocusPaused&&focusBadge.Visibility==Visibility.Collapsed&&Store.Load().FocusDeadlineTicks==0,"Ending clears the floating countdown and saved deadline");
  Click(p,"45 分钟");
  var wx=WeatherLookup.Fetch("北京",delegate(string url){return url.Contains("geocoding-api")?"{\"results\":[{\"name\":\"北京\",\"latitude\":39.9,\"longitude\":116.4,\"country\":\"中国\"}]}":"{\"current\":{\"time\":\"2026-11-20T12:30\",\"temperature_2m\":7.3,\"weather_code\":61}}";},DateTime.UtcNow);
  WeatherLookup.Remember(wx);Check(WeatherLookup.Last().Summary.Contains("小雨")&&wx.Fresh(DateTime.UtcNow)&&!wx.Fresh(DateTime.UtcNow.AddMinutes(21)),"Weather readings decode current fields, persist and expire");
  bool missing=false;try{WeatherLookup.Fetch("不存在",url=>"{}",DateTime.UtcNow);}catch(ArgumentException){missing=true;}Check(missing,"Missing geocoding results never display invented weather");
  var edit=Find<TextBox>(p).Single(x=>x.AcceptsReturn);edit.Text="小黑的自动保存测试\r\n中文与 newline √";p.FlushNote();Check(!p.HasUnsavedNote,"Note save reports success");Check(File.ReadAllText(Path.Combine(Store.Dir,"note.txt")).Contains("中文"),"UTF8 saved");
  Click(p,"设置");
  var soundSlider=Find<Slider>(p).Single(x=>System.Windows.Automation.AutomationProperties.GetName(x)=="音效音量");
  soundSlider.Value=0;pet.Save();Check(pet.Pref.SoundVolume==0&&Store.Load().SoundVolume==0,"Audio volume slider updates and persists");
  var soundCheck=Find<CheckBox>(p).Single(x=>Equals(x.Content,"互动音效"));
  soundCheck.IsChecked=true;Check(pet.Pref.SoundEnabled&&Store.Load().SoundEnabled,"Audio checkbox updates and persists through the normal settings UI");
  pet.Pref.Quiet=true;Animate(pet);Check(((PetAudio)Get(pet,"audio")).Suppressed,"Quiet mode immediately suppresses audio");pet.Pref.Quiet=false;
  pet.StartFocus(1);Check(((PetAudio)Get(pet,"audio")).Suppressed,"Starting focus immediately stops interaction sounds");pet.EndFocus();
  pet.SetSoundEnabled(false);pet.SetSoundVolume(.30);pet.Timer.Reset(45);
  Set(pet,"dragging",true);Animate(pet);Check(pet.ActiveAnimation=="waiting"&&((System.Windows.Media.TransformGroup)pet.Art.RenderTransform).Children.OfType<System.Windows.Media.TranslateTransform>().Single().Y<0,"Dragging has a carried pose with a gentle lift");
  Set(pet,"dragging",false);Animate(pet);Thread.Sleep(85);Animate(pet);Check(((System.Windows.Media.TransformGroup)pet.Art.RenderTransform).Children.OfType<System.Windows.Media.ScaleTransform>().Single().ScaleY<1,"Putting down the pet has a short anchored landing response");
  Thread.Sleep(450);Animate(pet);Click(p,"陪伴");Click(p,"小工具");Check(Find<TextBox>(p).Single(x=>x.AcceptsReturn).Text.Contains("中文"),"Note survives tabs");Click(p,"重置");Check(pet.Timer.Display=="45:00","Reset retains duration across tabs");
  for(int i=0;i<3;i++){Click(p,"设置");Click(p,"陪伴");Click(p,"小工具");}
  Check(p.IsVisible,"Repeated tab rebuilds safe");p.Close();
  pet.PlayAnimation("jumping",null);Check(pet.ActiveAnimation=="jumping","Jump action starts genuine generated jump row");pet.Heyxiu();Check(pet.ActiveAnimation=="waving","Buddy interaction uses a genuine animation");
  p=LocalTestPocket(pet);p.Show();Pump();Click(p,"小工具");Click(p,"重置");Check(pet.Timer.Display=="45:00","Reset retains duration after reopen");p.Close();
  pet.VisitTabby();Pump();
  var visitor=pet.OwnedWindows.OfType<GuestPlayWindow>().Single();
  var visitorButton=Find<Button>(visitor).Single();visitor.UpdateLayout();
  Check(visitor.IsVisible&&visitorButton.ActualWidth>=100&&visitorButton.ActualHeight>=80,"Tabby arrives as a separately clickable character on the desktop");
  Animate(pet);
  var gaze=typeof(PetArt).GetField("GuestLookX",BindingFlags.Instance|BindingFlags.NonPublic);
  Check(Math.Sign((double)gaze.GetValue(pet.Art))==Math.Sign(visitor.Left+visitor.Width/2-pet.Left-pet.Width/2),"Tabby draws the pet's gaze toward its real position");
  visitorButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  Check(pet.ActiveAnimation=="jumping","A leaf toss from the tabby button elicits Xiaohei's jump");
  pet.VisitBidiu();Pump();Animate(pet);
  var bidiu=pet.OwnedWindows.OfType<GuestPlayWindow>().Single();
  Check(Math.Sign((double)gaze.GetValue(pet.Art))==Math.Sign(bidiu.Left+bidiu.Width/2-pet.Left-pet.Width/2),"Bidiu uses the same position-aware gaze");
  bidiu.Close();
  Check(!(bool)typeof(PetArt).GetField("GuestAttention",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(pet.Art),"Closing a companion clears their gaze override immediately");
  pet.FindHeyxiu();Pump();
  var hiddenBuddy=pet.OwnedWindows.OfType<GuestPlayWindow>().Single();
  Check(!visitor.IsVisible&&hiddenBuddy.Title.Contains("嘿咻"),"A new game replaces the previous visitor");
  var firstSpot=new Point(hiddenBuddy.Left,hiddenBuddy.Top);
  hiddenBuddy.Interact();
  Check(new Point(hiddenBuddy.Left,hiddenBuddy.Top)!=firstSpot,"Finding the buddy changes its hiding place");
  hiddenBuddy.Interact();
  Check(pet.ActiveAnimation=="review","A rapid repeated click cannot collect two finds");
  Thread.Sleep(510);hiddenBuddy.Interact();Thread.Sleep(510);hiddenBuddy.Interact();
  Check(pet.ActiveAnimation=="jumping","Three distinct finds celebrate the completed hunt");
  pet.StopGuestPlay();Check(!hiddenBuddy.IsVisible,"Closing the game clears its owned window");
  var cueLog=new System.Collections.Generic.List<string>();
  pet.SoundCueRequested+=cueLog.Add;pet.CaptureSoundCues=true;
  if(pet.Art.HumanForm)pet.ToggleForm();
  pet.Pref.Quiet=false;pet.VisitMaster();Check(pet.Art.MasterActive,"The master enters from the desktop action");
  var dispatch=typeof(PetWindow).GetMethod("UpdateSoundCue",BindingFlags.NonPublic|BindingFlags.Instance);
  pet.ToggleForm();
  Check(!pet.Art.MasterActive && (string)Get(pet,"pendingSound")=="human-hello","Transform interrupts the visit and arms human speech");
  double due=(double)Get(pet,"soundAt");
  pet.Art.Clock=due-.01;dispatch.Invoke(pet,null);
  Check(cueLog.Count==0,"The human waits until the pose is visible");
  pet.Art.Clock=due+.01;dispatch.Invoke(pet,null);dispatch.Invoke(pet,null);
  Check(cueLog.Count==0,"The unvoiced introduction does not emit a sound event");
  pet.VisitMaster();Check((string)Get(pet,"pendingSound")=="human-master","The greeting only requests the optional spoken line");
  pet.PlayAnimation("jumping",null);Check(Get(pet,"pendingSound")==null && !pet.Art.MasterActive,"Changing action discards its old sound and pose");
  pet.ToggleForm();pet.Art.SetHumanForm(false,false);
  pet.UpdateLayout();
  var rect=pet.Art.SpriteBounds();
  Check(pet.Art.IsCatFace(new Point(rect.Left+rect.Width*.5,rect.Top+rect.Height*.43)) &&
      !pet.Art.IsCatFace(new Point(rect.Left+rect.Width*.5,rect.Top+rect.Height*.82)),"Only the cat's face has a fixed meow");
  var taps=new PetGestureController(.36);
  taps.Down(0,false,false,false,true);taps.Up(.04);
  var faceTap=taps.Tick(.46);Check(faceTap.Face && faceTap.Kind==PetGestureKind.SingleTap,"Face target survives double-tap wait");
  taps.Down(1,false,false,false,true);taps.Move(14);taps.Up(1.3);
  Check(taps.Tick(1.9).Kind==PetGestureKind.None,"Dragging a face cannot cause a meow");
  var gestureMethod=typeof(PetWindow).GetMethod("HandleGesture",BindingFlags.Instance|BindingFlags.NonPublic);
  gestureMethod.Invoke(pet,new object[]{faceTap});
  Check((string)Get(pet,"pendingSound")=="cat-answer","A face click always requests the kitten");
  pet.Art.Clock=(double)Get(pet,"soundAt")+.01;dispatch.Invoke(pet,null);
  Check(cueLog.SequenceEqual(new[]{"cat-answer"}),"One cat cue fires on the roll");
  pet.PlayAnimation("idle",null);
  var voiceMenu=(ContextMenu)typeof(PetWindow).GetMethod("BuildContext",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(pet,null);
  Check(voiceMenu.Items.OfType<MenuItem>().Any(i=>Equals(i.Header,"声音与台词")),"Right click exposes voice settings");
  voiceMenu.Items.OfType<MenuItem>().Single(i=>Equals(i.Header,"喵一声")).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
  Check((string)Get(pet,"pendingSound")=="cat-answer","Right click meow needs no tap rotation");
  pet.PlayAnimation("idle",null);
  var localAudio=(PetAudio)Get(pet,"audio");
  var audioFixture=Path.Combine(Store.Dir,"speech-fixture.wav");
  File.WriteAllBytes(audioFixture,PetAudio.BuildWave("focus-complete",1));
  localAudio.ImportClip("human-hello",audioFixture);
  localAudio.ImportClip("human-master",audioFixture);
  pet.ToggleForm();pet.Art.Clock=(double)Get(pet,"soundAt")+.01;dispatch.Invoke(pet,null);
  Check(cueLog.Last()=="human-hello","Transform emits a local intro when installed");
  pet.GreetAsHuman();Check(Get(pet,"pendingSound")==null,"Clicking during a spoken intro cannot cut it off and replay it");
  pet.VisitMaster();pet.Art.Clock=(double)Get(pet,"soundAt")+.01;dispatch.Invoke(pet,null);
  Check(cueLog.Last()=="human-master","The master interaction uses its own local recording");
  pet.PlayAnimation("idle",null);
  Thread.Sleep(1230);pet.GreetAsHuman();pet.Art.Clock=(double)Get(pet,"soundAt")+.01;dispatch.Invoke(pet,null);
  Check(cueLog.SequenceEqual(new[]{"cat-answer","human-hello","human-master","human-hello"}),"A later greeting replays the voice exactly once");
  localAudio.RestoreClip("human-hello");localAudio.RestoreClip("human-master");
  pet.ToggleForm();pet.CaptureSoundCues=false;
  pet.Art.SetHumanForm(false,false);pet.SetScale(.36);
  pet.SetDocked(false);pet.SetScale(.8);pet.Left=80;pet.Top=90;pet.Save();pet.Close();Pump();
  pet=new PetWindow(signal);pet.Show();Pump();Check(Math.Abs(pet.Pref.Scale-.8)<.001,"Scale persists");Check(Math.Abs(pet.Left-80)<1&&Math.Abs(pet.Top-90)<1,"Position persists");
  pet.SetScale(.36);pet.Left=100;pet.Top=150;double legacyBaseline=pet.PawBaseline;pet.Save();pet.Close();Pump();
  var legacy=Store.Load();legacy.HumanForm=true;legacy.LayoutVersion=3;
  Store.Write("settings.json",new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(legacy));
  pet=new PetWindow(signal);pet.Show();Pump();pet.UpdateLayout();
  Check(pet.Art.HumanForm&&Math.Abs(pet.PawBaseline-legacyBaseline)<2&&pet.Art.SpriteBounds().Height>166,"An existing free-floating human reopens taller on the saved standing line");
  pet.Close();signal.Dispose();actionSignal.Dispose();ipcMutex.ReleaseMutex();ipcMutex.Dispose();app.Shutdown();Console.WriteLine("PASS: "+count+" WPF integration assertions.");
 }
}
