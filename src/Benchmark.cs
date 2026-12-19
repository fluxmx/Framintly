using Avalonia.Media.Imaging;
using Avalonia.VisualTree;

sealed partial class MainWindow {
 public async Task Benchmark(string source,string output){
  if(OperatingSystem.IsWindows()&&Environment.GetEnvironmentVariable("FRAMINTLY_LONG_CHECK")=="1"){
   using var process=Process.GetCurrentProcess();
   long mask=process.ProcessorAffinity.ToInt64(),first=mask&-mask,rest=mask^first;
   process.ProcessorAffinity=(IntPtr)(first|(rest&-rest));
   File.WriteAllText(Path.Combine(output,"bench.txt"),"CPU affinity mask "+process.ProcessorAffinity+"\n");
  }
  var clock=Stopwatch.StartNew();
  void Log(string message)=>File.AppendAllText(Path.Combine(output,"bench.txt"),message+Environment.NewLine);
  async Task WaitFor(Func<bool> done){
   var start=clock.ElapsedMilliseconds;
   while(!done()){if(clock.ElapsedMilliseconds-start>60000)throw new TimeoutException(status.Text);await Task.Delay(8);}
  }
  async Task Snap(string title){
   await Task.Delay(250);UpdateLayout();
   using var bmp=new RenderTargetBitmap(new PixelSize((int)Bounds.Width,(int)Bounds.Height),new Vector(96,96));
   bmp.Render(this);bmp.Save(Path.Combine(output,title+".png"));
  }
  if(Environment.GetEnvironmentVariable("FRAMINTLY_LONG_CHECK")=="1")cfg.Performance=1;
  await Open(source,source);
  Log($"profile {pool.Profile}");
  var scan=clock.ElapsedMilliseconds;
  await WaitFor(()=>picture.Source!=null);
  Log($"pairs={s.Album.Pics.Count(p=>p.R!=null)} of {s.Visible.Count} scan={scan} first={clock.ElapsedMilliseconds}ms");
  await WaitFor(()=>strip.GetVisualDescendants().OfType<Image>().Count(i=>i.Source!=null)==stripSlots&&stripSlots>0);
  Log($"strip={clock.ElapsedMilliseconds}ms");
  Log($"pane={right.Bounds.Size*RenderScaling} fit={picture.Width*RenderScaling:0}x{picture.Height*RenderScaling:0} preview={((Frame)picture.Tag).Image.PixelSize}");
  if(Environment.GetEnvironmentVariable("FRAMINTLY_CACHE_CHECK")=="1"){
   // Time until the requested frame is bound, including the UI work done by Go.
   bool Current()=>displayed.GetValueOrDefault(picture)==s.Current.Key;
   bool Original()=>originals.GetValueOrDefault(picture)==s.Current.Key;
   int Edge()=>Math.Max(((Frame)picture.Tag).Image.PixelSize.Width,((Frame)picture.Tag).Image.PixelSize.Height);
   async Task Measure(string label,int delta,int count,int settle){
    var times=new List<long>();int immediate=0;
    for(int i=0;i<count;i++){
     if(settle>0)await Task.Delay(settle);
     long start=clock.ElapsedMilliseconds;Go(delta);
     if(Current())immediate++;
     await WaitFor(Current);
     times.Add(clock.ElapsedMilliseconds-start);
    }
    times.Sort();
    Log($"{label}: bound synchronously {immediate}/{count}, median {times[count/2]} ms, p95 {times[(int)Math.Ceiling(count*.95)-1]} ms, total {times.Sum()} ms");
   }
   await Measure("paced forward",1,24,160);
   Log($"fwd end: pane={right.Bounds.Size*RenderScaling}, fit={picture.Width*RenderScaling:0}x{picture.Height*RenderScaling:0} edge={Edge()}, cached={pool.Bytes/1048576} MiB");
   await Measure("backtrack",-1,24,0);
   s.Position=60;Render();await WaitFor(Current);
   object original=null;
   for(int i=1;i<=2;i++){
    long start=clock.ElapsedMilliseconds;Zoom(1);await WaitFor(Original);
    Log($"zoom {i}: {clock.ElapsedMilliseconds-start} ms");
    if(i==1)original=picture.Tag;
    else if(((Frame)original).Cached&&!ReferenceEquals(original,picture.Tag))throw new Exception("cached original decoded again");
    Zoom(0);await WaitFor(Current);
   }
   // Simulate a large display even with a small or headless desktop.
   right.Width=2400/RenderScaling;right.Height=2160/RenderScaling;
   UpdateLayout();await Task.Delay(400);
   for(int i=0;i<2;i++){
    s.Position=42;var start=clock.ElapsedMilliseconds;Render();await WaitFor(Current);
    int edge=Edge();var first=clock.ElapsedMilliseconds-start;var initial=picture.Tag;
    await Task.Delay(1250);
    Log($"large {i+1}: pane={right.Bounds.Size*RenderScaling}, first={first} ms edge={edge}, final={Edge()}, replaced={!ReferenceEquals(initial,picture.Tag)}");
    if(!ReferenceEquals(initial,picture.Tag))throw new Exception("preview changed without user input");
    if(i==1){
     start=clock.ElapsedMilliseconds;Zoom(1);await WaitFor(Original);
     Log($"zoom after pause: {clock.ElapsedMilliseconds-start} ms");
     Zoom(0);await WaitFor(Current);
    }
    Go(1);await WaitFor(Current);
   }
   Log($"cached={pool.Bytes/1048576} MiB peak={Process.GetCurrentProcess().PeakWorkingSet64/1048576} MiB");
   Log("OK");return;
  }
  var steps=new List<long>();
  for(int i=0;i<25;i++){
   long start=clock.ElapsedMilliseconds;Go(1);
   await WaitFor(()=>picture.Source!=null);
   steps.Add(clock.ElapsedMilliseconds-start);
  }
  Log($"25 next total={steps.Sum()} median={steps.Order().ElementAt(12)} p95={steps.Order().ElementAt(23)} ms");
  for(int i=0;i<35;i++)Go(1);
  await WaitFor(()=>picture.Source!=null);
  if(displayed.GetValueOrDefault(picture)!=s.Current.Key||pool.Cancelled==0)throw new Exception("stale frame or no cancellation");
  Log($"after burst position={s.Position} cancelled={pool.Cancelled} peak={Process.GetCurrentProcess().PeakWorkingSet64/1048576} MiB");
  var before=clock.ElapsedMilliseconds;Zoom(1);await WaitFor(()=>originals.ContainsKey(picture));
  Log($"zoom={clock.ElapsedMilliseconds-before}ms width={picture.Width} peak={Process.GetCurrentProcess().PeakWorkingSet64/1048576} MiB");
  Zoom(0);await WaitFor(()=>picture.Source!=null);await Snap("browse");
  before=clock.ElapsedMilliseconds;GridMode();await WaitFor(()=>gallery.Content!=null);
  Log($"grid ready={clock.ElapsedMilliseconds-before} ms");
  await WaitFor(()=>gallery.GetVisualDescendants().OfType<Image>().Count(i=>i.Source!=null)>=8);
  Log($"grid visible={clock.ElapsedMilliseconds-before} ms peak={Process.GetCurrentProcess().PeakWorkingSet64/1048576} MiB");
  await Snap("dates");GridMode();Compare();await WaitFor(()=>picture.Source!=null&&reference.Source!=null);
  await Snap("compare");
  Compare();
  before=clock.ElapsedMilliseconds;
  await Similar();
  if(!InSeries)throw new Exception("No sets");
  await WaitFor(()=>gallery.Content!=null);
  Log($"similar={clock.ElapsedMilliseconds-before} ms grouped={s.Visible.Count} sets={matches.Groups.Count} fingerprints={matches.Decoded} comparisons={matches.Compared} skipped={matches.Skipped}");
  if(Environment.GetEnvironmentVariable("FRAMINTLY_PIXEL_CHECK")=="1"){
   foreach(int mode in new[]{0,2}){
    var variant=await Task.Run(()=>Similarity.Find(s.Album.Pics,CancellationToken.None,(_,_)=>{},mode));
    var shots=variant.Groups.SelectMany(g=>g).ToArray();
    if(shots.Distinct().Count()!=shots.Length)throw new Exception("duplicate group member");
    Log($"precision={mode} grouped={shots.Length} sets={variant.Groups.Count}");
   }
  }
  if(s.Visible.Distinct().Count()!=s.Visible.Count||matches.Groups.Any(g=>g.Length<2)||s.Album.Pics.Any(p=>p.Mark!=0))throw new Exception("group integrity");
  File.WriteAllLines(Path.Combine(output,"sets.csv"),matches.Groups.Select(g=>string.Join(",",g.Select(p=>p.Name))));
  s.Position=0;Render();await Task.Delay(450);await Snap("sets");
  GridMode();Compare();await WaitFor(()=>picture.Source!=null&&reference.Source!=null);
  if(!matches.Groups[0].Contains(pin)||!matches.Groups[0].Contains(s.Current)||s.Current==pin)throw new Exception("wrong compare");
  await Snap("duo");
  ToggleLens();PointLens(picture,new Point(picture.Width*.5,picture.Height*.5));await WaitFor(()=>originals.Count==2);
  await Snap("loupe");ToggleLens();var prior=pin;Swap();if(s.Current!=prior)throw new Exception("swap");Swap();
  SeriesStep(1);
  if(SeriesIndex!=1||pin!=null)throw new Exception("set step");
  Mark(1);Undo();
  if(!InSeries||s.Album.Pics.Any(p=>p.Mark!=0))throw new Exception("set undo");
  ExitSeries();if(s.Visible.Count!=s.Album.Pics.Count)throw new Exception("exit");
  Overview();Selection(0,KeyModifiers.Control);Selection(2,KeyModifiers.Shift);Mark(1);s.Position=0;Render();
  await Snap("overview");Undo();Overview();
  Width=1000;Height=640;await Snap("compact");
  if(Environment.GetEnvironmentVariable("FRAMINTLY_LONG_CHECK")=="1"){
   var run=clock.ElapsedMilliseconds;
   for(int i=0;i<s.Visible.Count;i++){
    s.Position=i;Render();
    await WaitFor(()=>displayed.GetValueOrDefault(picture)==s.Current.Key);
    if(i%80==0||i==s.Visible.Count-1)Log($"at {i+1} working={Process.GetCurrentProcess().WorkingSet64/1048576} MiB");
   }
   Log($"complete sweep={clock.ElapsedMilliseconds-run} ms peak={Process.GetCurrentProcess().PeakWorkingSet64/1048576} MiB");
   if(s.Album.Pics.Any(p=>p.Key!=p.Stamp()))throw new Exception("changed originals");
  }
  if(Environment.GetEnvironmentVariable("FRAMINTLY_PIXEL_CHECK")=="1"){
   s.Position=60;Render();Zoom(1);
   await WaitFor(()=>originals.GetValueOrDefault(picture)==s.Current.Key);
   using var sourceBitmap=SkiaSharp.SKBitmap.Decode(s.Current.J);
   using var codec=SkiaSharp.SKCodec.Create(File.OpenRead(s.Current.J));
   var full=(WriteableBitmap)picture.Source;
   using var px=full.Lock();
   int n=0;
   for(int y=1;y<sourceBitmap.Height;y+=41)for(int x=2;x<sourceBitmap.Width;x+=61){
    var (dx,dy)=(int)codec.EncodedOrigin switch{
     6=>(sourceBitmap.Height-1-y,x),8=>(y,sourceBitmap.Width-1-x),3=>(sourceBitmap.Width-1-x,sourceBitmap.Height-1-y),1=>(x,y),_=>throw new Exception("unexpected orientation")};
    var argb=System.Runtime.InteropServices.Marshal.ReadInt32(px.Address,dy*px.RowBytes+dx*4);
    if((uint)argb!=(uint)sourceBitmap.GetPixel(x,y))throw new Exception($"pixel mismatch {x},{y}");
    n++;
   }
   Log($"Full-resolution pixel check {px.Size} orientation={(int)codec.EncodedOrigin} matched={n}");
  }
  Log("OK");
 }
}
