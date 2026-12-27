$base = 'C:\Users\OWNER\Dropbox (個人用)\Documents\01_現場別書類\01_横浜市\令和07年度\金沢線配水\30_写真\01_立坑工'
$paths = @("$base\立坑埋戻工\上層路盤\2026-12-23 23.59.35.jpg", "$base\新しいフォルダー\2026-12-23 23.59.35.jpg")
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing.Common,System.Drawing.Primitives,System.Private.Windows.GdiPlus,System.Private.Windows.Core -TypeDefinition @'
using System;
using System.Drawing;
public class PixelCompare {
 public static string Run(string a,string b) {
 using(var x=new Bitmap(a)) using(var y=new Bitmap(b)) {
 int count=0,outside=0,minx=x.Width,miny=x.Height,maxx=-1,maxy=-1,maxdiff=0,outmax=0,outlarge=0; long outsum=0;
 if(x.Size!=y.Size) return "Different dimensions";
 for(int j=0;j<x.Height;j++) for(int i=0;i<x.Width;i++) {
 var p=x.GetPixel(i,j); var q=y.GetPixel(i,j);
 int d=Math.Max(Math.Abs(p.R-q.R),Math.Max(Math.Abs(p.G-q.G),Math.Abs(p.B-q.B)));
 if(i<1068 || j<800){outsum+=Math.Abs(p.R-q.R)+Math.Abs(p.G-q.G)+Math.Abs(p.B-q.B);outmax=Math.Max(outmax,d);if(d>10)outlarge++;}
 if(d>0){ count++; minx=Math.Min(minx,i);miny=Math.Min(miny,j);maxx=Math.Max(maxx,i);maxy=Math.Max(maxy,j);maxdiff=Math.Max(maxdiff,d); if(i<1068 || j<800) outside++; }
 }
 return String.Format("Size={0}x{1}; different pixels={2}; bounds=({3},{4})-({5},{6}); outside board x>=1068,y>=800: {7}; max channel diff={8}; outside mean abs channel diff={9:F4}; outside max={10}; outside pixels diff>10={11}",x.Width,x.Height,count,minx,miny,maxx,maxy,outside,maxdiff,(double)outsum/((1600*1200-532*400)*3),outmax,outlarge);
 }
 }
}
'@
function Get-JpegSegments([string]$path) {
 $bytes=[IO.File]::ReadAllBytes($path)
 $pos=2; $result=@(); $sha=[Security.Cryptography.SHA256]::Create()
 while($pos -lt $bytes.Length) {
  if($bytes[$pos] -ne 255){ throw "Invalid marker at $pos" }
  $start=$pos; while($bytes[$pos] -eq 255){$pos++}; $marker=$bytes[$pos];$pos++
  if($marker -eq 217){break}
  $len=256*[int]$bytes[$pos]+[int]$bytes[$pos+1]
  $payload=[byte[]]$bytes[($pos+2)..($pos+$len-1)]
  if($marker -eq 225 -and $payload[0] -eq 104){ "XMP $path" | Write-Host; [Text.Encoding]::UTF8.GetString($payload) | Write-Host }
  $result+= [pscustomobject]@{Marker=('{0:X2}' -f $marker);Length=$len;Hash=[Convert]::ToHexString($sha.ComputeHash($payload));Prefix=[Text.Encoding]::ASCII.GetString($payload[0..([Math]::Min(40,$payload.Length-1))]) -replace '[^\x20-\x7E]','.'}
  $pos+=$len
  if($marker -eq 218){break}
 }
 return $result
}
for($i=0;$i -lt 2;$i++) {
 $f=Get-Item -LiteralPath $paths[$i]
 "FILE $($i+1)"
 $f | Select-Object Length,CreationTime,LastWriteTime | ConvertTo-Json -Compress
 Get-JpegSegments $paths[$i] | ConvertTo-Json -Compress
}
[PixelCompare]::Run($paths[0],$paths[1])
$s1=@(Get-JpegSegments $paths[0]);$s2=@(Get-JpegSegments $paths[1])
"Header segment differences:"
Compare-Object $s1 $s2 -Property Marker,Length,Hash | ConvertTo-Json -Compress
