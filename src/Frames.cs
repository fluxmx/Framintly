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
   if(Number(37386) is double mm)v[2]=F(mm)+" mm";
   if(Number(33437) is double f)v[3]="ƒ/"+F(f);
   if(Number(33434) is double t&&t>0)v[4]=(t<=.5?"1/"+Math.Round(1/t):F(t))+" s";
   if(Val(34855) is string iso)v[5]="ISO "+iso;
   if(Number(37380) is double ev)v[6]=F(ev)+" EV";
   if(DateTime.TryParseExact(Val(36867),"yyyy:MM:dd HH:mm:ss",CultureInfo.InvariantCulture,DateTimeStyles.None,out var time)){
    v[7]=time.ToString("yyyy-MM-dd HH:mm:ss",CultureInfo.InvariantCulture);shot.Day=v[7][..10];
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
sealed record Frame(Bitmap Image,int Width,int Height,Shot Info){
 public long Cost=>(long)Image.PixelSize.Width*Image.PixelSize.Height*4;
 public static Frame Decode(string file,int limit){
  if(limit is >0 and <=1600){
   try{
    var data=Embedded.Preview(file,limit<=160,out int orientation);
    using var embedded=Embedded.Codec(data,limit<=160?96:limit,limit<=160?512:4096);
    if(embedded!=null){
     if(limit<=160)return ReadFrame(file,limit,embedded,orientation,embedded.Info.Width,embedded.Info.Height);
     using var original=SKCodec.Create(File.OpenRead(file));
     if(original!=null&&Math.Abs((double)original.Info.Width/original.Info.Height*embedded.Info.Height/embedded.Info.Width-1)<.025)
      return ReadFrame(file,limit,embedded,(int)original.EncodedOrigin,original.Info.Width,original.Info.Height);
    }
   }catch(Exception e)when(e is IOException or InvalidDataException or ArgumentException){}
  }
  using var codec=SKCodec.Create(File.OpenRead(file))??throw new InvalidDataException(L("无法读取 ")+Path.GetFileName(file));
  return ReadFrame(file,limit,codec,(int)codec.EncodedOrigin,codec.Info.Width,codec.Info.Height);
 }
 static Frame ReadFrame(string file,int limit,SKCodec codec,int o,int w,int h){
  if((long)w*h>240000000||w<=0||h<=0)throw new InvalidDataException(L("图片尺寸超出限制"));
  int side=Math.Max(codec.Info.Width,codec.Info.Height);
  var dims=limit>0&&side>limit?codec.GetScaledDimensions((float)limit/side):new SKSizeI(codec.Info.Width,codec.Info.Height);
  int x=dims.Width,y=dims.Height;
  bool swap=o is >=5 and <=8;
  double factor=limit==0?1:Math.Min(1,limit/(double)Math.Max(x,y));
  int a=Math.Max(1,(int)Math.Round((swap?y:x)*factor)),b=Math.Max(1,(int)Math.Round((swap?x:y)*factor));
  var format=new SKImageInfo(x,y,SKColorType.Bgra8888,SKAlphaType.Premul);
  var image=new WriteableBitmap(new PixelSize(a,b),new Vector(96,96),PixelFormat.Bgra8888,AlphaFormat.Premul);
  try{
   using var dest=image.Lock();
   if(o<=1&&x==a&&y==b){
    if(codec.GetPixels(format,dest.Address,dest.RowBytes,SKCodecOptions.Default)!=SKCodecResult.Success)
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
   // Upright portrait originals in strips instead of allocating a second full-resolution buffer.
   if(limit==0&&codec.EncodedFormat==SKEncodedImageFormat.Jpeg&&codec.StartScanlineDecode(format)==SKCodecResult.Success){
    const int rows=64;
    using var block=new SKBitmap(x,rows,SKColorType.Bgra8888,SKAlphaType.Premul);
    for(int row=0;row<y;row+=rows){
     int count=Math.Min(rows,y-row);
     if(codec.GetScanlines(block.GetPixels(),count,block.RowBytes)!=count)throw new InvalidDataException(L("图像解码失败 ")+file);
     block.NotifyPixelsChanged();
     canvas.DrawBitmap(block,0,row,paint);
    }
   }else{
    using var pixels=new SKBitmap(format);
    var result=codec.GetPixels(format,pixels.GetPixels());
    if(result!=SKCodecResult.Success)throw new InvalidDataException(L("图像解码失败 ")+result);
    canvas.DrawBitmap(pixels,0,0,paint);
   }
   }
  }catch{image.Dispose();throw;}
  var info=limit<=360&&limit!=0?new Shot():Shot.Read(file);
  if(limit==0||limit>360){
   var bytes=new FileInfo(file).Length;
   info.Data[8]=w+" × "+h;
   info.Data[9]=bytes<1048576?$"{Math.Ceiling(bytes/1024d)} KB":$"{bytes/1048576d:0.##} MB";
  }
  return new Frame(image,swap?h:w,swap?w:h,info);
 }
}
sealed class FramePool {
 readonly Dictionary<string,Task<Frame>> pending=new();
 readonly Dictionary<string,Frame> ready=new();
 readonly LinkedList<string> order=new();
 readonly SemaphoreSlim gate=new(2),detail=new(1);
 public async Task<Frame> Full(Photo p,Func<bool> active){
  await detail.WaitAsync();
  try{
   if(!active())return null;
   var f=await Task.Run(()=>Frame.Decode(p.J,0));
   if(active())return f;
   f.Image.Dispose();return null;
  }finally{detail.Release();}
 }
 long bytes;
 public Func<Frame,bool> OnScreen;
 void Evict(string key){
  var old=ready[key];bytes-=old.Cost;ready.Remove(key);
  // Thumbnails may be held by virtualized controls. The larger previews only belong to the two canvases.
  if(old.Cost>512*1024)Dispatcher.UIThread.Post(()=>{if(OnScreen?.Invoke(old)!=true)old.Image.Dispose();},DispatcherPriority.Background);
 }
 public async Task<Frame> Get(Photo photo,int size,Func<bool> active){
  var key=photo.Key+"#"+size;
  if(ready.TryGetValue(key,out var hit)){order.Remove(key);order.AddFirst(key);return hit;}
  if(pending.TryGetValue(key,out var waiting))return await waiting;
  await gate.WaitAsync();
  try{
   if(!active())return null;
   if(ready.TryGetValue(key,out hit))return hit;
   if(pending.TryGetValue(key,out waiting))return await waiting;
   var job=Task.Run(()=>Frame.Decode(photo.J,size));pending[key]=job;
   try{
    var image=await job;
    while(order.Count>0&&(bytes+image.Cost>48L*1024*1024||order.Count>=160)){
     var id=order.Last.Value;order.RemoveLast();Evict(id);
    }
    ready.Add(key,image);bytes+=image.Cost;order.AddFirst(key);
    return image;
   }finally{pending.Remove(key);}
  }finally{gate.Release();}
 }
}
