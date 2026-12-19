using Avalonia.Automation;
using Avalonia.VisualTree;

sealed partial class MainWindow {
 readonly List<Border> resizeEdges=new();
 void EnableResize(){
  if(!OperatingSystem.IsWindows())return;
  CanResize=true;
  void Edge(WindowEdge edge,StandardCursorType cursor,HorizontalAlignment x,VerticalAlignment y){
   bool corner=x!=HorizontalAlignment.Stretch&&y!=VerticalAlignment.Stretch;
   var area=Add(root,new Border{Background=Brushes.Transparent,HorizontalAlignment=x,VerticalAlignment=y,
    Width=x==HorizontalAlignment.Stretch?double.NaN:corner?11:5,
    Height=y==VerticalAlignment.Stretch?double.NaN:corner?11:5,Cursor=new Cursor(cursor)});
   area.PointerPressed+=(_,e)=>{
    if(CanResize&&WindowState==WindowState.Normal&&e.GetCurrentPoint(area).Properties.IsLeftButtonPressed){
     e.Handled=true;BeginResizeDrag(edge,e);
    }
   };
   resizeEdges.Add(area);
  }
  Edge(WindowEdge.North,StandardCursorType.SizeNorthSouth,HorizontalAlignment.Stretch,VerticalAlignment.Top);
  Edge(WindowEdge.South,StandardCursorType.SizeNorthSouth,HorizontalAlignment.Stretch,VerticalAlignment.Bottom);
  Edge(WindowEdge.West,StandardCursorType.SizeWestEast,HorizontalAlignment.Left,VerticalAlignment.Stretch);
  Edge(WindowEdge.East,StandardCursorType.SizeWestEast,HorizontalAlignment.Right,VerticalAlignment.Stretch);
  Edge(WindowEdge.NorthWest,StandardCursorType.TopLeftCorner,HorizontalAlignment.Left,VerticalAlignment.Top);
  Edge(WindowEdge.NorthEast,StandardCursorType.TopRightCorner,HorizontalAlignment.Right,VerticalAlignment.Top);
  Edge(WindowEdge.SouthWest,StandardCursorType.BottomLeftCorner,HorizontalAlignment.Left,VerticalAlignment.Bottom);
  Edge(WindowEdge.SouthEast,StandardCursorType.BottomRightCorner,HorizontalAlignment.Right,VerticalAlignment.Bottom);
  void Sync(){
   foreach(var edge in resizeEdges)edge.IsVisible=WindowState==WindowState.Normal;
   buttons["max"].Content=WindowState==WindowState.Maximized?"❐":"□";
  }
  PropertyChanged+=(_,e)=>{if(e.Property==WindowStateProperty)Sync();};Sync();
 }

