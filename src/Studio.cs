using Avalonia.Media.Imaging;
using Avalonia.Controls.Shapes;
sealed partial class MainWindow {
 readonly TextBlock[] numbers=new TextBlock[Prefs.GroupCount],names=new TextBlock[Prefs.GroupCount];
 readonly TextBlock anchorText=Txt("",12),activeText=Txt("",12,Mint);
 readonly Border hero=new(){HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,0,188)};
 readonly Grid editBar=new(){ColumnDefinitions=new ColumnDefinitions("*,*"),ColumnSpacing=5};
 bool hiddenRail;
 void BuildRail(){
  for(int i=0;i<Prefs.GroupCount;i++){
   var row=new DockPanel();

   numbers[i]=Txt("",12,Tone(i+1));numbers[i].TextAlignment=TextAlignment.Center;numbers[i].FontWeight=FontWeight.SemiBold;
   var tag=Docked(row,Box(numbers[i],C("191F26"),4,1,4),Dock.Left);
   tag.MinWidth=23;tag.MaxWidth=62;tag.VerticalAlignment=VerticalAlignment.Center;tag.Margin=new Thickness(0,0,6,0);
   names[i]=Add(row,Txt("",12.5));names[i].Margin=new Thickness(0,0,1,0);
   catButtons[i].Content=row;
  }
 }
 void StyleStudio(){
  BuildRail();ToolIcons();StudioWelcome();
  leaveCategory.Click+=(_,_)=>LeaveCategory();
  pool.OnScreen=f=>ReferenceEquals(picture.Tag,f)||ReferenceEquals(reference.Tag,f);
  progress.FontWeight=FontWeight.SemiBold;categoryTitle.Foreground=Dim;categoryTitle.FontSize=12;
  file.FontWeight=FontWeight.SemiBold;
  foreach(string key in new[]{"loose","grid","full","keys","settings","restore","compare"}){
   var btn=buttons[key];btn.Background=Brushes.Transparent;btn.Padding=new Thickness(8,7);
  }
  foreach(string key in new[]{"undo","clear","recent","remove","apply"}){
   var btn=buttons[key];btn.FontSize=12;btn.MinHeight=0;btn.Padding=new Thickness(6,3);
   btn.Resources["ButtonBackgroundDisabled"]=C("222831");
   btn.Resources["ButtonForegroundDisabled"]=C("7D8A99");
  }
  auto.Resources["CheckBoxCheckBackgroundFillChecked"]=C("217D69");
  buttons["remove"].Background=C("302127");
  buttons["apply"].FontWeight=FontWeight.SemiBold;
  buttons["prevSet"].FontSize=16;buttons["nextSet"].FontSize=16;

  using var logo=typeof(MainWindow).Assembly.GetManifestResourceStream("PhotoSelectIcon");
  hero.Child=new Image{Source=new Bitmap(logo),Width=78,Height=78};
  Add(stage,hero);
  Grid.SetColumn(activeText,1);
  foreach(var label in new[]{anchorText,activeText}){
   label.Margin=new Thickness(12);label.VerticalAlignment=VerticalAlignment.Top;label.HorizontalAlignment=HorizontalAlignment.Left;
   label.IsHitTestVisible=false;label.Background=C("151B21");label.Padding=new Thickness(9,5);
   Add(view,label);
  }
 }
 void StudioState(Photo current){
  bool comparing=pin!=null&&!grid;
  leaveCategory.Content=English?"← Back":"← 返回";leaveCategory.IsVisible=beforeCategory!=null;buttons["swap"].IsVisible=comparing;
  anchorText.IsVisible=activeText.IsVisible=comparing;
  if(comparing){
   anchorText.Text=(English?"Pinned   ":"参考   ")+pin.Name;
   activeText.Text=(English?"Marking   ":"当前   ")+current?.Name;
  }
  buttons["grid"].Background=grid?C("28443F"):Brushes.Transparent;
  buttons["compare"].Background=comparing?C("28443F"):Brushes.Transparent;
  buttons["zoom"].IsVisible=scale.IsVisible=!grid;
  caption.IsVisible=s.Opened&&!fullscreen;
  hero.IsVisible=!s.Opened;
  side.IsVisible=(s.Opened||OperatingSystem.IsMacOS())&&!fullscreen&&!hiddenRail;
  buttons["side"].IsVisible=s.Opened||OperatingSystem.IsMacOS();
  buttons["side"].Content=side.IsVisible?L("收起分类"):L("展开分类");
  tools.IsVisible=bar.IsVisible&&s.Opened;
  total.IsVisible=s.Opened;
  var resume=(Button)stage.Children.OfType<StackPanel>().First().Children[3];
  resume.IsVisible=!s.Opened&&cfg.J.Length>0;
  if(resume.IsVisible){resume.Content=(English?"Resume   ":"继续上次选片    ")+System.IO.Path.GetFileName(cfg.J);Tip(resume,cfg.J);}
  foreach(string k in new[]{"similar","grid","compare","full"})buttons[k].IsVisible=s.Opened;
  buttons["keys"].Padding=new Thickness(Bounds.Width<1090?5:10,7);
 }
 void RailActions(){
  for(int i=0;i<Prefs.GroupCount;i++){
   numbers[i].Foreground=Tone(i+1);numbers[i].Text=H(13+i);names[i].Text=NameOf(i+1);Tip(catButtons[i],names[i].Text);
  }
  buttons["undo"].Content=(English?"Undo":"撤销")+"  "+H(6);
  buttons["clear"].Content=(English?"Clear":"清除")+"  "+H(8);
  Tip(buttons["undo"],OperatingSystem.IsMacOS()?"⌘ Z":"Ctrl + Z");
  Tip(buttons["clear"],L("清除标记"));
  Tip(buttons["similar"],English?"Match nearby sequence numbers by image content":"按相邻序号和画面内容查找相似照片");
  Tip(buttons["setList"],English?"Review all sets":"查看全部相似组");
  Tip(buttons["prevSet"],(English?"Previous set":"上一组")+"   Shift ↑");
  Tip(buttons["nextSet"],(English?"Next set":"下一组")+"   Shift ↓");
 }
 void ToolIcons(){
  foreach(var (id,path) in new Dictionary<string,string>{
   ["open"]="M2 5H9L11 7H22V20H2Z M2 10H22",
   ["loose"]="M3 7H21 M9 7V4H15V7 M6 7L7 21H17L18 7 M10 11V17 M14 11V17",
   ["similar"]="M8 4H21V16H8Z M4 8H3V21H16V20 M10 13L13 10L15 12L18 9",
   ["grid"]="M3 3H10V10H3Z M14 3H21V10H14Z M3 14H10V21H3Z M14 14H21V21H14Z",
   ["compare"]="M3 5H9V19H3Z M15 5H21V19H15Z M12 2V22",
   ["full"]="M3 9V3H9 M15 3H21V9 M21 15V21H15 M9 21H3V15",
   ["restore"]="M3 5H9L15 12H21 M3 19H9L15 12 M17 8L21 12L17 16",
   ["settings"]="M3 7H6 M11 7H21 M6 5H11V9H6Z M3 17H13 M18 17H21 M13 15H18V19H13Z"
  }){
   if(id=="full"||id=="similar")continue;
   var button=buttons[id];var data=Geometry.Parse(path);
   button.ContentTemplate=new Avalonia.Controls.Templates.FuncDataTemplate<string>((text,_)=>{
    var line=Row(6);
    var glyph=Add(line,new Avalonia.Controls.Shapes.Path{Data=data,StrokeThickness=1.7,Stroke=id=="open"?Dark:Dim,Width=15,Height=15,Stretch=Stretch.Uniform});
    glyph.IsVisible=id=="open"||!English||id is "similar" or "compare" or "grid";
    Add(line,Txt(text,13,id=="open"?Dark:Ink));return line;
   });
  }
 }
 void StudioWelcome(){
  var welcome=stage.Children.OfType<StackPanel>().First();
  welcome.Margin=new Thickness(0,72,0,0);
  ((TextBlock)welcome.Children[0]).FontWeight=FontWeight.SemiBold;
  ((TextBlock)welcome.Children[1]).HorizontalAlignment=HorizontalAlignment.Center;
  var open=(Button)welcome.Children[2];open.Padding=new Thickness(26,11);open.Margin=new Thickness(0,8,0,0);
  var resume=Add(welcome,Btn("",()=>_=Run(()=>Open(cfg.J,cfg.R))));
  resume.HorizontalAlignment=HorizontalAlignment.Center;resume.Background=Brushes.Transparent;resume.Foreground=Mint;
  resume.MaxWidth=460;
  hero.Margin=new Thickness(0,0,0,220);
  foreach(string key in new[]{"a0","a1","a2","a3","a4","pg0","pg1","esc","swap"}){
   buttons[key].ContentTemplate=new Avalonia.Controls.Templates.FuncDataTemplate<string>((text,_)=>{
    var parts=text.Split("  ",StringSplitOptions.RemoveEmptyEntries);
    var row=Row(7);Add(row,Txt(parts[0],12,Dim));
    if(parts.Length>1)Add(row,Box(Txt(parts[^1],11,Ink),ControlBg,6,2,4));
    return row;
   });
   buttons[key].Padding=new Thickness(8,4);
  }
 }
}
