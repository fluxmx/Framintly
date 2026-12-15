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
  using var stream=File.OpenRead(file);
  using var codec=SKCodec.Create(stream)??throw new InvalidDataException(L("无法读取 ")+Path.GetFileName(file));
  int w=codec.Info.Width,h=codec.Info.Height;
  if((long)w*h>240000000||w<=0||h<=0)throw new InvalidDataException(L("图片尺寸超出限制"));
  int o=(int)codec.EncodedOrigin;
  var dims=limit>0&&Math.Max(w,h)>limit?codec.GetScaledDimensions((float)limit/Math.Max(w,h)):new SKSizeI(w,h);
  var format=new SKImageInfo(dims.Width,dims.Height,SKColorType.Bgra8888,SKAlphaType.Premul);
  using var pixels=new SKBitmap(format);
  var result=codec.GetPixels(format,pixels.GetPixels());
  if(result!=SKCodecResult.Success)throw new InvalidDataException(L("图像解码失败 ")+result);
  int x=dims.Width,y=dims.Height;
  bool swap=o is >=5 and <=8;
  double factor=limit==0?1:Math.Min(1,limit/(double)Math.Max(x,y));
  int a=Math.Max(1,(int)Math.Round((swap?y:x)*factor)),b=Math.Max(1,(int)Math.Round((swap?x:y)*factor));
  using var rotated=new SKBitmap(a,b,SKColorType.Bgra8888,SKAlphaType.Premul);
  using(var canvas=new SKCanvas(rotated)){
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
   using var paint=new SKPaint{FilterQuality=SKFilterQuality.Medium};
   canvas.DrawBitmap(pixels,0,0,paint);
  }
  var image=new Bitmap(PixelFormat.Bgra8888,AlphaFormat.Premul,rotated.GetPixels(),new PixelSize(a,b),new Vector(96,96),rotated.RowBytes);
  var info=limit<=360&&limit!=0?new Shot():Shot.Read(file);
  info.Data[8]=w+" × "+h;info.Data[9]=(stream.Length/1048576.0).ToString("0.##")+" MB";
  return new Frame(image,swap?h:w,swap?w:h,info);
 }
}
sealed class FramePool {
 readonly Dictionary<string,Task<Frame>> pending=new();
 readonly Dictionary<string,Frame> ready=new();
 readonly LinkedList<string> order=new();
 readonly SemaphoreSlim gate=new(3);
 long bytes;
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
    while(order.Count>0&&(bytes+image.Cost>256L*1024*1024||order.Count>=110)){
     var id=order.Last.Value;order.RemoveLast();bytes-=ready[id].Cost;ready.Remove(id);
    }
    ready.Add(key,image);bytes+=image.Cost;order.AddFirst(key);
    return image;
   }finally{pending.Remove(key);}
  }finally{gate.Release();}
 }
}