 readonly ScrollBar stripScroll=new(){Orientation=Orientation.Vertical,Minimum=0,SmallChange=1,IsVisible=false,Width=12,AllowAutoHide=true};
 int stripStart,stripSlots,stripEpoch=-1;
 double stripHeight,stripWheel;
 bool syncingStrip;
 CancellationTokenSource stripJobs;
 void BindStrip(){
  stripScroll.ValueChanged+=(_,_)=>{if(!syncingStrip)SetStripStart((int)Math.Round(stripScroll.Value));};
  thumbPane.AddHandler(PointerWheelChangedEvent,(_,e)=>{
   if(e.Delta.Y==0||!stripScroll.IsVisible)return;
   e.Handled=true;stripWheel-=e.Delta.Y*2;
   int lines=(int)stripWheel;stripWheel-=lines;
   if(lines!=0)SetStripStart(stripStart+lines);
  },RoutingStrategies.Tunnel);
  IPointer drag=null;double down=0;int origin=0;
  thumbPane.AddHandler(PointerPressedEvent,(_,e)=>{
   if(!stripScroll.IsVisible||!e.GetCurrentPoint(thumbPane).Properties.IsLeftButtonPressed)return;
   if(e.Source is Visual target&&target.GetSelfAndVisualAncestors().Contains(stripScroll))return;
   drag=e.Pointer;down=e.GetPosition(thumbPane).Y;origin=stripStart;
  },RoutingStrategies.Tunnel);
  thumbPane.AddHandler(PointerMovedEvent,(_,e)=>{
   if(drag!=e.Pointer||!e.GetCurrentPoint(thumbPane).Properties.IsLeftButtonPressed)return;
   double dy=down-e.GetPosition(thumbPane).Y;
   if(Math.Abs(dy)<6&&drag.Captured!=thumbPane)return;
   if(drag.Captured!=thumbPane)drag.Capture(thumbPane);
   e.Handled=true;
   SetStripStart(origin+(int)Math.Round(dy/(stripHeight+strip.Spacing)));
  },RoutingStrategies.Tunnel);
  thumbPane.AddHandler(PointerReleasedEvent,(_,e)=>{
   if(drag!=e.Pointer)return;drag=null;
   if(e.Pointer.Captured==thumbPane){e.Handled=true;e.Pointer.Capture(null);}
  },RoutingStrategies.Tunnel);
  thumbPane.PointerCaptureLost+=(_,e)=>{if(e.Source==thumbPane)drag=null;};
  thumbPane.SizeChanged+=(_,_)=>SizeStrip();
 }
 void SetStripStart(int start){
  if(!thumbPane.IsVisible||stripEpoch!=epoch)return;
  int next=Math.Clamp(start,0,Math.Max(0,s.Visible.Count-stripSlots));
  if(next!=stripStart)SizeStrip(next);
 }
 static int StripCapacity(double height,double width){
  // Reserve both pane margins, the scrollbar and both button insets.
  // Use the remaining width of a 3:2 thumbnail to estimate its row height.
  double imageWidth=width-2*4-12-2*2;
  double target=Math.Clamp(imageWidth*2/3,54,102);
  return Math.Max(width<=128?7:4,(int)Math.Floor((height-12+5)/(target+5)));
 }
 void ResetStrip(){
  stripJobs?.Cancel();stripJobs?.Dispose();stripJobs=null;
  strip.Children.Clear();stripEpoch=-1;
 }
 void SizeStrip(int? start=null){
  if(!thumbPane.IsVisible||s.Current==null||grid||fullscreen)return;
  double height=thumbPane.Bounds.Height;
  if(height<40)return;
  int slots=Math.Min(s.Visible.Count,StripCapacity(height,thumbPane.Width));
  bool center=stripEpoch!=epoch||stripSlots!=slots&&stripStart<=s.Position&&s.Position<stripStart+stripSlots;
  int offset=Math.Clamp(start??(center?s.Position-slots/2:stripStart),0,s.Visible.Count-slots);
  stripHeight=Math.Clamp(Math.Floor((height-12-(slots-1)*strip.Spacing)/slots),20,115);
  if(stripEpoch!=epoch||stripSlots!=slots||stripStart!=offset){
   ResetStrip();
   stripEpoch=epoch;stripSlots=slots;stripStart=offset;
   syncingStrip=true;
   stripScroll.Maximum=s.Visible.Count-slots;stripScroll.ViewportSize=slots;
   stripScroll.LargeChange=slots;stripScroll.Value=offset;stripScroll.IsVisible=s.Visible.Count>slots;
   syncingStrip=false;
   stripJobs=CancellationTokenSource.CreateLinkedTokenSource(decode.Token);
   for(int i=offset;i<offset+slots;i++)Add(strip,Tile(i,epoch,false));
  }
  foreach(var b in strip.Children)b.Height=stripHeight;
 }

 readonly List<Button> inspectButtons=new();
 readonly Button leaveCategory=new(){Foreground=Mint,Background=ControlBg,IsVisible=false,Padding=new Thickness(9,5)};
 sealed record ReturnView(Album Album,Photo Current,int Filter,bool Grid,bool Overview,List<Photo> Series);
 ReturnView beforeCategory;
 Button InspectButton(int mark){
  var button=Btn("",()=>Inspect(mark));button.Padding=new Thickness(0);button.MinHeight=0;
  button.Width=54;button.HorizontalAlignment=HorizontalAlignment.Stretch;button.VerticalAlignment=VerticalAlignment.Stretch;
  button.Resources["ButtonBackgroundDisabled"]=C("1D232B");
  button.Resources["ButtonForegroundDisabled"]=Dim;
  var content=Row(5);
  Add(content,new Avalonia.Controls.Shapes.Path{
   Data=Geometry.Parse("M1,8 C5,0 15,0 19,8 C15,16 5,16 1,8 Z M13,8 A3,3 0 1 1 7,8 A3,3 0 1 1 13,8"),
   Stroke=Dim,StrokeThickness=1.5,Stretch=Stretch.Uniform,Height=11,Width=16
  });
  var count=Add(content,Txt("0",11,Ink));count.MaxWidth=32;button.Tag=count;
  button.Content=content;inspectButtons.Add(button);return button;
 }
 void UpdateInspect(int mark,int count){
  var button=inspectButtons[mark<0?Prefs.GroupCount:mark-1];
  bool active=s.Filter==(mark<0?Prefs.Rejected:mark);
  button.IsEnabled=active||count>0;
  button.Background=active?C("23594F"):count>0?C("2A343E"):C("1C222A");
  button.Opacity=button.IsEnabled?1:.56;
  ((TextBlock)button.Tag).Text=count.ToString();
  var hint=active?(English?"Return to previous view":"返回之前的视图"):(English?"View ":"查看 ")+NameOf(mark)+"  ·  "+count;
  Tip(button,hint);AutomationProperties.SetName(button,hint);
 }
 void Inspect(int mark){
  int mode=mark<0?Prefs.Rejected:mark;
  if(s.Filter==mode){LeaveCategory();return;}
  beforeCategory??=new(s.Album,s.Current,s.Filter,grid,overview,InSeries?s.Visible:null);
  ClearSelection();pin=null;grid=true;overview=false;
  s.SetFilter(mode,s.Current);Render();
 }
 void LeaveCategory(){
  var prior=beforeCategory;beforeCategory=null;
  ClearSelection();pin=null;
  if(prior!=null&&prior.Album==s.Album){
   if(prior.Series!=null&&indexed==s.Album&&matches!=null){
    s.Visible=prior.Series;s.Filter=-1;s.Position=Math.Max(0,s.Visible.IndexOf(prior.Current));
   }else s.SetFilter(Math.Max(0,prior.Filter),prior.Current);
   grid=prior.Grid;overview=prior.Overview;
  }else s.SetFilter(0,s.Current);
  Render();
 }

