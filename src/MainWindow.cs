using Avalonia.Platform;
using Avalonia.Controls.Shapes;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using Avalonia.Input.GestureRecognizers;
using System.Globalization;
using Path=System.IO.Path;
using Action=System.Action;

sealed partial class MainWindow:Window{
 readonly Session s;
 Prefs cfg=>s.Config;
 readonly FramePool pool=new();
 static SolidColorBrush C(string hex)=>new(Color.Parse("#"+hex));
 static readonly SolidColorBrush Surface=C("171C22"),Body=C("0D1014"),ControlBg=C("222932"),Mint=C("76E6C4"),Ink=C("EDF1F7"),Dim=C("AEB9C7"),Dark=C("12261D");
 readonly string[] colors={"65D8AE","82B8FD","C9A3FE","F7BD75","F48DA9","63D3E5","D9DF7D","FD967C","B0C0D5","9FE6F4"};
 static TextBlock Txt(string title,double size=13,IBrush color=null)=>new(){Text=title,Foreground=color??Ink,FontSize=size,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
 static Button Btn(string title,Action act,bool primary=false){
  var b=new Button{Content=title,Background=primary?Mint:ControlBg,Foreground=primary?Dark:Ink,HorizontalContentAlignment=HorizontalAlignment.Center,VerticalContentAlignment=VerticalAlignment.Center,FontSize=13,Padding=new Thickness(12,8),Cursor=new Cursor(StandardCursorType.Hand)};
  b.Click+=(_,_)=>act();return b;
 }
 static StackPanel Stack(double gap=6)=>new(){Spacing=gap};
 static StackPanel Row(double gap=6)=>new(){Orientation=Orientation.Horizontal,Spacing=gap,VerticalAlignment=VerticalAlignment.Center};
 static T Add<T>(Panel parent,T c) where T:Control {parent.Children.Add(c);return c;}
 static T Docked<T>(DockPanel parent,T c,Dock dock)where T:Control{DockPanel.SetDock(c,dock);return Add(parent,c);}
 static Border Box(Control c,IBrush bg,double x=0,double y=0,double radius=0)=>new(){Child=c,Background=bg,Padding=new Thickness(x,y),CornerRadius=new CornerRadius(radius)};
 static void Tip(Control c,string title)=>ToolTip.SetTip(c,title);
 static ComboBox Select(int width)=>new(){Width=width,MinHeight=30,Padding=new Thickness(9,4),FontSize=12,VerticalAlignment=VerticalAlignment.Center,Background=ControlBg,BorderThickness=new Thickness(0),CornerRadius=new CornerRadius(5)};
 readonly TextBlock brand=Txt("",14,Mint),categoryTitle=Txt("",14);
 readonly Grid root=new();
 readonly DockPanel shell=new();
 readonly StackPanel top=Row(),quick=Row(4),cats=Stack(4),strip=Stack(5);
 readonly TextBlock status=Txt("",12,Dim),total=Txt("",12,Dim),file=Txt(""),progress=Txt(""),toast=Txt("",13,Mint);
 readonly ScrollViewer metadataScroll=new();
 readonly Grid dataLine=new(),stage=new(){ClipToBounds=true},view=new();
 readonly Border side,thumbPane,bar,tools,bottom,caption,notice;
 readonly ProgressBar meter=new(){Height=3,MinHeight=0,Maximum=100,Foreground=Mint,Background=ControlBg};
 readonly CheckBox auto=new(){FontSize=13};
 readonly ComboBox filter=Select(154),scale=Select(124);
 readonly ScrollViewer gallery=new(){Background=Body,IsVisible=false};
 readonly List<Button> catButtons=new();
 readonly Dictionary<string,Button> buttons=new();
 readonly Dictionary<int,TextBlock> values=new();
 string[] labels=>new[]{L("上一张"),L("下一张"),L("放大"),L("缩小"),L("适应窗口"),L("100% 切换"),L("撤销"),L("删除"),L("清除标记"),L("网格"),L("对比"),L("全屏"),L("最近分类"),L("分类 1"),L("分类 2"),L("分类 3"),L("分类 4"),L("分类 5"),L("分类 6"),L("分类 7"),L("分类 8"),L("分类 9"),L("分类 10")};
 bool updating,busy,grid,fullscreen;
 int epoch,flash;
 Photo pin;
 WindowState previous;
 readonly Canvas left=Pane(),right=Pane();
 readonly Image reference=new(),picture=new();
 static Canvas Pane()=>new(){Background=Body,ClipToBounds=true};
 Button Command(Panel panel,string key,string name,Action act,bool primary=false){
  var b=Add(panel,Btn(name,act,primary));buttons[key]=b;return b;
 }
 static string KeyText(string key)=>key switch{"Oem3"=>English?"`":"·","Space"=>L("空格"),_=>key.Length==2&&key[0]=='D'&&char.IsDigit(key[1])?key[1..]:key};
 string H(int index)=>KeyText(cfg.Keys[index]);
 string NameOf(int mark)=>mark==0?L("未标记"):mark<0?L("删除"):cfg.Groups[mark-1];
 IBrush Tone(int mark)=>mark==0?Dim:mark<0?C("FF9290"):C(colors[cfg.Palette[mark-1]]);
 public MainWindow(Session session){
  s=session;
  Title=L("帧萃 · Framintly");Width=1220;Height=810;MinWidth=960;MinHeight=590;Background=Surface;Foreground=Ink;
  WindowStartupLocation=WindowStartupLocation.CenterScreen;
  if(OperatingSystem.IsWindows()){
   FontFamily=new FontFamily("Microsoft YaHei UI");
   ExtendClientAreaToDecorationsHint=true;ExtendClientAreaChromeHints=ExtendClientAreaChromeHints.NoChrome;ExtendClientAreaTitleBarHeightHint=0;
  }
  {
   if(OperatingSystem.IsLinux())FontFamily=new FontFamily("DejaVu Sans, Noto Sans CJK SC, sans-serif");
   if(Screens.Primary is {} monitor){
    Width=Math.Clamp(monitor.WorkingArea.Width/monitor.Scaling-40,MinWidth,Width);
    Height=Math.Clamp(monitor.WorkingArea.Height/monitor.Scaling-64,MinHeight,Height);
   }
  }
  Content=root;Add(root,shell);
  CanResize=true;
  var title=chrome=new DockPanel{Height=40,Background=C("13161A")};
  Docked(shell,title,Dock.Top);
  var sys=Docked(title,Row(3),Dock.Right);
  Button Flat(Panel parent,string key,string label,Action click){
   var b=Command(parent,key,label,click);b.Background=Brushes.Transparent;b.Foreground=Dim;b.FontSize=12;b.Padding=new Thickness(11,6);return b;
  }
  Flat(sys,"tools",L("收起工具栏"),()=>Fold(true));Flat(sys,"side",L("收起分类"),()=>Fold(false));
  if(OperatingSystem.IsWindows()){
   Flat(sys,"min","─",()=>WindowState=WindowState.Minimized);
   Flat(sys,"max","□",Maximize);
   Flat(sys,"close","✕",Close);
  }
  using(var logo=typeof(MainWindow).Assembly.GetManifestResourceStream("PhotoSelectIcon")){
   Icon=new WindowIcon(logo);
   logo.Position=0;
   Docked(title,new Image{Source=new Bitmap(logo),Width=26,Height=26,Margin=new Thickness(12,0,0,0)},Dock.Left);
  }
  var name=brand;name.FontWeight=FontWeight.SemiBold;name.Margin=new Thickness(10,0,0,0);
  var titleRow=new DockPanel();Docked(titleRow,name,Dock.Left);workspace.Margin=new Thickness(22,0,0,0);Add(titleRow,workspace);
  var grip=Add(title,Box(titleRow,Brushes.Transparent));
  grip.PointerPressed+=(_,e)=>{if(e.Source is Visual element&&element.GetSelfAndVisualAncestors().OfType<Button>().Any())return;if(e.GetCurrentPoint(grip).Properties.IsLeftButtonPressed){if(e.ClickCount==2)Maximize();else BeginMoveDrag(e);}};
  var nav=new DockPanel();
  bar=Docked(shell,Box(nav,Surface,14,8),Dock.Top);
  var prefs=Docked(nav,Row(),Dock.Right);Add(nav,top);
  Command(top,"open",L("打开目录"),()=>Folders(),true);
  Command(top,"loose",L("RAW 清理"),()=>{if(!s.Opened)Folders(null,true);else _=Run(Loose);});

  Command(top,"grid",L("网格"),GridMode);Command(top,"compare",L("对比"),Compare);
  Command(prefs,"restore",(English?"Merge / Undo":"合并与恢复"),MergeFolders);Command(prefs,"settings","",Settings);Command(prefs,"keys",L("键盘与鼠标"),Bindings);
  tools=Docked(shell,Box(quick,C("11161C"),10,3),Dock.Top);
  for(int i=0;i<5;i++){int id=i;Flat(quick,"a"+i,labels[i],()=>ActionFor(id));}
  Flat(quick,"pg0",L("上页  PgUp"),()=>Go(-12));Flat(quick,"pg1",L("下页  PgDn"),()=>Go(12));Flat(quick,"esc",L("返回  Esc"),Back);
  Flat(quick,"swap","",Swap);
  var foot=new DockPanel();if(OperatingSystem.IsMacOS())total.Margin=new Thickness(12,0,0,0);Docked(foot,total,Dock.Right);Add(foot,status);
  bottom=Docked(shell,Box(foot,C("21252B"),15,8),Dock.Bottom);
  var rail=new DockPanel();side=Docked(shell,Box(rail,Surface,12,12),Dock.Right);side.Width=226;
  var lower=Docked(rail,Stack(5),Dock.Bottom);
  Grid CategoryLine(Panel host)=>Add(host,new Grid{ColumnDefinitions=new ColumnDefinitions("*,54"),ColumnSpacing=4});
  var removeRow=CategoryLine(lower);
  var reject=Command(removeRow,"remove",L("删除"),()=>Mark(-1));reject.Foreground=Tone(-1);
  reject.HorizontalAlignment=HorizontalAlignment.Stretch;reject.VerticalAlignment=VerticalAlignment.Stretch;
  Add(lower,auto);auto.IsChecked=cfg.Auto;auto.IsCheckedChanged+=(_,_)=>{cfg.Auto=auto.IsChecked==true;s.WriteSettings();};
  Command(lower,"recent",L("最近分类"),()=>Mark(s.Recent));
  Add(lower,editBar);
  Command(editBar,"undo",L("撤销"),Undo).HorizontalAlignment=HorizontalAlignment.Stretch;
  var clear=Command(editBar,"clear",L("清除标记"),()=>Mark(0));Grid.SetColumn(clear,1);clear.HorizontalAlignment=HorizontalAlignment.Stretch;
  Command(lower,"apply",L("核对并整理"),()=>_=Run(()=>Review(false)),true);
  foreach(var child in lower.Children.OfType<Button>())child.HorizontalAlignment=HorizontalAlignment.Stretch;
  var headings=Docked(rail,Stack(9),Dock.Top);Add(headings,progress);Add(headings,meter);Add(headings,progressDetail);Add(headings,categoryTitle);
  headings.Margin=new Thickness(3,0,3,9);
  var categoryScroll=Add(rail,new ScrollViewer{Content=cats,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
  for(int i=1;i<=Prefs.GroupCount;i++){
   int n=i;var row=CategoryLine(cats);
   var b=Add(row,Btn("",()=>Mark(n)));
   b.HorizontalAlignment=HorizontalAlignment.Stretch;b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
   b.VerticalAlignment=VerticalAlignment.Stretch;b.Foreground=Tone(n);b.MinHeight=0;b.Padding=new Thickness(7,1);catButtons.Add(b);
   Grid.SetColumn(Add(row,InspectButton(n)),1);
  }
  Grid.SetColumn(Add(removeRow,InspectButton(-1)),1);
  {
   void CompactRail(){
    bool compact=side.Bounds.Height<644;
    bool tiny=side.Bounds.Height<478;
    cats.Spacing=tiny?1:compact?2:4;
    lower.Spacing=compact?2:4;
    headings.Spacing=compact?3:6;
    lower.Margin=new Thickness(0,6,0,0);
    editBar.Height=tiny?23:compact?27:32;
    auto.MinHeight=0;auto.Height=tiny?24:30;
    headings.Margin=new Thickness(3,0,3,tiny?3:9);
    side.Padding=new Thickness(12,tiny?5:12);
    categoryTitle.IsVisible=progressDetail.IsVisible=!compact;
    removeRow.Height=tiny?25:compact?28:34;
    var available=categoryScroll.Bounds.Height-cats.Spacing*(Prefs.GroupCount-1);
    double h=Math.Clamp(Math.Floor(available/Prefs.GroupCount),20,34);
    foreach(var row in cats.Children)row.Height=h;
    foreach(var button in lower.Children.OfType<Button>()){button.MinHeight=0;button.Height=tiny?25:compact?28:34;button.Padding=new Thickness(6,2);}
   }
   categoryScroll.SizeChanged+=(_,_)=>CompactRail();
   side.SizeChanged+=(_,_)=>CompactRail();CompactRail();
  }
  var main=Add(shell,new DockPanel{Background=Body});
  var head=new DockPanel();caption=Docked(main,Box(head,Body,12,6),Dock.Top);
  var controls=Docked(head,Row(),Dock.Right);Add(controls,leaveCategory);Add(controls,seriesTools);
  Command(seriesTools,"prevSet","‹",()=>SeriesStep(-1));Command(seriesTools,"setList","",()=>{grid=true;pin=null;Render();});Command(seriesTools,"nextSet","›",()=>SeriesStep(1));
  Add(controls,filter);Add(controls,scale);Command(controls,"zoom","100%",Toggle);
  Add(head,file);
  var line=Docked(main,metadataScroll,Dock.Bottom);
  line.Content=dataLine;line.HorizontalScrollBarVisibility=ScrollBarVisibility.Hidden;
  line.VerticalScrollBarVisibility=ScrollBarVisibility.Disabled;line.Background=C("161A20");
  line.SizeChanged+=(_,_)=>{if(line.HorizontalScrollBarVisibility!=ScrollBarVisibility.Disabled)dataLine.Width=line.Bounds.Width;};
  line.PointerWheelChanged+=(_,e)=>{if(line.Extent.Width>line.Viewport.Width){line.Offset=new Vector(Math.Max(0,line.Offset.X-e.Delta.Y*70),0);e.Handled=true;}};
  var previews=new DockPanel();Docked(previews,stripScroll,Dock.Right);Add(previews,strip);
  thumbPane=Docked(main,Box(previews,C("16191F"),4,6),Dock.Left);thumbPane.Width=116;thumbPane.ClipToBounds=true;
  Add(main,stage);Add(stage,view);Add(view,left);Add(view,right);
  Add(left,reference);Add(right,picture);BindPane(left,reference);BindPane(right,picture);
  Add(stage,gallery);
  var welcome=Add(stage,Stack(14));welcome.HorizontalAlignment=HorizontalAlignment.Center;welcome.VerticalAlignment=VerticalAlignment.Center;
  Add(welcome,Txt(L("从一组照片开始"),25)).HorizontalAlignment=HorizontalAlignment.Center;
  Add(welcome,Txt(L("拖入照片文件夹，或分别选择 JPG 和 RAW 目录"),13,Dim));
  Add(welcome,Btn(L("选择照片目录"),()=>Folders(),true)).HorizontalAlignment=HorizontalAlignment.Center;
  notice=Add(stage,Box(toast,C("222830"),15,9,8));notice.IsVisible=false;notice.IsHitTestVisible=false;
  notice.HorizontalAlignment=HorizontalAlignment.Center;notice.VerticalAlignment=VerticalAlignment.Top;notice.Margin=new Thickness(10);
  filter.SelectionChanged+=(_,_)=>{if(!updating&&filter.SelectedIndex>=0){beforeCategory=null;ClearSelection();s.SetFilter(filter.SelectedIndex,s.Current);pin=null;Render();}};
  scale.SelectionChanged+=(_,_)=>{if(!updating&&scale.SelectedIndex>=0&&scale.SelectedIndex<levels.Length)Zoom(levels[scale.SelectedIndex]);};
  AddHandler(KeyDownEvent,HandleKey,RoutingStrategies.Tunnel);
  DragDrop.SetAllowDrop(shell,true);
  shell.AddHandler(DragDrop.DragOverEvent,(_,e)=>e.DragEffects=DragDropEffects.Copy);
  shell.AddHandler(DragDrop.DropEvent,(_,e)=>{var dir=e.DataTransfer.TryGetFiles()?.OfType<IStorageFolder>().FirstOrDefault()?.TryGetLocalPath();if(dir!=null&&!busy&&overlay==null&&exitLayer==null)Folders(dir);});
  Closing+=(_,e)=>{if(!Program.EndingTests&&!RequestExit())e.Cancel=true;};
  AddHandler(KeyUpEvent,(_,e)=>held.Remove(e.Key),RoutingStrategies.Tunnel);
  Deactivated+=(_,_)=>held.Clear();BindStrip();
  SetPanel();StyleStudio();Setup();EnableResize();Render();
 }
 void Maximize()=>WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;
 void Fold(bool tool){
  if(tool){bar.IsVisible=!bar.IsVisible;tools.IsVisible=bar.IsVisible&&s.Opened;}else {side.IsVisible=!side.IsVisible;hiddenRail=!side.IsVisible;}
  RefreshLanguage();
 }
 void Notice(string message){
  toast.Text=message;notice.IsVisible=true;int id=++flash;
  DispatcherTimer.RunOnce(()=>{if(flash==id)notice.IsVisible=false;},TimeSpan.FromMilliseconds(950));
 }
 void Feedback(string message,int mark){
  if(fullscreen){Notice(message);return;}
  int v=epoch;string previous=status.Text;
  Say(message);status.Foreground=Tone(mark);
  DispatcherTimer.RunOnce(()=>{if(v==epoch&&status.Text==message){Say(previous);status.Foreground=Dim;}},TimeSpan.FromMilliseconds(1050));
 }
 void Say(string t){status.Text=t;Tip(status,t);}
 async Task Run(Func<Task> job){
  if(busy)return;
  try{await job();}catch(OperationCanceledException){Unlock();Notice(English?"Cancelled. Completed changes were reversed.":"已取消，已回退本次操作。");}catch(Exception e){Unlock();Message(L("操作未完成"),e.GetBaseException().Message);}
 }
 void Lock(string text){busy=true;shell.IsEnabled=false;Say(text);}
 void Unlock(){busy=false;shell.IsEnabled=true;}
 async Task Open(string j,string r){
  Lock(L("正在扫描照片…"));try{await s.Load(j,r);pin=null;overview=grid=false;ClearSelection();zoom=0;Setup();Render();
   if(HistoryFiles().Any(x=>Plan.Interrupted(x.Log))){
    string alert=English?"Interrupted batch · Merge / Undo → Recovery history":"发现中断批次，请打开「合并与恢复 → 恢复记录」核对";
    Say(alert);Notice(alert);
   }
  }finally{Unlock();}
 }

 void RefreshLanguage(){
  Title=L("帧萃 · Framintly");brand.Text=L("帧萃    Framintly");
  auto.Content=L("标记后自动下一张");categoryTitle.Text=L("入选分类");
  buttons["open"].Content=L("打开目录");buttons["loose"].Content=L("RAW 清理");
  buttons["settings"].Content=English?"Settings":"设置";
  buttons["restore"].Content=English?"Merge / Undo":"合并与恢复";buttons["keys"].Content=L("键盘与鼠标");
  buttons["pg0"].Content=L("上页  PgUp");buttons["pg1"].Content=L("下页  PgDn");buttons["esc"].Content=L("返回  Esc");
  buttons["swap"].Content=English?"Swap  Tab":"交换  Tab";
  buttons["apply"].Content=L("核对并整理");
  buttons["side"].Content=side.IsVisible?L("收起分类"):L("展开分类");
  buttons["tools"].Content=bar.IsVisible?L("收起工具栏"):L("展开工具栏");
  var welcome=stage.Children.OfType<StackPanel>().First();
  ((TextBlock)welcome.Children[1]).Text=L("拖入照片文件夹，或分别选择 JPG 和 RAW 目录");
  ((Button)welcome.Children[2]).Content=L("选择照片目录");
  notice.IsVisible=false;
 }
 void Setup(){
  pool.Configure(cfg.Performance);
  if(OperatingSystem.IsMacOS())MacMenus();
  RefreshLanguage();
  updating=true;
  filter.ItemsSource=new[]{L("全部照片")}.Concat(cfg.Groups.Select((g,i)=>$"{H(i+13)}   {g}")).Concat(new[]{L("未标记"),L("删除"),L("全部入选")}).ToList();
  filter.SelectedIndex=s.Filter;
  var prefix=new[]{L("↑ 上一张"),L("↓ 下一张"),L("→ 放大"),L("← 缩小"),L("适应窗口")};
  for(int n=0;n<5;n++)buttons["a"+n].Content=prefix[n]+"  "+H(n);
  buttons["undo"].Content=L("撤销     ")+H(6)+(OperatingSystem.IsMacOS()?" / ⌘Z":" / Ctrl+Z");buttons["clear"].Content=L("清除标记    ")+H(8);
  buttons["full"].Content=L("全屏  ")+H(11);
  dataLine.Children.Clear();dataLine.ColumnDefinitions.Clear();values.Clear();
  int[] widths={94,150,72,54,74,70,54,150,108,74,100,106,99,99,80,95};
  if(OperatingSystem.IsMacOS())widths=new[]{79,116,58,42,56,58,41,114,80,54,82,102,99,105,80,108};
  if(OperatingSystem.IsLinux())widths=new[]{96,151,77,51,72,71,50,154,108,77,100,115,115,132,96,134};
  int width=0;
  for(int i=0;i<16;i++){
   if((cfg.Fields&(1<<i))==0)continue;
   int col=values.Count;dataLine.ColumnDefinitions.Add(new ColumnDefinition(widths[i],GridUnitType.Star));width+=widths[i];
   var value=values[i]=Txt("—",OperatingSystem.IsWindows()?11.5:11);value.TextAlignment=TextAlignment.Center;
   var cell=Add(dataLine,Box(value,Brushes.Transparent,OperatingSystem.IsMacOS()?1:3,6));Grid.SetColumn(cell,col);
   cell.BorderBrush=C("303640");cell.BorderThickness=new Thickness(col==0?0:1,0,0,0);
  }
  dataLine.MinWidth=width*.89;
  if(OperatingSystem.IsWindows()&&width<=930){
   dataLine.MinWidth=0;
   metadataScroll.HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled;
   dataLine.Width=double.NaN;
  }else if(OperatingSystem.IsWindows()){
   metadataScroll.HorizontalScrollBarVisibility=ScrollBarVisibility.Hidden;dataLine.Width=Math.Max(dataLine.MinWidth,metadataScroll.Bounds.Width);
  }
  if(OperatingSystem.IsMacOS()){
   bool fits=width<=800;
   metadataScroll.HorizontalScrollBarVisibility=fits?ScrollBarVisibility.Disabled:ScrollBarVisibility.Hidden;
   dataLine.Width=fits?double.NaN:Math.Max(dataLine.MinWidth,metadataScroll.Bounds.Width);
   if(fits)metadataScroll.Offset=default;
  }
  RailActions();updating=false;
 }
 void Mark(int mark){
  if(selected.Count>0){MarkSelection(mark);return;}
  if(batchMode){Notice(English?"Select photos first":"请先选择照片");return;}
  var p=s.Current;if(p==null)return;
  s.Mark(mark);if(pin==s.Current)pin=null;Render();Feedback(p.Name+"    "+NameOf(mark),mark);
 }
 void Undo(){if(s.Undo.Count==0)return;ClearSelection();s.Back();pin=null;Render();Feedback(L("已撤销标记"),0);}
 void Go(int d){
  bool clear=selected.Count>0||batchMode;
  if(clear)ClearSelection();
  int old=s.Position;
  s.Go(d);
  if(pin!=null&&s.Current==pin){
   s.Go(Math.Sign(d));
   if(s.Current==pin||(InSeries&&!matches.Groups[SeriesIndex].Contains(pin)))s.Position=old;
  }
  if(clear||old!=s.Position)Render();
 }
 void GridMode(){ClearSelection();overview=false;grid=!grid;pin=null;Render();}
 void Swap(){
  if(pin==null||s.Current==null)return;
  int i=s.Visible.IndexOf(pin);
  if(i<0)return;
  pin=s.Current;s.Position=i;
  if(originals.ContainsKey(picture)&&originals.ContainsKey(reference)){
   (picture.Tag,reference.Tag)=(reference.Tag,picture.Tag);
   (picture.Source,reference.Source)=(reference.Source,picture.Source);
   (originals[picture],originals[reference])=(originals[reference],originals[picture]);
  }
  Render();
 }
 void Compare(){
  ClearSelection();overview=false;
  if(pin!=null){pin=null;Render();return;}
  if(s.Visible.Count<2){Render();Notice(L("对比至少需要两张照片"));return;}
  grid=false;pin=s.Current;Go((InSeries?s.Current==matches.Groups[SeriesIndex][^1]:s.Position==s.Visible.Count-1)?-1:1);
 }
 bool oldBar,oldSide;
 void Full(){
  if(!fullscreen){
   ClearSelection();overview=grid=false;previous=WindowState;oldBar=bar.IsVisible;oldSide=side.IsVisible;
   WindowState=WindowState.FullScreen;
  }else WindowState=previous;
  fullscreen=!fullscreen;
  bar.IsVisible=tools.IsVisible=!fullscreen&&oldBar;side.IsVisible=!fullscreen&&oldSide;
  bottom.IsVisible=caption.IsVisible=!fullscreen;
  buttons["side"].Content=side.IsVisible?L("收起分类"):L("展开分类");
  buttons["tools"].Content=bar.IsVisible?L("收起工具栏"):L("展开工具栏");
  Render();
 }
 void Back(){if(overlay!=null){Dismiss();return;}if(selected.Count>0||batchMode){ClearSelection();Render();}else if(loupe)ToggleLens();else if(fullscreen)Full();else if(beforeCategory!=null&&pin==null&&zoom==0)LeaveCategory();else if(grid)GridMode();else if(pin!=null)Compare();else if(zoom>0)Zoom(0);else if(InSeries)ExitSeries();}
 void ActionFor(int i){
  switch(i){
   case 0:Go(-1);break;case 1:Go(1);break;case 2:Step(1.25,right,picture);break;case 3:Step(.8,right,picture);break;
   case 4:Zoom(0);break;case 5:Toggle();break;case 6:Undo();break;case 7:Mark(-1);break;case 8:Mark(0);break;
   case 9:GridMode();break;case 10:Compare();break;case 11:Full();break;case 12:Mark(s.Recent);break;
   default:if(i>=Prefs.FirstCategory&&i<cfg.Keys.Length)Mark(i-Prefs.FirstCategory+1);break;
  }
 }
 readonly HashSet<Key> held=new();
 void HandleKey(object source,KeyEventArgs e){
  if(exitLayer!=null){if(e.Key==Key.Escape)CancelExit();e.Handled=true;return;}
  if(busy||scale.IsDropDownOpen||filter.IsDropDownOpen)return;
  var k=e.Key;
  if(overlay!=null){
   if(k==Key.Escape){Dismiss();e.Handled=true;}
   else if(capture!=null){capture(k);e.Handled=true;}
   return;
  }
  if((e.KeyModifiers==KeyModifiers.Control||OperatingSystem.IsMacOS()&&e.KeyModifiers==KeyModifiers.Meta)&&k==Key.Down){Skip();e.Handled=true;return;}
  if(grid&&k==Key.A&&e.KeyModifiers is KeyModifiers.Control or KeyModifiers.Meta){selected.UnionWith(s.Visible);UpdateSelection();e.Handled=true;return;}
  if(k==Key.Z&&(e.KeyModifiers.HasFlag(KeyModifiers.Control)||e.KeyModifiers.HasFlag(KeyModifiers.Meta))){Undo();e.Handled=true;return;}
  if(InSeries&&e.KeyModifiers==KeyModifiers.Shift&&k is Key.Up or Key.Down){SeriesStep(k==Key.Up?-1:1);e.Handled=true;return;}
  if(e.KeyModifiers!=KeyModifiers.None)return;
  if(k==Key.Tab&&pin!=null){e.Handled=true;if(held.Add(k))Swap();return;}
  if(k==Key.Escape){Back();e.Handled=true;return;}
  if(k==Key.PageDown||k==Key.PageUp){Go(k==Key.PageDown?12:-12);e.Handled=true;return;}
  if(k>=Key.NumPad0&&k<=Key.NumPad9)k=Key.D0+(k-Key.NumPad0);
  int i=k switch{Key.Up=>0,Key.Down=>1,Key.Right=>2,Key.Left=>3,_=>Array.IndexOf(cfg.Keys,k==Key.Oem3?"Oem3":k.ToString())};
  if(i<0)return;e.Handled=true;
  if(i<4||held.Add(e.Key))ActionFor(i);
 }
 void Render(){
  status.Foreground=Dim;int v=++epoch;var p=s.Current;InvalidateFrames();
  if(indexed!=s.Album){matches=null;indexed=null;}
  if(datedAlbum!=s.Album){ClearSelection();overview=false;days.Clear();datedAlbum=s.Album;}
  if(beforeCategory!=null&&(beforeCategory.Album!=s.Album||s.Filter<=0))beforeCategory=null;
  SeriesBar();StudioState(p);
  var counts=new int[Prefs.GroupCount+2];foreach(var x in s.Album.Pics)counts[x.Mark+1]++;
  int all=s.Album.Pics.Count,marked=all-counts[1];
  progress.Text=(English?"Marked  ":"已标记  ")+$"{marked} / {all}    {100.0*marked/Math.Max(1,all):0.#}%";
  progressDetail.Text=English?$"Picked {marked-counts[0]}   Reject {counts[0]}   Left {counts[1]}":$"入选 {marked-counts[0]}    删除 {counts[0]}    未标 {counts[1]}";meter.Value=100.0*marked/Math.Max(1,all);
  for(int m=1;m<=Prefs.GroupCount;m++){
   var b=catButtons[m-1];UpdateInspect(m,counts[m+1]);
   b.Background=p?.Mark==m?C("334A48"):ControlBg;b.IsEnabled=p!=null;
  }
  UpdateInspect(-1,counts[0]);buttons["remove"].Content=H(7)+"    "+L("删除");buttons["remove"].IsEnabled=p!=null;
  buttons["remove"].Background=p?.Mark==-1?C("593036"):C("322329");
  buttons["recent"].Content=H(12)+L("   入选到「")+cfg.Groups[s.Recent-1]+(English?"”":"」");
  buttons["recent"].IsEnabled=p!=null;buttons["undo"].IsEnabled=s.Undo.Count>0;
  buttons["clear"].IsEnabled=p!=null&&p.Mark!=0;buttons["apply"].IsEnabled=marked>0;
  buttons["grid"].Content=(grid?L("大图  "):L("网格  "))+H(9);
  buttons["compare"].Content=(pin==null?L("对比  "):L("结束对比  "))+H(10);
  buttons["zoom"].IsEnabled=scale.IsEnabled=!grid&&p!=null;
  total.Text=(English?$"JPG  {all}     Unmatched RAW  {s.Album.Loose.Count}     Conflicts  {s.Album.Problems}":$"JPG  {all}     未匹配 RAW  {s.Album.Loose.Count}     冲突  {s.Album.Problems}");
  Say(s.Opened?cfg.J+(cfg.J==cfg.R?"":"   /   RAW   "+cfg.R):L("↑ ↓ 翻片      ← 缩小    → 放大      双击 100%     拖动平移"));
  updating=true;filter.SelectedIndex=s.Filter;updating=false;
  if(InSeries&&!grid)Say(English?$"Shift ↑ ↓   Change set      {H(10)}   Compare      Esc   Back":$"Shift ↑ ↓   切换组      {H(10)}   对比      Esc   返回");
  file.Text=p==null?"":$"{s.Position+1} / {s.Visible.Count}      "+(pin==null?"":pin.Name+"   |   ")+p.Name+"    "+(p.Issue!=""?L(p.Issue):p.R==null?L("仅 JPG"):"+ "+Path.GetExtension(p.R)[1..].ToUpperInvariant())+"    ·    "+NameOf(p.Mark);
  Tip(file,file.Text);
  var welcome=stage.Children.OfType<StackPanel>().First();welcome.IsVisible=p==null;
  ((TextBlock)welcome.Children[0]).Text=s.Opened?L("当前范围没有照片"):L("从一组照片开始");
  thumbPane.IsVisible=p!=null&&!grid&&!fullscreen;
  dataLine.IsVisible=p!=null&&!grid;gallery.IsVisible=p!=null&&grid;view.IsVisible=p!=null&&!grid;
  ResetStrip();gallery.Content=null;WorkspaceState();
  if(p==null||grid){Release(picture);Release(reference);}
  if(p==null)return;
  if(grid){if(overview)DisplayOverview(v);else if(InSeries)SetGrid(v);else _=ShowGrid(v);return;}
  left.Margin=new Thickness(0,0,pin==null?0:4,0);
  left.IsVisible=pin!=null;view.ColumnDefinitions=new ColumnDefinitions(pin!=null?"*,*":"0,*");Grid.SetColumn(right,1);
  if(pin==null)Release(reference);
  if(pin!=null)_=Paint(reference,pin,zoom==0?PreviewSize:0,v);
  _=Paint(picture,p,zoom==0?PreviewSize:0,v);
  SizeStrip();_=Refine(v);
 }
 Button Tile(int i,int v,bool large){
  var x=s.Visible[i];var b=Btn("",()=>{if(v==epoch)OpenTile(i);});
  b.ClipToBounds=true;b.MinHeight=0;b.Padding=new Thickness(2);b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.VerticalContentAlignment=VerticalAlignment.Stretch;
  b.HorizontalAlignment=HorizontalAlignment.Stretch;b.Background=i==s.Position?Mint:ControlBg;Tip(b,x.Name);
  var stack=new DockPanel{Background=Body};b.Content=stack;
  if(large){
   b.Height=158;
   var line=Docked(stack,new DockPanel{Margin=new Thickness(5,3)},Dock.Bottom);
   if(x.Mark!=0&&beforeCategory==null&&!overview){
    var tag=Docked(line,Txt(NameOf(x.Mark),12,Tone(x.Mark)),Dock.Right);tag.MaxWidth=78;tag.Margin=new Thickness(6,0,0,0);
   }
   Add(line,Txt(x.Name,12));
  }
  var frame=Add(stack,new Grid{ClipToBounds=true});var pic=Add(frame,new Image{Stretch=Stretch.Uniform});
  if(!large){
   var id=Txt((i+1).ToString(),10,i==s.Position?Mint:Dim);
   var corner=Add(frame,Box(id,Body,4,1,3));corner.HorizontalAlignment=HorizontalAlignment.Left;corner.VerticalAlignment=VerticalAlignment.Top;
  }
  if(!large&&x.Mark!=0){var badge=Add(frame,Box(Txt(x.Mark<0?H(7):H(Prefs.FirstCategory+x.Mark-1),12,Tone(x.Mark)),Body,5,1,3));badge.HorizontalAlignment=HorizontalAlignment.Left;badge.VerticalAlignment=VerticalAlignment.Bottom;}
  SelectTile(b,i,v);_=Paint(pic,x,large?288:160,v,large?null:stripJobs.Token);return b;
 }
 readonly Dictionary<Image,string> originals=new(),displayed=new();
 void Release(Image img){
  var last=img.Tag as Frame;
  img.Source=null;img.Tag=null;displayed.Remove(img);
  if(originals.Remove(img))last?.Image.Dispose();
 }
 async Task Paint(Image img,Photo p,int size,int v,CancellationToken? stripToken=null){
  try{
   var token=stripToken??decode.Token;
   var progressive=size==0&&displayed.GetValueOrDefault(img)==p.Key&&!originals.ContainsKey(img);
   if(img==picture&&!progressive){foreach(var cell in values.Values)cell.Text="—";}
   Frame frame;
   if(size==0&&originals.GetValueOrDefault(img)==p.Key)frame=(Frame)img.Tag;
   else{
    if(!progressive)Release(img);
    if(size==0){
     await Task.Delay(45,token);
     if(epoch!=v)return;
     frame=await pool.Full(p,token);
     if(frame==null)return;
     if(epoch!=v){frame.Image.Dispose();return;}
     originals[img]=p.Key;
    }else{
     if(rapid&&size>360)await Task.Delay(17,token);
     frame=await pool.Get(p,size,token);
     if(epoch!=v||token.IsCancellationRequested||frame==null)return;
    }
   }
   img.Tag=frame;img.Source=frame.Image;
   if(img==picture||img==reference){
    displayed[img]=p.Key;
    if(img==picture)foreach(var (id,cell) in values){
     var val=frame.Info.Data[id];cell.Text=string.IsNullOrWhiteSpace(val)?"—":Metadata(id,val);
     Tip(cell,Shot.Labels[id]+"   "+cell.Text);
    }
    Fit();
    if(img==picture&&size>0&&zoom==0)_=Warm(v);
   }
  }catch(OperationCanceledException){}catch(Exception ex){
   if(v!=epoch)return;
   if(img==picture||img==reference)Say(L("读取失败   ")+ex.Message);
   else if(img.Parent is Grid frame)Add(frame,Txt(English?"Unreadable":"无法读取",11,Tone(-1))).HorizontalAlignment=HorizontalAlignment.Center;
  }
 }
 Album datedAlbum;
readonly Dictionary<string,string> days=new();
 sealed record DateRow(string Title,int[] Ids);
 async Task ShowGrid(int v){
  try{
   var token=decode.Token;var photos=s.Visible.ToArray();Say(L("读取拍摄日期…"));
   bool category=beforeCategory!=null;
   var need=category?Array.Empty<Photo>():photos.Where(p=>!days.ContainsKey(p.Key)).ToArray();
   foreach(var chunk in need.Chunk(80)){
    var result=await Task.Run(()=>chunk.Select(p=>{token.ThrowIfCancellationRequested();return(p.Key,Shot.Read(p.J).Day);}).ToArray());
    if(v!=epoch)return;
    foreach(var pair in result)days[pair.Key]=pair.Day;
   }
   var groups=Enumerable.Range(0,photos.Length).GroupBy(i=>category?NameOf(photos[i].Mark):days[photos[i].Key]).OrderByDescending(g=>g.Key,StringComparer.Ordinal).Select(g=>(Title:g.Key,Ids:g.ToArray())).ToList();
   var rows=new List<DateRow>();int focus=0;
   foreach(var g in groups){
    string day=g.Title==""?L("日期未知"):g.Title;
    int line=0;
    foreach(var ids in g.Ids.Chunk(4)){
     if(ids.Contains(s.Position))focus=rows.Count;
     rows.Add(new DateRow(line++==0?(English?$"{day}     ·     {g.Ids.Length}":$"{day}     ·     {g.Ids.Length} 张"):null,ids));
    }
   }
   var box=new ListBox{Background=Body,BorderThickness=new Thickness(0),ItemsSource=rows,Focusable=false};
   box.ItemTemplate=new Avalonia.Controls.Templates.FuncDataTemplate<DateRow>((row,_)=>{
    var stack=Stack(7);if(epoch!=v||row==null)return stack;
    if(row.Title!=null)Add(stack,Txt(row.Title,14,Mint));
    var cells=Add(stack,new UniformGrid{Columns=4,Rows=1});
    foreach(int n in row.Ids){var t=Tile(n,v,true);t.Margin=new Thickness(4);Add(cells,t);}
    return stack;
   });
   gallery.VerticalScrollBarVisibility=ScrollBarVisibility.Disabled;
   gallery.Content=box;
   Dispatcher.UIThread.Post(()=>{if(v==epoch)box.ScrollIntoView(focus);},DispatcherPriority.Loaded);
   if(category)Say(English?"Click a photo to inspect it or use Back to return":"点击照片查看大图，点击「返回」回到之前的位置");
   else Say(English?$"By capture date    ·    Groups {groups.Count}    ·    Photos {photos.Length}":$"拍摄日期   /   {groups.Count} 组     ·     {photos.Length} 张");
  }catch(OperationCanceledException){}catch(Exception ex){if(v==epoch)Say(ex.Message);}
 }
 double zoom,cx=.5,cy=.5;
 readonly double[] levels={0,.1,.25,.5,.75,1,1.25,1.5,2,3,4,6,8};
 string scaleStamp="";
 void BindPane(Canvas pane,Image img){
  IPointer heldPointer=null;Point last=default;
  pane.SizeChanged+=(_,_)=>Fit();
  pane.PointerPressed+=(_,e)=>{
   var q=e.GetCurrentPoint(pane);last=q.Position;
   int which=q.Properties.IsXButton1Pressed?0:q.Properties.IsXButton2Pressed?1:q.Properties.IsMiddleButtonPressed?2:-1;
   if(which>=0){e.Handled=true;ActionFor(cfg.MouseKeys[which]);return;}
   if(!q.Properties.IsLeftButtonPressed)return;
   if(e.ClickCount==2){if(zoom==0)Step(1,pane,img,last,true);else Zoom(0);return;}
   if(zoom>0){heldPointer=e.Pointer;e.Pointer.Capture(pane);e.Handled=true;}
  };
  pane.PointerMoved+=(_,e)=>{
   if(heldPointer!=e.Pointer||zoom==0||img.Source==null)return;
   var now=e.GetPosition(pane);Pan(pane,img,now.X-last.X,now.Y-last.Y);last=now;
  };
  pane.PointerReleased+=(_,e)=>{if(e.Pointer==heldPointer){heldPointer=null;e.Pointer.Capture(null);}};
  pane.PointerCaptureLost+=(_,_)=>heldPointer=null;
  pane.PointerWheelChanged+=(_,e)=>{
   if(e.Delta.Y==0)return;e.Handled=true;
   if(cfg.WheelFlip&&!e.KeyModifiers.HasFlag(KeyModifiers.Control))Go(e.Delta.Y>0?-1:1);
   else Step(Math.Pow(1.25,Math.Clamp(e.Delta.Y,-3,3)),pane,img,e.GetPosition(pane));
  };
  pane.GestureRecognizers.Add(new PinchGestureRecognizer());
  double pinch=1;
  pane.AddHandler(Gestures.PinchEvent,(_,e)=>{
   if(e.Scale>0){Step(e.Scale/pinch,pane,img,e.ScaleOrigin);pinch=e.Scale;}e.Handled=true;
  });
  pane.AddHandler(Gestures.PinchEndedEvent,(_,e)=>pinch=1);
 }
 void Pan(Canvas pane,Image img,double dx,double dy){
  double w=pane.Bounds.Width,h=pane.Bounds.Height;
  cx=img.Width<=w?.5:(w*.5-Math.Clamp(Canvas.GetLeft(img)+dx,w-img.Width,0))/img.Width;
  cy=img.Height<=h?.5:(h*.5-Math.Clamp(Canvas.GetTop(img)+dy,h-img.Height,0))/img.Height;
  Fit();
 }
 void Step(double ratio,Canvas pane,Image img,Point? cursor=null,bool actual=false){
  if(grid||img.Tag is not Frame f||img.Width<=0||img.Height<=0)return;
  double w=pane.Bounds.Width,h=pane.Bounds.Height;var pt=cursor??new Point(w/2,h/2);
  double newZoom=actual?1:Math.Clamp(img.Width/f.Width*RenderScaling*ratio,.025,8);
  cx=Math.Clamp((pt.X-Canvas.GetLeft(img))/img.Width+(actual?0:(w*.5-pt.X)*RenderScaling/(newZoom*f.Width)),0,1);
  cy=Math.Clamp((pt.Y-Canvas.GetTop(img))/img.Height+(actual?0:(h*.5-pt.Y)*RenderScaling/(newZoom*f.Height)),0,1);
  Zoom(newZoom);
 }
 void Zoom(double next){
  if(grid||s.Current==null)return;
  bool reload=(zoom==0)!=(next==0);zoom=next;
  if(zoom==0)cx=cy=.5;
  Fit();if(reload)Render();
 }
 void Toggle()=>Zoom(zoom==0?1:0);
 static double Offset(double viewSize,double size,double center)=>size<=viewSize?(viewSize-size)/2:Math.Clamp(viewSize*.5-center*size,viewSize-size,0);
 void Fit(){
  foreach(var (pane,img) in new[]{(left,reference),(right,picture)}){
   if(!pane.IsVisible||img.Tag is not Frame f||pane.Bounds.Width<=0||pane.Bounds.Height<=0)continue;
   double w=pane.Bounds.Width,h=pane.Bounds.Height;
   double fit=Math.Min(w/f.Width,h/f.Height);
   double factor=zoom==0?fit:zoom/RenderScaling;
   img.Width=f.Width*factor;img.Height=f.Height*factor;
   Canvas.SetLeft(img,Offset(w,img.Width,cx));Canvas.SetTop(img,Offset(h,img.Height,cy));
   if(pane!=right)continue;
   string title=(English?$"Fit  {fit*RenderScaling*100:0.#}%":$"适应  {fit*RenderScaling*100:0.#}%");
   string stamp=title+zoom;
   buttons["zoom"].Content=(zoom==0?"100%":L("适应"))+"  "+H(5);
   if(stamp==scaleStamp)continue;
   scaleStamp=stamp;updating=true;
   var choices=levels.Select(z=>z==0?title:$"{z*100:0}%").ToList();
   int idx=Array.FindIndex(levels,z=>Math.Abs(z-zoom)<.0001);
   if(idx<0){idx=choices.Count;choices.Add($"{zoom*100:0.#}%");}
   scale.ItemsSource=choices;scale.SelectedIndex=idx;updating=false;
  }
 }
}
