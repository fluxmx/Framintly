using System.Buffers;
using System.Buffers.Binary;
using SkiaSharp;

// Only use the EXIF thumbnail or an MPF large thumbnail. Other MP images can be separate exposures.
static class Embedded {
 readonly ref struct Index(ReadOnlySpan<byte> input){
  readonly ReadOnlySpan<byte> data=input;
  bool Little=>data.StartsWith("II"u8);
  public int Short(int offset)=>Little?BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]):BinaryPrimitives.ReadUInt16BigEndian(data[offset..]);
  public int Long(int offset)=>Little?BinaryPrimitives.ReadInt32LittleEndian(data[offset..]):BinaryPrimitives.ReadInt32BigEndian(data[offset..]);
  public int Root=>(Little||data.StartsWith("MM"u8))&&Short(2)==42?Long(4):0;
  public int End(int offset){
   if(offset<8||offset>data.Length-2)return 0;
   int end=offset+2+Short(offset)*12;
   return end<=data.Length-4?end:0;
  }
  public int Entry(int offset,int tag){
   int end=End(offset);
   if(end>0)for(int i=offset+2;i<end;i+=12)if(Short(i)==tag)return i;
   return 0;
  }
  public int Number(int offset,int tag){
   int i=Entry(offset,tag);
   return i==0?0:Short(i+2)==3?Short(i+8):Long(i+8);
  }
 }
 public static byte[] Preview(string path,bool small,out int orientation){
  orientation=1;
  try{
   using var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,8192,FileOptions.RandomAccess);
   Span<byte> header=stackalloc byte[4];
   stream.ReadExactly(header[..2]);
   if(header[0]!=255||header[1]!=216)return null;
   byte[] buffer=ArrayPool<byte>.Shared.Rent(65536);
   try{
    for(int n=0;n<48;n++){
     stream.ReadExactly(header);
     if(header[0]!=255||header[1] is 0xda or 0xd9)break;
     int len=BinaryPrimitives.ReadUInt16BigEndian(header[2..])-2;
     if(len<0)break;
     long start=stream.Position;
     if(header[1] is not (0xe1 or 0xe2)){stream.Seek(len,SeekOrigin.Current);continue;}
     var segment=buffer.AsSpan(0,len);
     stream.ReadExactly(segment);
     if(segment.StartsWith("Exif\0\0"u8)){
      var exif=segment[6..];var t=new Index(exif);
      int root=t.Root;
      orientation=t.Number(root,274);
      if(!small)continue;
      int end=t.End(root);if(end==0)return null;
      int next=t.Long(end),pos=t.Number(next,513),size=t.Number(next,514);
      if(size<32||pos<8||pos>exif.Length-size)return null;
      var jpeg=exif.Slice(pos,size);
      return jpeg[0]==255&&jpeg[1]==216?jpeg.ToArray():null;
     }
     if(!small&&segment.StartsWith("MPF\0"u8)){
      var mp=segment[4..];var t=new Index(mp);
      int entry=t.Entry(t.Root,0xb002);
      if(entry==0||t.Long(entry+4)<32)return null;
      int table=t.Long(entry+8);
      if(table<8||table>mp.Length-32)return null;
      int type=t.Long(table+16)&0xffffff;
      if(type is not (0x010001 or 0x010002))return null;
      int size=t.Long(table+20),offset=t.Long(table+24);
      long pos=start+4+offset;
      if(offset<=0||size<64||size>6*1024*1024||pos<stream.Position||pos>stream.Length-size)return null;
      stream.Position=pos;
      var jpeg=new byte[size];stream.ReadExactly(jpeg);
      return jpeg[0]==255&&jpeg[1]==216?jpeg:null;
     }
    }
   }finally{ArrayPool<byte>.Shared.Return(buffer);}
  }catch(Exception e)when(e is IOException or ArgumentException or OverflowException){}
  return null;
 }
 public static SKCodec Codec(byte[] data,int minWidth,int maxWidth){
  if(data==null)return null;
  var c=SKCodec.Create(new MemoryStream(data,false));
  if(c==null)return null;
  var side=Math.Max(c.Info.Width,c.Info.Height);
  if(side<minWidth||side>maxWidth||c.EncodedFormat!=SKEncodedImageFormat.Jpeg){c.Dispose();return null;}
  return c;
 }
}