 Border exitLayer;
 bool approvedExit;
 void CancelExit(){
  if(exitLayer==null)return;
  root.Children.Remove(exitLayer);exitLayer=null;
  if(overlay!=null)overlay.IsEnabled=true;
  shell.IsEnabled=overlay==null&&!busy;held.Clear();Focus();
 }
 bool RequestExit(){
  if(busy||exitLayer!=null)return false;
  if(approvedExit)return true;
  if(!s.NeedsConfirmation){
   try{SaveBeforeExit();return true;}catch(Exception ex){Message(L("操作未完成"),ex.Message);return false;}
  }
  held.Clear();filter.IsDropDownOpen=scale.IsDropDownOpen=false;
  shell.IsEnabled=false;if(overlay!=null)overlay.IsEnabled=false;
  var card=Stack(14);
  Add(card,Txt(English?"Finish reviewing?":"退出选片？",18)).FontWeight=FontWeight.SemiBold;
  int picks=s.Album.Pics.Count(p=>p.Mark>0),rejects=s.Album.Pics.Count(p=>p.Mark<0);
  Add(card,Txt(English?$"Current album     {picks} picked     {rejects} rejected":$"当前相册    入选 {picks} 张    标记删除 {rejects} 张",14,Mint));
  var info=Add(card,Txt(English?"Save to resume later. Discard clears all marks and the last viewed position for this album, including earlier sessions. Neither option changes your photos.":"保存后可继续选片。放弃会清空当前相册的全部标记和浏览位置，包括之前保存的进度。两种退出方式都不会改动照片。",13,Dim));
  info.TextWrapping=TextWrapping.Wrap;info.TextTrimming=TextTrimming.None;
  void Finish(bool discard){
   try{SaveBeforeExit(discard);}
   catch(Exception e){info.Text=e.Message;info.Foreground=Tone(-1);return;}
   approvedExit=true;CancelExit();Close();
  }
  var footer=Add(card,new DockPanel{Margin=new Thickness(0,6,0,0)});
  var abandon=Docked(footer,Btn(English?"Discard and exit":"放弃选片并退出",()=>Finish(true)),Dock.Left);
  abandon.Name="DiscardAndExit";abandon.Foreground=Tone(-1);abandon.Background=C("322329");
  var actionsRow=Add(footer,Row(8));actionsRow.HorizontalAlignment=HorizontalAlignment.Right;
  Add(actionsRow,Btn(English?"Keep reviewing":"继续选片",CancelExit));
  if(picks+rejects>0&&overlay==null)Add(actionsRow,Btn(L("核对并整理"),()=>{CancelExit();_=Run(()=>Review(false));}));
  Add(actionsRow,Btn(English?"Save and exit":"保存并退出",()=>Finish(false),true)).Name="SaveAndExit";
  var sheet=Box(card,Surface,24,22,12);sheet.Width=English?680:560;
  sheet.HorizontalAlignment=HorizontalAlignment.Center;sheet.VerticalAlignment=VerticalAlignment.Center;
  exitLayer=Add(root,Box(sheet,new SolidColorBrush(Color.Parse("#BF070A0D"))));
  Focus();return false;
 }
}
