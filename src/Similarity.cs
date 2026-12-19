using SkiaSharp;
using System.Numerics;

sealed class Similarity {
 public readonly List<Photo[]> Groups=new();
 public int Compared,Skipped,Decoded;
 internal static (string prefix,long number)? Sequence(string path){
  string stem=Path.GetFileNameWithoutExtension(path);
  int i=stem.Length;
  while(i>0&&char.IsAsciiDigit(stem[i-1]))i--;
  if(i==stem.Length||!long.TryParse(stem.AsSpan(i),out long n))return null;
  return (stem[..i].ToUpperInvariant(),n);
 }
 // dHash captures edges. Compare the RGB blocks too so matching outlines alone cannot form a group.
 sealed record Fingerprint(int Orientation,ulong Hash,SKColor[] Blocks,Shot Meta){
  public bool Matches(Fingerprint other,int mode,bool anchor=false){
   if(other==null||Orientation!=other.Orientation)return false;
   int bits=BitOperations.PopCount(Hash^other.Hash);
   if(Meta.Taken is DateTime time&&other.Meta.Taken is DateTime prior&&Math.Abs((time-prior).TotalSeconds)>(anchor?180:mode switch{0=>5,2=>90,_=>25}))return false;
   if(Meta.Focal is double a1&&other.Meta.Focal is double b1&&Math.Max(a1,b1)>Math.Min(a1,b1)*(mode switch{0=>1.08,2=>1.75,_=>1.32}))return false;
   int allowance=mode switch{0=>-6,2=>5,_=>0};
   if(bits>(anchor?21:16)+allowance)return false;
   int diff=0,local=0;
   for(int i=0;i<Blocks.Length;i++){
    var a=Blocks[i];var b=other.Blocks[i];
    int delta=Math.Abs(a.Red-b.Red)+Math.Abs(a.Green-b.Green)+Math.Abs(a.Blue-b.Blue);diff+=delta;if(delta>144)local++;
   }
   return local<=(anchor?18:11)+allowance&&diff<=Blocks.Length*3*((anchor?32:bits<=8?29:21)+allowance);
  }
 }
 static Fingerprint Read(string file){
  var small=Embedded.Preview(file,true,out int orientation);
  using var thumb=Embedded.Codec(small,64,512);
  using var fallback=thumb==null?SKCodec.Create(File.OpenRead(file)):null;
  var codec=thumb??fallback;
  if(codec==null)return null;
  if(thumb==null)orientation=(int)codec.EncodedOrigin;
  var dims=codec.GetScaledDimensions(Math.Min(1f,160f/Math.Max(1,Math.Max(codec.Info.Width,codec.Info.Height))));
  if((long)dims.Width*dims.Height>4000000)return null;
  using var bm=new SKBitmap(dims.Width,dims.Height,SKColorType.Bgra8888,SKAlphaType.Opaque);
  if(codec.GetPixels(bm.Info,bm.GetPixels())!=SKCodecResult.Success)return null;
  using var tiny=bm.Resize(new SKImageInfo(9,8),SKFilterQuality.Medium);
  if(tiny==null)return null;
  var pixels=tiny.Pixels;
  static int Y(SKColor c)=>c.Red*3+c.Green*6+c.Blue;
  ulong bits=0;
  for(int i=0;i<72;i++)if(i%9!=8)bits=(bits<<1)|(Y(pixels[i])>Y(pixels[i+1])?1UL:0UL);
  return new Fingerprint(orientation<=1?1:orientation,bits,pixels,Shot.Read(file));
 }
 public static Similarity Find(IEnumerable<Photo> photos,CancellationToken token,Action<int,int> report,int precision=1){
  var result=new Similarity();
  var items=photos.Where(p=>p.Issue=="").Select(p=>(photo:p,id:Sequence(p.J))).Where(p=>p.id.HasValue)
    .OrderBy(p=>p.id.Value.prefix,StringComparer.Ordinal).ThenBy(p=>p.id.Value.number).ToArray();
  bool Near(int a,int b)=>b>=0&&b<items.Length&&items[a].id.Value.prefix==items[b].id.Value.prefix&&Math.Abs(items[a].id.Value.number-items[b].id.Value.number)<=4;
  var samples=new Fingerprint[items.Length];
  var group=new int[items.Length];var sets=new List<List<int>>();
  for(int i=0;i<items.Length;i++){
   token.ThrowIfCancellationRequested();
   if(i%12==0)report(i,items.Length);
   if(!Near(i,i-1)&&!Near(i,i+1))continue;
   try{samples[i]=Read(items[i].photo.J);}
   catch(Exception e)when(e is IOException or ArgumentException or UnauthorizedAccessException or InvalidDataException){}
   if(samples[i]==null){result.Skipped++;continue;}
   result.Decoded++;
   for(int j=i-1;j>=Math.Max(0,i-4)&&Near(i,j);j--){
    if(samples[j]==null)continue;
    result.Compared++;
    if(!samples[i].Matches(samples[j],precision))continue;
    if(group[j]==0){sets.Add(new List<int>{j});group[j]=sets.Count;}
    var set=sets[group[j]-1];
     if(set[0]!=j&&!samples[i].Matches(samples[set[0]],precision,true))continue;
    set.Add(i);group[i]=group[j];break;
   }
  }
  foreach(var set in sets.OrderBy(g=>g[0]))result.Groups.Add(set.Select(i=>items[i].photo).ToArray());
  return result;
 }
}
sealed partial class MainWindow {
 Similarity matches;
 Album indexed;
 int[] boundaries=Array.Empty<int>();
 readonly StackPanel seriesTools=Row(4);
 bool InSeries=>s.Filter==-1&&matches!=null&&indexed==s.Album;
 int SeriesIndex=>Math.Max(0,Array.FindLastIndex(boundaries,n=>n<=s.Position));
 void SeriesStep(int step){
  if(!InSeries)return;
  var id=Math.Clamp(SeriesIndex+step,0,boundaries.Length-1);
  if(SeriesIndex==id)return;
  ClearSelection();pin=null;s.Position=boundaries[id];Render();
 }
 void ExitSeries(){
  ClearSelection();var keep=s.Current;s.SetFilter(0,keep);grid=false;pin=null;Render();
 }
 async Task Similar(){
  if(InSeries){ExitSeries();return;}
  if(s.Album.Pics.Count<2)return;
  if(indexed!=s.Album||matches==null){
   Modal(English?"Find similar shots":"识别相似照片",530);
   Note(English?"Checking nearby numbers with the same filename prefix. Compare structure and color, plus capture time and focal length when available. No marks will change.":"只比较同一文件名前缀、序号相差不超过 4 的照片。结合画面结构、色彩及可用的拍摄时间和焦距分组，不改变任何标记。");
   var bar=Add(panel,new ProgressBar{Height=5,Foreground=Mint,Maximum=1});
   var info=Note(English?"Reading previews…":"正在读取预览…",Mint);
   var card=overlay;
   using var cancel=new CancellationTokenSource();
   void Stop(object sender,Avalonia.VisualTreeAttachmentEventArgs e)=>cancel.Cancel();
   card.DetachedFromVisualTree+=Stop;
   Add(actions,Btn(L("取消"),Dismiss));
   var album=s.Album;
   try{
    var found=await Task.Run(()=>Similarity.Find(album.Pics,cancel.Token,(done,total)=>Dispatcher.UIThread.Post(()=>{
     if(card!=overlay)return;
     bar.Value=done/(double)Math.Max(total,1);info.Text=$"{done} / {total}";
    }),cfg.Precision));
    if(card!=overlay||album!=s.Album)return;
    indexed=album;matches=found;Dismiss();
   }catch(OperationCanceledException){return;}finally{card.DetachedFromVisualTree-=Stop;}
  }
  if(matches.Groups.Count==0){
   Message(English?"No similar shots found":"未找到相似组",English?"Check that filenames end in nearby sequence numbers. You can still compare any two photos with Compare.":"请确认文件名末尾是相邻编号。仍可用「对比」手动比较照片。");return;
  }
  ClearSelection();overview=false;
  var current=s.Current;
  boundaries=new int[matches.Groups.Count];
  var visible=new List<Photo>();
  for(int n=0;n<boundaries.Length;n++){boundaries[n]=visible.Count;visible.AddRange(matches.Groups[n]);}
  s.Visible=visible;s.Position=Math.Max(0,visible.IndexOf(current));s.Filter=-1;
  grid=true;pin=null;zoom=0;cx=cy=.5;Render();
 }
 void SeriesBar(){
  bool grouped=InSeries;
  buttons["similar"].Content=grouped?(English?"All shots":"全部照片"):(English?"Similar":"相似组");
  buttons["similar"].IsEnabled=s.Album.Pics.Count>1;
  buttons["similar"].Background=grouped?C("28443F"):ControlBg;
  seriesTools.IsVisible=grouped;filter.IsVisible=!grouped;
  if(!grouped)return;
  int i=SeriesIndex;
  buttons["prevSet"].IsEnabled=i>0;
  buttons["nextSet"].IsEnabled=i+1<boundaries.Length;
  buttons["setList"].Content=(English?"Set ":"相似组 ")+$"{i+1} / {boundaries.Length}";
  if(pin!=null&&!matches.Groups[i].Contains(pin))pin=null;
 }
 sealed record PairRow(int Start,int Count,int Second,int Part);
 void SetGrid(int v){
  var rows=new List<PairRow>();int focus=0;
  for(int g=0;g<matches.Groups.Count;g++){
   int n=matches.Groups[g].Length;
   bool pair=n<=3&&g+1<boundaries.Length&&matches.Groups[g+1].Length<=3;
   int end=pair?g+1:g;
   for(int part=0;part<n;part+=4){
    if(s.Position>=boundaries[g]+part&&s.Position<(pair?boundaries[end]+matches.Groups[end].Length:boundaries[g]+part+Math.Min(n-part,4)))focus=rows.Count;
    rows.Add(new PairRow(g,Math.Min(4,n-part),pair?end:-1,part));
   }
   if(pair)g++;
  }
  var box=new ListBox{Background=Body,BorderThickness=new Thickness(0),ItemsSource=rows,Focusable=false};
  box.ItemTemplate=new Avalonia.Controls.Templates.FuncDataTemplate<PairRow>((row,_)=>{
   if(v!=epoch||row==null)return new Border();
   var layout=new Grid{ColumnDefinitions=new ColumnDefinitions(row.Second<0?"*":"*,*"),ColumnSpacing=12};
   void Card(int id,int col,int offset,int count){
    int start=boundaries[id]+offset;
    var card=Stack(7);var header=Add(card,new DockPanel{Margin=new Thickness(4,0)});
    var compare=Docked(header,Btn(English?"Compare":"对比",()=>{
     if(v!=epoch)return;
     s.Position=boundaries[id]+Math.Min(offset,matches.Groups[id].Length-2);Compare();
    }),Dock.Right);
    compare.Padding=new Thickness(10,3);compare.FontSize=12;compare.Foreground=Mint;
    int length=matches.Groups[id].Length;
    var heading=(English?"Set ":"相似组 ")+(id+1).ToString("D2");
    var tag=Docked(header,Txt(heading,13,Ink),Dock.Left);tag.FontWeight=FontWeight.SemiBold;
    Add(header,Txt("    "+(length>4?$"{offset+1}–{offset+count} / ":"")+length+(English?" photos":" 张"),12,Dim));
    var cells=Add(card,new UniformGrid{Rows=1,Columns=row.Second<0?Math.Max(2,count):count});
    for(int k=start;k<start+count;k++){
     var tile=Tile(k,v,true);tile.Margin=new Thickness(3,0);
     tile.Height=row.Second<0?200:170;Add(cells,tile);
    }
    var frame=Add(layout,Box(card,Surface,7,8,9));
    Grid.SetColumn(frame,col);
   }
   Card(row.Start,0,row.Part,row.Count);
   if(row.Second>=0)Card(row.Second,1,0,matches.Groups[row.Second].Length);
   return layout;
  });
  gallery.VerticalScrollBarVisibility=ScrollBarVisibility.Disabled;gallery.Content=box;
  Dispatcher.UIThread.Post(()=>{if(v==epoch)box.ScrollIntoView(focus);},DispatcherPriority.Loaded);
  Say((English?$"Similar   ·   {boundaries.Length} sets   ·   {s.Visible.Count} photos   ·   Shift ↑ ↓ to change sets":$"相似照片    {boundaries.Length} 组   ·   {s.Visible.Count} 张     Shift ↑ ↓ 切换组")+
   (matches.Skipped==0?"":English?$"    Skipped {matches.Skipped}":$"    跳过 {matches.Skipped} 张"));
 }
}
