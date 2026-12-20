$ErrorActionPreference="Stop"
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
Add-Type -ReferencedAssemblies System.Xaml,([Windows.Rect].Assembly.Location),([Windows.Media.Imaging.BitmapImage].Assembly.Location) -TypeDefinition @'
using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
public class WindowsInCabin {
 public static void Check(string path){
   BitmapImage bmp=new BitmapImage(new Uri(path));
   var image=new FormatConvertedBitmap(bmp,PixelFormats.Bgra32,null,0);
   int w=image.PixelWidth,h=image.PixelHeight;
   byte[] px=new byte[w*h*4]; image.CopyPixels(px,w*4,0);
   for(int i=0;i<w/1304;i++){
     int minX=1304,maxX=-1,minY=1224,maxY=-1,hits=0;
     for(int y=0;y<h;y++)for(int x=0;x<1304;x++){
        if(px[4*(y*w+i*1304+x)+3]>253)continue;
        minX=Math.Min(x,minX);minY=Math.Min(y,minY);maxX=Math.Max(x,maxX);maxY=Math.Max(y,maxY);hits++;
     }
     Console.WriteLine("Window {0} {1} {2} {3} {4} total alpha pixels {5}",i,minX/4.0,minY/4.0,maxX/4.0,maxY/4.0,hits);
   }
 }
}
'@
foreach($k in 'launch','yacht','liner'){
    $path=(Resolve-Path ".\src\home\ports\$k.png").Path
    [WindowsInCabin]::Check($path)
}
