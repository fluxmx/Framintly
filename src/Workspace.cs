using Avalonia.VisualTree;
using Avalonia.Controls.Templates;
using Avalonia.Media.Imaging;

sealed partial class MainWindow {
 CancellationTokenSource decode=new();
 int direction=1,lastPos;
 bool rapid,overview,batchMode,loupe,usedZoom;
 long lastStep;
 readonly HashSet<Photo> selected=new();
 Photo anchor;
 readonly Border[] magnifiers=new Border[2];
 readonly Image[] magnified=new Image[2];
 readonly TextBlock progressDetail=Txt("",11,Dim);
 readonly StackPanel workspace=Row(4);
 readonly TextBlock dragText=Txt("",13,Dark);
 Border dragHint;
 // Pick the display tier before decoding. Do not show a low tier and replace
 // it on a timer. Only an actual change in pane size can require a larger tier.
 int requestedSize;
 PixelSize PreviewArea{
  get{
   var bounds=right.Bounds.Width>0?right.Bounds:stage.Bounds;
   return PixelSize.FromSize(bounds.Size,RenderScaling);
  }
 }
 bool NeedsLargerPreview(){
  if(grid||zoom!=0||s.Current==null||requestedSize==0)return false;
  var area=PreviewArea;
  if(area.Width<=pool.Viewport.Width&&area.Height<=pool.Viewport.Height)return false;
  return picture.Tag is not Frame active||!active.Fits(requestedSize,area)||
   pin!=null&&(reference.Tag is not Frame still||!still.Fits(requestedSize,area));
 }
 void PaneResized(){
  Fit();
  if(!NeedsLargerPreview())return;
  int v=epoch;
  var area=PreviewArea;
  DispatcherTimer.RunOnce(()=>{
   if(v==epoch&&area==PreviewArea&&NeedsLargerPreview())ShowFrames(v);
  },TimeSpan.FromMilliseconds(90));
 }
 void InvalidateFrames(){
  var old=decode;decode=new();old.Cancel();old.Dispose();
  long now=Environment.TickCount64;
  if(lastPos!=s.Position){
   direction=Math.Sign(s.Position-lastPos);rapid=now-lastStep<40;lastStep=now;lastPos=s.Position;
  }else rapid=false;
  HideLens();
 }
 void ShowFrames(int v){
  int size=requestedSize=zoom==0?pool.Profile.Edge:0;
  var neighbors=new List<Photo>();
  if(size>0){
   int count=pool.Profile.Ahead;
   for(int j=1;j<=count;j++){
    int delta=count>1&&j==count?-direction:j*direction;
    int i=s.Position+delta;
    if(i>=0&&i<s.Visible.Count&&s.Visible[i]!=pin)neighbors.Add(s.Visible[i]);
   }
  }
  pool.Keep(size,s.Current,pin,neighbors,PreviewArea);
  _=Paint(picture,s.Current,size,v);
  if(pin!=null)_=Paint(reference,pin,size,v);
  if(neighbors.Count>0)_=Warm(neighbors,size,decode.Token);
  if(size>0&&pin==null&&usedZoom&&pool.Profile.Workers>=4)_=PrimeZoom(s.Current,decode.Token);
 }
 async Task PrimeZoom(Photo photo,CancellationToken token){
  try{
   await Task.Delay(500,token);
   if(!busy&&overlay==null&&exitLayer==null&&!token.IsCancellationRequested&&displayed.GetValueOrDefault(picture)==photo.Key&&picture.Tag is Frame preview)
    await pool.Prime(photo,preview,token);
  }catch(Exception){/* A failed speculative decode must not disturb the preview. */}
 }
 async Task Warm(List<Photo> neighbors,int size,CancellationToken token){
  async Task Preload(Photo photo){
   try{await pool.Get(photo,size,token,true);}
   catch(Exception){/* Report unreadable photos only when the user opens them. */}
  }
  try{
   // Coalesce repeat events without delaying a request for the displayed photo.
   if(rapid)await Task.Delay(12,token);
   int parallel=Math.Max(1,pool.Profile.Workers-1);
   foreach(var batch in neighbors.Chunk(parallel)){
    if(token.IsCancellationRequested||size!=requestedSize)return;
    await Task.WhenAll(batch.Select(Preload));
   }
  }catch(OperationCanceledException){}
 }
 static string SelectionHint(string text)=>OperatingSystem.IsMacOS()?text.Replace("Ctrl","⌘"):text;
 void Skip(){
  for(int k=1;k<s.Visible.Count;k++){
   int i=(s.Position+k)%s.Visible.Count;
   if(s.Visible[i].Mark!=0)continue;
   ClearSelection();pin=null;s.Position=i;Render();return;
  }
  Notice(English?"No other unmarked shot in this view":"当前范围没有其他未标记照片");
 }
 void ClearSelection(){selected.Clear();anchor=null;batchMode=false;}
 void Selection(int i,KeyModifiers mods){
  if(i<0||i>=s.Visible.Count)return;
  var item=s.Visible[i];
  if(mods.HasFlag(KeyModifiers.Shift)){
   int a=anchor==null?s.Position:s.Visible.IndexOf(anchor);if(a<0)a=i;
   anchor=s.Visible[a];
   if((mods&(KeyModifiers.Control|KeyModifiers.Meta))==0)selected.Clear();
   int[] order=VisualOrder();
   int lo=Array.IndexOf(order,a),hi=Array.IndexOf(order,i);
   if(lo>=0&&hi>=0)for(int j=Math.Min(lo,hi);j<=Math.Max(lo,hi);j++)selected.Add(s.Visible[order[j]]);
  }else{
   if(!selected.Add(item))selected.Remove(item);anchor=item;
  }
  s.Position=i;pin=null;UpdateSelection();
 }
 int[] VisualOrder(){
  var ids=Enumerable.Range(0,s.Visible.Count);
  if(overview)return ids.OrderBy(i=>GroupOrder(s.Visible[i].Mark)).ToArray();
  if(grid&&!InSeries&&beforeCategory==null)return ids.OrderByDescending(i=>days.GetValueOrDefault(s.Visible[i].Key,""),StringComparer.Ordinal).ToArray();
  return ids.ToArray();
 }
 static int GroupOrder(int mark)=>mark==0?Prefs.Unmarked:mark==-1?Prefs.Rejected:mark;
 void UpdateSelection(){
  foreach(var b in stage.GetVisualDescendants().OfType<Button>().Concat(strip.Children.OfType<Button>())){
   if(b.Tag is Photo p)b.Background=selected.Contains(p)?C("FFC36B"):p==s.Current?Mint:ControlBg;
  }
  buttons["clear"].IsEnabled=selected.Count>0||s.Current?.Mark is not (null or 0);
  buttons["batch"].Content=selected.Count>0?(English?"Clear":"取消选择"):(batchMode?(English?"Done":"完成"):(English?"Select":"多选"));
  buttons["batch"].Background=selected.Count>0||batchMode?C("72542D"):ControlBg;
  if(selected.Count>0){
   file.Text=English?$"{selected.Count} selected    ·    {H(13)}–{H(21)}, {H(22)} / {H(7)}":$"已选择 {selected.Count} 张    ·    {H(13)}–{H(21)}、{H(22)} 分类 / {H(7)} 删除";
   Say(SelectionHint(English?"Shift range   ·   Ctrl toggle   ·   Esc clear":"Shift 连选    Ctrl 加选    Esc 取消选择"));
  }else if(anchor!=null){ClearSelection();Render();}
 }
 void MarkSelection(int mark){
  var count=selected.Count;
  s.MarkMany(s.Visible.Where(selected.Contains),mark);ClearSelection();pin=null;Render();
  Feedback($"{count}   ·   {NameOf(mark)}",mark);
 }
 void SelectTile(Button tile,int i,int v){
  var photo=s.Visible[i];tile.Tag=photo;
  if(selected.Contains(photo))tile.Background=C("FFC36B");
  Point start=default;bool armed=false,dragging=false;
  tile.AddHandler(PointerPressedEvent,(_,e)=>{
   if(epoch!=v||!e.GetCurrentPoint(tile).Properties.IsLeftButtonPressed)return;
   if(grid&&(batchMode||selected.Count>0||(e.KeyModifiers&(KeyModifiers.Control|KeyModifiers.Meta|KeyModifiers.Shift))!=0)){
    if(!overview||e.KeyModifiers!=KeyModifiers.None||!selected.Contains(photo)){
     e.Handled=true;Selection(i,e.KeyModifiers);return;
    }
   }
   if(overview){armed=true;start=e.GetPosition(root);e.Pointer.Capture(tile);e.Handled=true;}
  },RoutingStrategies.Tunnel);
  tile.AddHandler(PointerMovedEvent,(_,e)=>{
   if(!armed||epoch!=v)return;
   var point=e.GetPosition(root);
   if(!dragging&&Math.Abs(point.X-start.X)+Math.Abs(point.Y-start.Y)<6)return;
   dragging=true;dragHint.IsVisible=true;dragText.Text=selected.Count>0?$"× {selected.Count}":photo.Name;
   dragHint.Margin=new Thickness(Math.Max(0,point.X-60),Math.Max(0,point.Y-34),0,0);
  },RoutingStrategies.Tunnel);
  tile.AddHandler(PointerReleasedEvent,(_,e)=>{
   if(!armed)return;
   bool drop=dragging;armed=dragging=false;dragHint.IsVisible=false;e.Pointer.Capture(null);e.Handled=true;
   if(v!=epoch)return;
   if(!drop){if(selected.Count>0)Selection(i,KeyModifiers.Control);else OpenTile(i);return;}
   bool Over(Control c){var pt=e.GetPosition(c);return c.IsEffectivelyVisible&&new Rect(c.Bounds.Size).Contains(pt);}
   int cat=catButtons.FindIndex(b=>Over(b));
   if(cat<0&&!Over(buttons["remove"])&&!Over(buttons["clear"]))return;
   if(selected.Count==0)selected.Add(photo);
   MarkSelection(cat>=0?cat+1:Over(buttons["remove"])?-1:0);
  },RoutingStrategies.Tunnel);
  tile.PointerCaptureLost+=(_,_)=>{armed=dragging=false;dragHint.IsVisible=false;};
 }
 void OpenTile(int i){
  if(s.Visible[i]==pin){Swap();return;}
  ClearSelection();s.Position=i;grid=false;overview=false;Render();
 }
 void Overview(){
  ClearSelection();pin=null;
  if(overview){overview=grid=false;Render();return;}
  s.SetFilter(0,s.Current);overview=grid=true;hiddenRail=false;Render();
 }
 void DisplayOverview(int v){
  var groups=Enumerable.Range(0,s.Visible.Count).GroupBy(i=>s.Visible[i].Mark).OrderBy(g=>GroupOrder(g.Key));
  var rows=new List<(int mark,int count,int[] ids)>();int focus=0;
  foreach(var group in groups){
   bool first=true;
   foreach(var ids in group.Chunk(4)){
    if(ids.Contains(s.Position))focus=rows.Count;
    rows.Add((group.Key,first?group.Count():0,ids));first=false;
   }
  }
  var list=new ListBox{ItemsSource=rows,BorderThickness=new Thickness(0),Background=Body,Focusable=false};
  list.ItemTemplate=new FuncDataTemplate<(int mark,int count,int[] ids)>((row,_)=>{
   var line=Stack(4);if(v!=epoch||row.ids==null)return line;
   if(row.count>0)Add(line,Txt($"{NameOf(row.mark)}     ·     {row.count}",14,Tone(row.mark)));
   var cells=Add(line,new UniformGrid{Rows=1,Columns=4});
   foreach(var i in row.ids){var tile=Tile(i,v,true);tile.Margin=new Thickness(3);Add(cells,tile);}
   return line;
  });
  gallery.VerticalScrollBarVisibility=ScrollBarVisibility.Disabled;gallery.Content=list;
  Dispatcher.UIThread.Post(()=>{if(epoch==v)list.ScrollIntoView(focus);},DispatcherPriority.Loaded);
  Say(SelectionHint(English?"Drag shots to a category   ·   Ctrl / Shift to select":"拖到右侧分类调整标记    ·    Ctrl 多选    Shift 连选"));
 }
 void ToggleLens(){
  if(pin==null)return;
  loupe=!loupe;LensState();HideLens();
  if(!loupe&&zoom==0)Render();
  if(loupe)Feedback(English?"Point at either photo to magnify both":"将指针移到任一照片上查看对应细节",0);
 }
 void LensState(){
  if(pin==null)loupe=false;
  buttons["lens"].IsVisible=pin!=null;buttons["lens"].Background=loupe?C("285348"):ControlBg;
 }
 void HideLens(){
  anchorText.IsVisible=activeText.IsVisible=pin!=null&&!grid;
  foreach(var lens in magnifiers)if(lens!=null){lens.IsVisible=false;((Image)((Canvas)lens.Child).Children[0]).Source=null;}
 }
 void PointLens(Image source,Point pt){
  if(!loupe||pin==null||grid||source.Source==null||source.Width<=0||source.Height<=0)return;
  double u=pt.X/source.Width,v=pt.Y/source.Height;
  if(u<0||v<0||u>1||v>1){HideLens();return;}
  for(int i=0;i<2;i++){
   var img=i==0?reference:picture;var dest=magnified[i];
   if(img.Tag is not Frame f){HideLens();return;}
   var lens=magnifiers[i];lens.IsVisible=true;
   anchorText.IsVisible=activeText.IsVisible=v<.5;
   lens.VerticalAlignment=v<.5?VerticalAlignment.Bottom:VerticalAlignment.Top;
   dest.Source=img.Source;double ratio=Math.Max(1,img.Width*2*RenderScaling/f.Width);
   dest.Width=f.Width*ratio/RenderScaling;dest.Height=f.Height*ratio/RenderScaling;
   Canvas.SetLeft(dest,Math.Clamp(102-u*dest.Width,Math.Min(0,204-dest.Width),0));
   Canvas.SetTop(dest,Math.Clamp(102-v*dest.Height,Math.Min(0,204-dest.Height),0));
  }
  if(zoom==0&&(!originals.ContainsKey(picture)||!originals.ContainsKey(reference)))_=LensOriginals(epoch);
 }
 int lensJob=-1;
 async Task LensOriginals(int v){
  if(lensJob==v)return;lensJob=v;
  foreach(var (img,p) in new[]{(picture,s.Current),(reference,pin)}){
   if(v!=epoch||!loupe||p==null)return;
   if(originals.ContainsKey(img))continue;
   await Paint(img,p,0,v);
   if(v!=epoch||!loupe)return;
   var i=img==picture?1:0;
   if(magnifiers[i].IsVisible)magnified[i].Source=img.Source;
  }
 }
 void SetPanel(){
  Command(top,"skip","",Skip);
  Command(quick,"selectAll","",()=>{selected.UnionWith(s.Visible);UpdateSelection();}).Padding=new Thickness(7,4);
  Command(top,"batch","",()=>{if(batchMode||selected.Count>0){ClearSelection();Render();return;}pin=null;batchMode=true;grid=true;Render();});
  Command(top,"export","",()=>_=Run(Export));
  Command(quick,"lens","",ToggleLens).Padding=new Thickness(8,4);
  Command(workspace,"full","",()=>{if(!fullscreen){overview=grid=false;ClearSelection();}Full();});
  Command(workspace,"similar","",()=>{if(fullscreen)Full();_=Run(Similar);});
  Command(workspace,"overview","",()=>{if(fullscreen)Full();Overview();});
  foreach(var button in workspace.Children.OfType<Button>()){button.FontSize=12;button.Padding=new Thickness(12,5);button.Background=Brushes.Transparent;}
  dragHint=Add(root,Box(dragText,Mint,9,5,6));
  dragHint.IsHitTestVisible=false;dragHint.IsVisible=false;dragHint.HorizontalAlignment=HorizontalAlignment.Left;dragHint.VerticalAlignment=VerticalAlignment.Top;
  for(int i=0;i<2;i++){
   var canvas=new Canvas{ClipToBounds=true,Width=204,Height=204};
   magnified[i]=Add(canvas,new Image{Stretch=Stretch.Fill});
   var lens=magnifiers[i]=Add(view,Box(canvas,Body,0,0,6));
   lens.IsHitTestVisible=false;lens.Margin=new Thickness(10);lens.BorderBrush=i==0?Dim:Mint;lens.BorderThickness=new Thickness(2);
   lens.IsVisible=false;lens.HorizontalAlignment=HorizontalAlignment.Center;Grid.SetColumn(lens,i);
   var img=i==0?reference:picture;
   img.PointerMoved+=(_,e)=>PointLens(img,e.GetPosition(img));
   img.PointerExited+=(_,_)=>HideLens();
  }
  var resize=Add(stage,new Border{HorizontalAlignment=HorizontalAlignment.Left,Width=6,Background=Brushes.Transparent,Cursor=new Cursor(StandardCursorType.SizeWestEast)});
  bool dragging=false;
  resize.PointerPressed+=(_,e)=>{if(thumbPane.IsVisible){dragging=true;e.Pointer.Capture(resize);e.Handled=true;}};
  resize.PointerMoved+=(_,e)=>{if(dragging)thumbPane.Width=cfg.StripWidth=Math.Clamp((int)e.GetPosition(thumbPane).X,84,210);};
  resize.PointerReleased+=(_,e)=>{if(dragging){dragging=false;e.Pointer.Capture(null);s.WriteSettings();}};
  resize.PointerCaptureLost+=(_,_)=>dragging=false;
  thumbPane.Width=Math.Clamp(cfg.StripWidth,84,210);
  AddHandler(PointerMovedEvent,(_,e)=>{
   if(!fullscreen||busy||overlay!=null||exitLayer!=null)return;
   double y=e.GetPosition(this).Y;
   if(y<=8){chrome.IsVisible=true;bar.IsVisible=tools.IsVisible=true;}
   if(y>144){chrome.IsVisible=false;bar.IsVisible=tools.IsVisible=false;}
  },RoutingStrategies.Tunnel);
  hiddenRail=cfg.RailHidden;bar.IsVisible=!cfg.ToolbarHidden;
  if(cfg.WasMaximized)WindowState=WindowState.Maximized;
  if(cfg.WindowWidth>=960&&cfg.WindowHeight>=590&&Screens.ScreenFromPoint(new PixelPoint(cfg.WindowX+90,cfg.WindowY+20)) is {} screen){
   var area=screen.WorkingArea;
   Width=Math.Max(960,Math.Min(cfg.WindowWidth,area.Width/screen.Scaling));
   Height=Math.Max(590,Math.Min(cfg.WindowHeight,area.Height/screen.Scaling));
   Position=new PixelPoint(Math.Clamp(cfg.WindowX,area.X,Math.Max(area.X,area.Right-(int)(Width*screen.Scaling))),Math.Clamp(cfg.WindowY,area.Y,Math.Max(area.Y,area.Bottom-(int)(Height*screen.Scaling))));
   WindowStartupLocation=WindowStartupLocation.Manual;
  }
 }
 void SaveBeforeExit(bool discard=false){
   if(WindowState==WindowState.Normal){
    cfg.WindowX=Position.X;cfg.WindowY=Position.Y;cfg.WindowWidth=Bounds.Width;cfg.WindowHeight=Bounds.Height;
   }
   cfg.WasMaximized=(fullscreen?previous:WindowState)==WindowState.Maximized;
   cfg.ToolbarHidden=!(fullscreen?oldBar:bar.IsVisible);cfg.RailHidden=hiddenRail;s.WriteSettings();
   if(discard)s.DiscardProgress();else s.Save();
 }
 DockPanel chrome;
 void WorkspaceState(){
  workspace.IsVisible=s.Opened;
  foreach(var key in new[]{"batch","skip","export"})buttons[key].IsVisible=s.Opened;
  buttons["selectAll"].IsVisible=grid;buttons["selectAll"].Content=SelectionHint(English?"All  Ctrl+A":"全选  Ctrl+A");
  buttons["skip"].Content=English?"Skip":"跳到未标记";Tip(buttons["skip"],(English?"Next unmarked":"下一张未标记照片")+SelectionHint("   Ctrl + ↓"));
  buttons["export"].Content=English?"Export":"导出";
  buttons["full"].Content=fullscreen?(English?"Exit":"退出沉浸"):(English?"Focus":"沉浸选片");
  buttons["full"].Background=fullscreen?C("28443F"):Brushes.Transparent;
  buttons["overview"].Content=overview?(English?"Back":"返回选片"):(English?"Overview":"整理总览");
  buttons["overview"].Background=overview?C("28443F"):Brushes.Transparent;
  buttons["similar"].Background=InSeries?C("28443F"):Brushes.Transparent;
  buttons["similar"].Content=InSeries?(English?"All shots":"全部照片"):(English?"Bursts":"连拍选优");
  buttons["lens"].Content=English?"Loupe":"放大镜";
  buttons["grid"].Content=(grid?L("大图  "):L("网格  "))+H(9);
  buttons["batch"].IsEnabled=s.Current!=null;
  foreach(var key in new[]{"skip","batch","export"})buttons[key].Padding=new Thickness(Bounds.Width<1090?7:10,7);
  filter.IsVisible=!overview&&!InSeries;
  LensState();
  chrome.IsVisible=!fullscreen;
  if(fullscreen){bar.IsVisible=tools.IsVisible=false;dataLine.IsVisible=false;}
  buttons["compare"].IsVisible=s.Opened&&!overview;
  if(batchMode||selected.Count>0)UpdateSelection();
  else buttons["batch"].Content=English?"Select":"多选";
  if(!batchMode&&selected.Count==0)buttons["batch"].Background=ControlBg;
 }
 static string CsvCell(string value){
  value??="";
  if(value.TrimStart().Length>0&&"=+-@".Contains(value.TrimStart()[0]))value="'"+value;
  return "\""+value.Replace("\"","\"\"")+"\"";
 }
 string[] CsvRows()=>new[]{"JPEG,RAW,Mark,Category"}.Concat(s.Album.Pics.Select(p=>string.Join(",",CsvCell(p.J),CsvCell(p.R),p.Mark.ToString(),CsvCell(NameOf(p.Mark))))).ToArray();
 async Task Export(){
  var dest=await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions{Title=English?"Export review":"导出选片结果",SuggestedFileName="Framintly-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".csv",DefaultExtension="csv"});
  if(dest?.TryGetLocalPath() is not string path)return;
  if(!path.EndsWith(".csv",StringComparison.OrdinalIgnoreCase))path+=".csv";
  var rows=CsvRows();
  using var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None);
  using var writer=new StreamWriter(output,new System.Text.UTF8Encoding(true));
  foreach(var line in rows)await writer.WriteLineAsync(line);
  await writer.FlushAsync();Notice(English?"Review exported":"选片结果已导出");
 }
}
