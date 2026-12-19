using Avalonia.Media.Imaging;
using Avalonia.Platform;
using SkiaSharp;
using MetadataExtractor;
using MetadataExtractor.Formats.Exif;
using System.Globalization;
using System.Text.RegularExpressions;

sealed class Shot {
 public static string[] Labels=>new[]{L("相机型号"),L("镜头"),L("焦距"),L("光圈"),L("快门"),"ISO",L("曝光补偿"),L("拍摄时间"),L("分辨率"),L("文件大小"),L("品牌"),L("等效焦距"),L("白平衡"),L("测光模式"),L("闪光灯"),L("曝光程序")};
 public string[] Data=new string[16];
 public string Day="";
 public DateTime? Taken;public double? Focal;
 public static Shot Read(string file){
  var shot=new Shot();var v=shot.Data;
  try{
   var tags=ImageMetadataReader.ReadMetadata(file);
   var top=tags.OfType<ExifIfd0Directory>().FirstOrDefault();
   var ex=tags.OfType<ExifSubIfdDirectory>().FirstOrDefault();
   string Val(int tag)=>ex?.GetString(tag)?.Trim();
   double? Number(int tag)=>ex!=null&&ex.TryGetDouble(tag,out var n)&&double.IsFinite(n)?n:null;
   string F(double n)=>n.ToString("0.##",CultureInfo.InvariantCulture);
   v[0]=top?.GetString(272)?.Trim();v[1]=Val(42036);
   shot.Focal=Number(37386);if(shot.Focal is double mm)v[2]=F(mm)+" mm";
   if(Number(33437) is double f)v[3]="ƒ/"+F(f);
   if(Number(33434) is double t&&t>0)v[4]=(t<=.5?"1/"+Math.Round(1/t):F(t))+" s";
   if(Val(34855) is string iso)v[5]="ISO "+iso;
   if(Number(37380) is double ev)v[6]=F(ev)+" EV";
   if(DateTime.TryParseExact(Val(36867),"yyyy:MM:dd HH:mm:ss",CultureInfo.InvariantCulture,DateTimeStyles.None,out var time)){
    if(int.TryParse((Val(37521)??"").PadRight(3,'0')[..3],out int ms)&&ms>=0&&ms<1000)time=time.AddMilliseconds(ms);
    shot.Taken=time;v[7]=time.ToString("yyyy-MM-dd HH:mm:ss",CultureInfo.InvariantCulture);shot.Day=v[7][..10];
   }
   v[10]=top?.GetString(271);
   if(Number(41989) is double fl)v[11]="等效 "+F(fl)+" mm";
   v[12]=Val(41987) switch{"0"=>"自动白平衡","1"=>"手动白平衡",_=>null};
   v[13]=Val(37383) switch{"1"=>"平均测光","2"=>"中央重点","3"=>"点测光","4"=>"多点测光","5"=>"评价测光","6"=>"局部测光",_=>null};
   if(Number(37385) is double flash)v[14]=((int)flash&1)==1?"闪光":"未闪光";
   v[15]=Val(34850) switch{"1"=>"手动曝光","2"=>"程序自动","3"=>"光圈优先","4"=>"快门优先","5"=>"创意模式","6"=>"运动模式","7"=>"人像模式","8"=>"风景模式",_=>null};
  }catch(Exception){}
  return shot;
 }
}
sealed record Frame(Bitmap Image,int Width,int Height,Shot Info,int Limit){
 public bool Cached,Retiring;
 public bool NativeSize=>Image.PixelSize.Width==Width&&Image.PixelSize.Height==Height;
 static int Target(int limit,PixelSize area,int w,int h){
  if(limit<=1600||area.Width<=0||area.Height<=0)return limit;
  double edge=Math.Max(w,h)*Math.Min(area.Width/(double)w,area.Height/(double)h);
  return Math.Min(limit,edge>=1750?(int)Math.Ceiling(edge/128)*128:1600);
 }
 public bool Fits(int limit,PixelSize area)=>Limit==0||limit>0&&(NativeSize||Limit>=Target(limit,area,Width,Height));
 public long Cost=>(long)Image.PixelSize.Width*Image.PixelSize.Height*4;
 public static Frame Decode(string file,int limit,CancellationToken token=default,PixelSize area=default){
  token.ThrowIfCancellationRequested();
  if(limit is >0 and <=160){
   try{
    var data=Embedded.Preview(file,true,out int orientation);
    using var thumb=Embedded.Codec(data,96,512);
    if(thumb!=null)return ReadFrame(file,limit,thumb,orientation,thumb.Info.Width,thumb.Info.Height,token);
   }catch(Exception e)when(e is IOException or InvalidDataException or ArgumentException){}
  }
  using var codec=SKCodec.Create(new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete,64*1024,FileOptions.SequentialScan))??throw new InvalidDataException(L("无法读取 ")+Path.GetFileName(file));
  int o=(int)codec.EncodedOrigin,w=codec.Info.Width,h=codec.Info.Height;
  // Use the area occupied by this particular photo, including EXIF rotation.
  // A portrait on a wide monitor often fits the camera preview at native size.
  limit=o is >=5 and <=8?Target(limit,area,h,w):Target(limit,area,w,h);
  if(limit is >160 and <=1600&&Math.Max(w,h)>limit){
   try{
    var data=Embedded.Preview(file,false,out _);
    using var embedded=Embedded.Codec(data,limit,4096);
    if(embedded!=null&&Math.Abs((double)w/h*embedded.Info.Height/embedded.Info.Width-1)<.025)
     return ReadFrame(file,limit,embedded,o,w,h,token);
   }catch(Exception e)when(e is IOException or InvalidDataException or ArgumentException){}
  }
  // A small original decoded at 1:1 is already valid for the loupe and zoom.
  return ReadFrame(file,limit>360&&Math.Max(w,h)<=limit?0:limit,codec,o,w,h,token);
 }
 static Frame ReadFrame(string file,int limit,SKCodec codec,int o,int w,int h,CancellationToken token){
  token.ThrowIfCancellationRequested();
  if((long)w*h>240000000||w<=0||h<=0)throw new InvalidDataException(L("图片尺寸超出限制"));
  int side=Math.Max(codec.Info.Width,codec.Info.Height);
  float scale=limit>0&&side>limit?(float)limit/side:1;
  // JPEG decoders have discrete native scales. Round up, then resize once to
  // the physical display tier so the viewer never magnifies a smaller decode.
  if(limit>360&&codec.EncodedFormat==SKEncodedImageFormat.Jpeg)scale=MathF.Ceiling(scale*8)/8;
  var dims=scale<1?codec.GetScaledDimensions(scale):new SKSizeI(codec.Info.Width,codec.Info.Height);
  int x=dims.Width,y=dims.Height;
  bool swap=o is >=5 and <=8;
  double factor=limit==0?1:Math.Min(1,limit/(double)Math.Max(x,y));
  int a=Math.Max(1,(int)Math.Round((swap?y:x)*factor)),b=Math.Max(1,(int)Math.Round((swap?x:y)*factor));
  var format=new SKImageInfo(x,y,SKColorType.Bgra8888,SKAlphaType.Premul);
  var image=new WriteableBitmap(new PixelSize(a,b),new Vector(96,96),PixelFormat.Bgra8888,AlphaFormat.Premul);
  try{
   using var dest=image.Lock();
   if(o<=1&&x==a&&y==b){
    if(limit!=160&&codec.EncodedFormat==SKEncodedImageFormat.Jpeg&&codec.StartScanlineDecode(format)==SKCodecResult.Success){
     for(int row=0;row<y;row+=64){
      token.ThrowIfCancellationRequested();
      int count=Math.Min(64,y-row);
      if(codec.GetScanlines(dest.Address+row*dest.RowBytes,count,dest.RowBytes)!=count)throw new InvalidDataException(L("图像解码失败 ")+file);
     }
    }else if(codec.GetPixels(format,dest.Address,dest.RowBytes,SKCodecOptions.Default)!=SKCodecResult.Success)
     throw new InvalidDataException(L("图像解码失败 ")+file);
   }else{

    using var surface=SKSurface.Create(new SKImageInfo(a,b,SKColorType.Bgra8888,SKAlphaType.Premul),dest.Address,dest.RowBytes);
    var canvas=surface.Canvas;
   canvas.Scale((float)a/(swap?y:x),(float)b/(swap?x:y));
   switch(o){
    case 2:canvas.Translate(x,0);canvas.Scale(-1,1);break;
    case 3:canvas.Translate(x,y);canvas.RotateDegrees(180);break;
    case 4:canvas.Translate(0,y);canvas.Scale(1,-1);break;
    case 5:canvas.RotateDegrees(90);canvas.Scale(1,-1);break;
    case 6:canvas.Translate(y,0);canvas.RotateDegrees(90);break;
    case 7:canvas.Translate(y,x);canvas.RotateDegrees(90);canvas.Scale(-1,1);break;
    case 8:canvas.Translate(0,x);canvas.RotateDegrees(-90);break;
   }
   using var paint=new SKPaint{FilterQuality=factor==1?SKFilterQuality.None:SKFilterQuality.Low};
   // Rotate unscaled JPEGs in strips. For resizing, sample across strip boundaries.
   if(factor==1&&codec.EncodedFormat==SKEncodedImageFormat.Jpeg&&codec.StartScanlineDecode(format)==SKCodecResult.Success){
    const int rows=64;
    using var block=new SKBitmap(x,rows,SKColorType.Bgra8888,SKAlphaType.Premul);
    for(int row=0;row<y;row+=rows){
     token.ThrowIfCancellationRequested();
     int count=Math.Min(rows,y-row);
     if(codec.GetScanlines(block.GetPixels(),count,block.RowBytes)!=count)throw new InvalidDataException(L("图像解码失败 ")+file);
     block.NotifyPixelsChanged();
     canvas.DrawBitmap(block,0,row,paint);
    }
   }else{
    using var pixels=new SKBitmap(format);
    token.ThrowIfCancellationRequested();
    if(codec.EncodedFormat==SKEncodedImageFormat.Jpeg&&codec.StartScanlineDecode(format)==SKCodecResult.Success){
     for(int row=0;row<y;row+=64){
      token.ThrowIfCancellationRequested();
      int count=Math.Min(64,y-row);
      if(codec.GetScanlines(pixels.GetPixels()+row*pixels.RowBytes,count,pixels.RowBytes)!=count)throw new InvalidDataException(L("图像解码失败 ")+file);
     }
    }else{
     var result=codec.GetPixels(format,pixels.GetPixels());
     if(result!=SKCodecResult.Success)throw new InvalidDataException(L("图像解码失败 ")+result);
    }
    token.ThrowIfCancellationRequested();
    canvas.DrawBitmap(pixels,0,0,paint);
   }
   }
   token.ThrowIfCancellationRequested();
   var info=limit<=360&&limit!=0?new Shot():Shot.Read(file);
   if(limit==0||limit>360){
    var bytes=new FileInfo(file).Length;
    info.Data[8]=w+" × "+h;
    info.Data[9]=bytes<1048576?$"{Math.Ceiling(bytes/1024d)} KB":$"{bytes/1048576d:0.##} MB";
   }
   return new Frame(image,swap?h:w,swap?w:h,info,limit);
  }catch{image.Dispose();throw;}
 }
}
sealed record Budget(int Workers,int CacheMiB,int DetailMiB,int Edge,int Ahead){
 public static int Detect(int cores,long memory)=>cores<=2||memory<=4L<<30?1:cores>=8&&memory>=16L<<30?3:2;
 public static int Automatic=>Detect(Environment.ProcessorCount,GC.GetGCMemoryInfo().TotalAvailableMemoryBytes);
 public static Budget For(int mode)=>(mode==0?Automatic:mode) switch{
  1=>new(1,32,40,1280,1),3=>new(4,256,256,2560,5),_=>new(2,96,128,1600,2)
 };
}
sealed class FramePool {
 // Pool state is owned by the UI thread. Only the actual decode runs off-thread.
 readonly record struct Key(string Photo,int Size);
 sealed class Cache {
  readonly Dictionary<Key,LinkedListNode<(Key Key,Frame Frame)>> entries=new();
  readonly LinkedList<(Key Key,Frame Frame)> order=new();
  public long Bytes{get;private set;}
  long capacity;
  public void Resize(int mib,Action<Frame> evict){
   capacity=(long)mib<<20;
   while(Bytes>capacity)Remove(order.Last,evict);
  }
  public Frame Find(Key key,bool touch){
   if(!entries.TryGetValue(key,out var node))return null;
   if(touch&&node!=order.First){order.Remove(node);order.AddFirst(node);}
   return node.Value.Frame;
  }
  void Remove(LinkedListNode<(Key Key,Frame Frame)> node,Action<Frame> evict){
   var (key,frame)=node.Value;
   entries.Remove(key);order.Remove(node);Bytes-=frame.Cost;
   frame.Cached=false;evict(frame);
  }
  public void Drop(Key key,Action<Frame> evict){
   if(entries.TryGetValue(key,out var node))Remove(node,evict);
  }
  public void Add(Key key,Frame frame,Action<Frame> evict){
   if(frame.Cost>capacity){evict(frame);return;}
   if(entries.TryGetValue(key,out var old))Remove(old,evict);
   while(order.Count>=256||Bytes+frame.Cost>capacity)Remove(order.Last,evict);
   entries.Add(key,order.AddFirst((key,frame)));Bytes+=frame.Cost;frame.Cached=true;
  }
 }
 readonly Cache previews=new(),originals=new(),tiles=new();
 Key? primed;
 // A preview belongs to its photo, independent of which view began loading it.
 // Grid scrolling and 100% inspection cannot evict the fit-to-window working set.
 static Key Slot(Key key)=>key.Size>360?key with{Size=1}:key;
 Cache For(int size)=>size==0?originals:size<=360?tiles:previews;
 sealed class Job(CancellationTokenSource stop){
  public readonly CancellationTokenSource Stop=stop;
  public Task<Frame> Task;
 }
 readonly Dictionary<Key,Job> pending=new();
 readonly SemaphoreSlim detail=new(1);
 SemaphoreSlim foreground,background;
 public Budget Profile{get;private set;}
 public PixelSize Viewport{get;private set;}
 public int Cancelled{get;private set;}
 public long Bytes=>previews.Bytes+originals.Bytes+tiles.Bytes;
 public Func<Frame,bool> OnScreen;
 public void Configure(int mode){
  var budget=Budget.For(mode);if(budget==Profile)return;
  Profile=budget;
  foreground=new(1);
  background=budget.Workers==1?foreground:new(budget.Workers-1);
  previews.Resize(budget.CacheMiB,Retire);
  originals.Resize(budget.DetailMiB,Retire);
  tiles.Resize(budget.Workers*4,Retire);
 }
 public void Retire(Frame f){
  // Tiles can still be bound in a virtualized list. Avalonia owns their last reference.
  if(f==null||f.Cached||f.Limit is >0 and <=360||f.Retiring)return;
  f.Retiring=true;
  Dispatcher.UIThread.Post(()=>{
   if(OnScreen?.Invoke(f)==true){f.Retiring=false;return;}
   f.Image.Dispose();
  },DispatcherPriority.Background);
 }
 public void Keep(int size,Photo current,Photo pin,IReadOnlyList<Photo> neighbors,PixelSize viewport=default){
  bool resized=Viewport!=viewport;Viewport=viewport;
  // An in-flight prefetch is promoted when the user reaches it. Cancel only
  // obsolete requests, leaving thumbnails to their own strip/grid lifetime.
  foreach(var (key,job) in pending.ToArray()){
   if(key.Size is >0 and <=360)continue;
   if(key.Size==size&&(!resized||size<=1600)&&(key.Photo==current?.Key||key.Photo==pin?.Key||neighbors.Any(p=>p.Key==key.Photo)))continue;
   job.Stop.Cancel();
  }
 }
 Frame Find(Key key,bool touch){
  var frame=For(key.Size).Find(Slot(key),touch);
  if(key.Size==0&&frame==null&&previews.Find(new(key.Photo,1),touch) is {Limit:0} native)return native;
  if(key.Size<=360)return frame;
  if(frame?.Fits(key.Size,Viewport)==true)return frame;
  return originals.Find(new(key.Photo,0),touch);
 }
 public async Task Prime(Photo photo,Frame preview,CancellationToken token){
  // Keep at most one speculative original. Never evict an inspected photo to
  // make room for a guess, or decode an oversized original just for preloading.
  var key=new Key(photo.Key,0);
  if(token.IsCancellationRequested||preview.Limit==0||Find(key,false)!=null||pending.ContainsKey(key))return;
  long cost=(long)preview.Width*preview.Height*4;
  if(cost>(128L<<20))return;
  if(primed is {} old)originals.Drop(old,Retire);
  if(originals.Bytes+cost>((long)Profile.DetailMiB<<20))return;
  primed=key;
  await Get(photo,0,token,true);
 }
 public Task<Frame> Get(Photo photo,int size,CancellationToken token,bool preload=false){
  if(token.IsCancellationRequested)return Task.FromResult<Frame>(null);
  var key=new Key(photo.Key,size);
  if(!preload&&key==primed)primed=null;
  if(Find(key,!preload) is {} hit)return Task.FromResult(hit);
  if(pending.TryGetValue(key,out var waiting)&&!waiting.Stop.IsCancellationRequested)return waiting.Task;
  bool tile=size is >0 and <=360;
  var job=new Job(tile?CancellationTokenSource.CreateLinkedTokenSource(token):new());
  pending[key]=job;
  job.Task=Load(key,photo,job,size==0?detail:tile||preload?background:foreground);
  return job.Task;
 }
 async Task<Frame> Load(Key key,Photo photo,Job job,SemaphoreSlim slots){
  var token=job.Stop.Token;
  try{
   await slots.WaitAsync(token);
   try{
    token.ThrowIfCancellationRequested();
    if(Find(key,false) is {} hit)return hit;
    var area=Viewport;
    var image=await Task.Run(()=>Frame.Decode(photo.J,key.Size,token,area),token);
    if(token.IsCancellationRequested){image.Image.Dispose();token.ThrowIfCancellationRequested();}
    if(Find(key,false) is {} better){image.Image.Dispose();return better;}
    For(key.Size).Add(Slot(key),image,Retire);
    return image;
   }finally{slots.Release();}
  }catch(OperationCanceledException){Cancelled++;return null;}
  finally{
   if(pending.GetValueOrDefault(key)==job)pending.Remove(key);
   job.Stop.Dispose();
  }
 }
}
