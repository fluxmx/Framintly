$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
Add-Type -AssemblyName System.Drawing
$root=Join-Path $PSScriptRoot 'assets/icons'
$png="$root/png"
New-Item -ItemType Directory -Force $png | Out-Null
$src=[Drawing.Bitmap]::FromFile("$root/original.png")
Write-Output "Master $($src.Width)x$($src.Height) alpha $($src.GetPixel(0,0).A)"
$frames=@{}
foreach($sz in 16,20,24,32,40,48,64,96,128,256,512,1024){
 $bmp=[Drawing.Bitmap]::new($sz,$sz,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
 $g=[Drawing.Graphics]::FromImage($bmp)
 $g.CompositingMode='SourceCopy'
 $g.InterpolationMode='HighQualityBicubic'
 $g.PixelOffsetMode='HighQuality'
 $g.DrawImage($src,0,0,$sz,$sz)
 $g.Dispose()
 $path="$png/PhotoSelect-$sz.png"
 $bmp.Save($path,[Drawing.Imaging.ImageFormat]::Png)
 $bmp.Dispose()
 $frames[$sz]=[IO.File]::ReadAllBytes($path)
}
$src.Dispose()
$sizes=@(16,20,24,32,40,48,64,96,128,256)
$w=[IO.BinaryWriter]::new([IO.File]::Create("$root/PhotoSelect.ico"))
try{
 $w.Write([uint16]0);$w.Write([uint16]1);$w.Write([uint16]$sizes.Count)
 $offset=6+16*$sizes.Count
 foreach($n in $sizes){
  $w.Write([byte]($n%256));$w.Write([byte]($n%256));$w.Write([uint16]0)
  $w.Write([uint16]1);$w.Write([uint16]32);$w.Write([uint32]$frames[$n].Length);$w.Write([uint32]$offset)
  $offset+=$frames[$n].Length
 }
 foreach($n in $sizes){$w.Write([byte[]]$frames[$n])}
}finally{$w.Dispose()}
$map=[ordered]@{icp4=16;icp5=32;icp6=64;ic07=128;ic08=256;ic09=512;ic10=1024;ic11=32;ic12=64;ic13=256;ic14=512}
function Write-BigEndianNumber([int]$number){
 $bytes=[BitConverter]::GetBytes($number);[array]::Reverse($bytes);$w.Write($bytes)
}
$len=8;foreach($n in $map.Values){$len+=8+$frames[$n].Length}
$w=[IO.BinaryWriter]::new([IO.File]::Create("$root/PhotoSelect.icns"))
try{
 $w.Write([Text.Encoding]::ASCII.GetBytes('icns'));Write-BigEndianNumber $len
 foreach($key in $map.Keys){
  $bytes=$frames[$map[$key]]
  $w.Write([Text.Encoding]::ASCII.GetBytes($key));Write-BigEndianNumber ($bytes.Length+8);$w.Write([byte[]]$bytes)
 }
}finally{$w.Dispose()}
foreach($n in $sizes){
 $ico=[Drawing.Icon]::new("$root/PhotoSelect.ico",$n,$n)
 if($n -lt 256 -and $ico.Width -ne $n){throw "ICO $n"}
 $ico.Dispose()
}
$icoBytes=[IO.File]::ReadAllBytes("$root/PhotoSelect.ico")
for($idx=0;$idx -lt $sizes.Count;$idx++){
 $i=6+$idx*16;$n=$sizes[$idx]
 $off=[BitConverter]::ToUInt32($icoBytes,$i+12);$lenPng=[BitConverter]::ToUInt32($icoBytes,$i+8)
 $mem=[IO.MemoryStream]::new($icoBytes,$off,$lenPng)
 $img=[Drawing.Image]::FromStream($mem)
 if($img.Width -ne $n -or $img.Height -ne $n -or $icoBytes[$i] -ne ($n%256)){throw "invalid ICO frame"}
 $img.Dispose();$mem.Dispose()
}
$bytes=[IO.File]::ReadAllBytes("$root/PhotoSelect.icns")
$pos=8
foreach($key in $map.Keys){
 if([Text.Encoding]::ASCII.GetString($bytes,$pos,4) -ne $key){throw "ICNS type"}
 $length=[Net.IPAddress]::NetworkToHostOrder([BitConverter]::ToInt32($bytes,$pos+4))
 $ms=[IO.MemoryStream]::new($bytes,$pos+8,$length-8)
 $im=[Drawing.Image]::FromStream($ms)
 if($im.Width -ne $map[$key]){throw "ICNS size"}
 $im.Dispose();$ms.Dispose();$pos+=$length
}
if($pos -ne $bytes.Length -or $bytes.Length -ne $len){throw "ICNS length"}
"verified 10 ICO + 11 ICNS"


